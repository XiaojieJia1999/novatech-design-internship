#!/usr/bin/env python3
"""Bake Kokoro speech with the shipped offline worker.

Incremental jobs add recordings. Full and selected release jobs also archive
recordings outside their manifest after every requested WAV has passed validation.
"""
from __future__ import annotations

import argparse
import array
from contextlib import contextmanager
import datetime as dt
import hashlib
import io
import json
import math
import os
from pathlib import Path, PurePosixPath
import queue
import re
import shutil
import struct
import subprocess
import sys
import threading
import time
import uuid
import wave
import zipfile


def now():
    return dt.datetime.now().astimezone().isoformat()


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def atomic_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + "." + uuid.uuid4().hex + ".tmp")
    try:
        temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        os.replace(temporary, path)
    finally:
        if temporary.exists():
            temporary.unlink()


def within(root, path):
    result = path.resolve()
    if result == root or root not in result.parents:
        raise ValueError(f"Output path must be below project root: {result}")
    return result


def dotnet_string(value):
    encoded = value.encode("utf-8")
    count, prefix = len(encoded), bytearray()
    while count >= 128:
        prefix.append((count & 127) | 128)
        count >>= 7
    prefix.append(count)
    return bytes(prefix) + encoded


def cache_key(version, entry):
    return hashlib.sha256(dotnet_string(version)
                          + struct.pack("<if", entry["speakerId"], entry["speed"])
                          + dotnet_string(entry["text"])).hexdigest().upper()


def entries_from(manifest):
    version = manifest.get("modelVersion")
    if not isinstance(version, str) or not version:
        raise ValueError("Manifest has no modelVersion")
    result = {}
    for original in manifest.get("entries", []):
        entry = dict(original)
        key = str(entry.get("key", "")).upper()
        text = entry.get("text")
        speaker = entry.get("speakerId")
        speed = entry.get("speed")
        if not re.fullmatch(r"[0-9A-F]{64}", key):
            raise ValueError("Invalid manifest cache key")
        if not isinstance(text, str) or not text.strip() or len(text.encode("utf-16-le")) // 2 > 8000:
            raise ValueError(f"Invalid text for {key}")
        if type(speaker) is not int or not 0 <= speaker < 28:
            raise ValueError(f"Invalid English voice for {key}")
        if not isinstance(speed, (int, float)) or not math.isfinite(speed) or not .5 <= speed <= 2:
            raise ValueError(f"Invalid speech speed for {key}")
        if cache_key(version, entry) != key:
            raise ValueError(f"Manifest key disagrees with runtime key: {key}")
        entry["key"] = key
        if key in result and any(result[key][name] != entry[name] for name in ("text", "speakerId", "speed")):
            raise ValueError(f"Conflicting duplicate key: {key}")
        result.setdefault(key, entry)
    if not result:
        raise ValueError("Manifest has no entries")
    return result


def valid_wave(path):
    """Validate actual PCM, not just a plausible RIFF header."""
    try:
        data = path.read_bytes()
        if len(data) <= 44 or data[:4] != b"RIFF" or data[8:12] != b"WAVE":
            return False
        if struct.unpack_from("<I", data, 4)[0] != len(data) - 8:
            return False
        with wave.open(io.BytesIO(data), "rb") as audio:
            if audio.getnchannels() != 1 or audio.getsampwidth() != 2 or audio.getframerate() != 24000:
                return False
            count = audio.getnframes()
            pcm = audio.readframes(count)
            if count <= 0 or len(pcm) != count * 2 or audio.getcomptype() != "NONE":
                return False
        samples = array.array("h", pcm)
        if sys.byteorder != "little":
            samples.byteswap()
        return max(abs(min(samples)), abs(max(samples))) > 160
    except (OSError, ValueError, EOFError, wave.Error, struct.error):
        return False


def copy_atomic(source, target):
    temporary = target.with_name(target.name + "." + uuid.uuid4().hex + ".tmp")
    try:
        shutil.copyfile(source, temporary)
        if not valid_wave(temporary):
            raise ValueError(f"Cache changed or is invalid while copying: {source}")
        os.replace(temporary, target)
    finally:
        if temporary.exists():
            temporary.unlink()


@contextmanager
def bundle_lock(project):
    """The OS releases this lock even if the editor or baking process crashes."""
    path = within(project, project / "Library/KokoroFullBake/bake.lock")
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("a+b") as handle:
        handle.seek(0)
        try:
            if os.name == "nt":
                import msvcrt
                msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(handle, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError as error:
            raise RuntimeError("Another Kokoro bundle bake is already running") from error
        yield


def restore_archived_wave(source, target):
    # Return the original asset and its GUID when possible. Moving it avoids keeping
    # another complete audio copy each time the author switches the release scope.
    source_meta = source.with_suffix(".wav.meta")
    target_meta = target.with_suffix(".wav.meta")
    moved_meta = source_meta.is_file() and not target_meta.exists()
    if moved_meta:
        source_meta.rename(target_meta)
    try:
        os.replace(source, target)
    except BaseException:
        if moved_meta:
            target_meta.rename(source_meta)
        raise


def finalize_release(bundle, selected, archive, should_stop, write_manifest):
    """Move only hash-named WAVs and their Unity metadata. Roll back a partial move."""
    moves = []
    for wav in bundle.glob("*.wav"):
        key = wav.stem.upper()
        if not re.fullmatch(r"[0-9A-F]{64}", key):
            raise ValueError(f"Unexpected WAV in release directory; left untouched: {wav}")
        if key in selected:
            continue
        for source in (wav, wav.with_suffix(".wav.meta")):
            if source.exists():
                if source.is_symlink() or source.resolve().parent != bundle or not source.is_file():
                    raise ValueError(f"Unsafe recording path: {source}")
                moves.append((source, archive / source.name))
    if moves:
        archive.mkdir(parents=True, exist_ok=False)
    moved = []
    try:
        for source, target in moves:
            if should_stop():
                raise InterruptedError("Stop file detected; completed recordings retained")
            source.rename(target)
            moved.append((source, target))
        if should_stop():
            raise InterruptedError("Stop file detected; completed recordings retained")
        if {wav.stem.upper() for wav in bundle.glob("*.wav")} != selected.keys():
            raise RuntimeError("Final WAV inventory differs from the release manifest")
        write_manifest(selected)
    except BaseException:
        for source, target in reversed(moved):
            if not source.exists():
                target.rename(source)
        raise
    return sum(source.suffix.lower() == ".wav" for source, _ in moved)


def prepare_worker(project, work):
    published = project / "Temp/KokoroInstall/WorkerPublish"
    if (published / "KokoroWorker.exe").is_file() and (published / "sherpa-onnx-c-api.dll").is_file():
        return published / "KokoroWorker.exe"
    archive = project / "Assets/StreamingAssets/TTS/Windows/KokoroRuntime.zip"
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    destination = within(project, work / "runtime" / digest[:16])
    executable = destination / "KokoroWorker.exe"
    marker = destination / "archive-sha256.txt"
    if executable.is_file() and (destination / "sherpa-onnx-c-api.dll").is_file() and marker.is_file() and marker.read_text(encoding="ascii") == digest:
        return executable
    destination.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive) as package:
        checked = []
        for member in package.infolist():
            name = member.filename.replace("\\", "/")
            parts = PurePosixPath(name)
            if parts.is_absolute() or ".." in parts.parts or ":" in name or (member.external_attr >> 16) & 0o170000 == 0o120000:
                raise ValueError(f"Unsafe runtime archive member: {name}")
            target = (destination / name).resolve()
            if target != destination and destination not in target.parents:
                raise ValueError(f"Runtime archive escapes destination: {name}")
            checked.append((member, target))
        for member, target in checked:
            if member.is_dir():
                target.mkdir(parents=True, exist_ok=True)
            else:
                target.parent.mkdir(parents=True, exist_ok=True)
                with package.open(member) as source, target.open("wb") as output:
                    shutil.copyfileobj(source, output)
    if not executable.is_file() or not (destination / "sherpa-onnx-c-api.dll").is_file():
        raise ValueError("Bundled runtime is missing its executable or native library")
    marker.write_text(digest, encoding="ascii")
    return executable


class Worker:
    def __init__(self, executable, model, staging, log, stopped):
        self.stopped = stopped
        self.lines = queue.Queue()
        self.close_lock = threading.Lock()
        self.closed = False
        self.log = log.open("wb")
        try:
            self.process = subprocess.Popen(
                [str(executable), str(model), str(staging), str(os.getpid()), "--bake"],
                cwd=executable.parent, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                stderr=self.log, text=True, encoding="utf-8", errors="strict", bufsize=1,
                creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        except BaseException:
            self.log.close()
            raise
        def read_output():
            try:
                for line in self.process.stdout:
                    self.lines.put(line)
            except Exception as error:
                self.lines.put(error)
            finally:
                self.lines.put(None)
        threading.Thread(target=read_output, daemon=True).start()

    def receive(self, timeout):
        deadline = time.monotonic() + timeout
        while not self.stopped.is_set():
            remaining = deadline - time.monotonic()
            if remaining <= 0:
                raise TimeoutError(f"Kokoro worker response exceeded {timeout}s")
            try:
                line = self.lines.get(timeout=min(.5, remaining))
            except queue.Empty:
                continue
            if line is None:
                raise RuntimeError(f"Kokoro worker exited (code {self.process.poll()}); inspect stderr log")
            if isinstance(line, Exception):
                raise line
            return json.loads(line)
        raise InterruptedError("Batch stopped")

    def generate(self, entry, timeout):
        request = {name: entry[name] for name in ("text", "speakerId", "speed")}
        request["id"] = entry["key"]
        self.process.stdin.write(json.dumps(request, ensure_ascii=False, separators=(",", ":")) + "\n")
        self.process.stdin.flush()
        result = self.receive(timeout)
        if not result.get("ok") or result.get("id") != entry["key"]:
            raise RuntimeError(f"Generation failed for {entry['key']}: {result}")
        return result

    def close(self):
        with self.close_lock:
            if self.closed:
                return
            self.closed = True
            try:
                if self.process.poll() is None:
                    self.process.terminate()
                    try:
                        self.process.wait(timeout=5)
                    except subprocess.TimeoutExpired:
                        self.process.kill()
                        self.process.wait(timeout=5)
            finally:
                self.log.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    release = parser.add_mutually_exclusive_group()
    release.add_argument("--full-bundle", action="store_true", help="Publish exactly the complete fixed-dialogue candidate manifest")
    release.add_argument("--selected-bundle", action="store_true", help="Publish the room openings and local assessments listed in the selected manifest")
    parser.add_argument("--manifest", help="Input manifest for incremental jobs (default: selected room manifest)")
    parser.add_argument("--workers", type=int, default=2, help="Hidden native workers (default: 2; each uses up to 2 CPU threads)")
    parser.add_argument("--work-dir", help="Working files and logs only. Audio is written to StreamingAssets/TTS/Prebaked")
    parser.add_argument("--cache-dir", default="C:/Users/51710/AppData/LocalLow/DefaultCompany/Game-based learning/TTS/Kokoro-v1")
    parser.add_argument("--request-timeout", type=float, default=300)
    parser.add_argument("--startup-timeout", type=float, default=180)
    parser.add_argument("--stop-file", help="Project-relative/absolute signal file: finish current requests, retain progress, exit 130; remove it before resuming")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--prepare-only", action="store_true", help="Validate/count candidates and prepare runtime, without copying or generating bundle audio")
    mode.add_argument("--reuse-only", action="store_true", help="Copy exact valid cache hits and refresh manifest; do not start native workers")
    args = parser.parse_args()
    if not 1 <= args.workers <= 8 or args.request_timeout <= 0 or args.startup_timeout <= 0:
        parser.error("workers must be 1..8 and timeouts must be positive")
    project = Path(__file__).resolve().parents[2]
    official_manifest = "Tools/OfflineTts/" + ("PrebakeManifest.json" if args.full_bundle else "RoomPrebakeManifest.json")
    if args.full_bundle or args.selected_bundle:
        if args.manifest and (project / args.manifest).resolve() != (project / official_manifest).resolve():
            parser.error("A release job must use its official full or selected manifest")
        if args.prepare_only or args.reuse_only:
            parser.error("Use --prepare-only and --reuse-only with incremental jobs only")
    try:
        with bundle_lock(project):
            return bake(project, args, official_manifest)
    except RuntimeError as error:
        print(str(error), file=sys.stderr)
        return 1


def bake(project, args, official_manifest):
    release = args.full_bundle or args.selected_bundle
    default_work = "Library/KokoroFullBake/Work" if release else "LocalBackups/OfflineBundleExpansion-20261020"
    work = within(project, project / (args.work_dir or default_work))
    if release and (project / "Assets").resolve() in (work, *work.parents):
        raise ValueError("Release work files must be outside Assets")
    stop_file = within(project, project / args.stop_file) if args.stop_file else None
    bundle = within(project, project / "Assets/StreamingAssets/TTS/Prebaked")
    archive_root = within(project, project / "Temp/KokoroInstall/PrebakeArchive")
    manifest_path = (project / (args.manifest or official_manifest)).resolve()
    manifest_bytes = manifest_path.read_bytes()
    manifest = json.loads(manifest_bytes.decode("utf-8-sig"))
    selected = entries_from(manifest)
    source_hash = hashlib.sha256(manifest_bytes).hexdigest()
    version = manifest["modelVersion"]
    full_path = project / "Tools/OfflineTts/PrebakeManifest.json"
    full = manifest
    if not args.full_bundle:
        full = read_json(full_path) if full_path.is_file() else {}
    full_entries = entries_from(full) if full.get("modelVersion") == version else {}
    if release:
        if not selected.keys() <= full_entries.keys() or not isinstance(full.get("assessmentSources"), list):
            raise RuntimeError("Refresh both manifests in Unity: the release must use entries from the full local catalog.")
        # A stale room manifest must never silently publish only part of the local question bank.
        assessment_keys = {key.upper() for source in full["assessmentSources"] for key in source["keys"]}
        if not assessment_keys <= selected.keys():
            raise RuntimeError("Local assessment voices are missing from the release manifest. Re-export it in Unity.")

    all_entries = {}
    previous_path = bundle / "manifest.json"
    if previous_path.is_file():
        previous = read_json(previous_path)
        if previous.get("modelVersion") == version and previous.get("entries"):
            all_entries.update(entries_from(previous))
    all_entries.update(full_entries)
    all_entries.update(selected)
    run = work / "runs" / (dt.datetime.now().strftime("%Y%m%d-%H%M%S-") + uuid.uuid4().hex[:8])
    run.mkdir(parents=True, exist_ok=False)
    staging = run / "generated"
    staging.mkdir()
    bundle.mkdir(parents=True, exist_ok=True)
    cache = Path(args.cache_dir).resolve() if args.cache_dir else None
    state = dict(status="preparing", started=now(), updated=now(), manifest=str(manifest_path),
                 manifestSha256=source_hash, modelVersion=version, selected=len(selected),
                 workers=args.workers, existing=0, reusable=0, copied=0, generated=0,
                 missing=0, remaining=0, workDirectory=str(run), error="")
    events_path = run / "generation.jsonl"
    def report(force_print=False):
        state["updated"] = now()
        atomic_json(run / "status.json", state)
        atomic_json(work / "status.json", state)
        if force_print:
            print(json.dumps(state, ensure_ascii=False), flush=True)
    def write_bundle_manifest(verified=None):
        available = ([entry for key, entry in sorted(all_entries.items()) if valid_wave(bundle / (key + ".wav"))]
                     if verified is None else [verified[key] for key in sorted(verified)])
        byte_count = sum(path.stat().st_size for path in bundle.glob("*.wav"))
        total = len(full_entries) if verified is not None else len(all_entries)
        if verified is not None and hashlib.sha256(manifest_path.read_bytes()).hexdigest() != source_hash:
            raise RuntimeError("Release manifest changed during bake; rerun with current manifest")
        atomic_json(bundle / "manifest.json", dict(modelVersion=version, totalCandidates=total, entries=available))
        state["bundledEntries"] = len(available)
        state["bundledBytes"] = byte_count
    stopped, graceful_stop, worker_lock = threading.Event(), threading.Event(), threading.Lock()
    workers, threads = [], []
    copied_or_generated = False
    def should_stop():
        if stop_file is not None and stop_file.exists():
            graceful_stop.set()
        return graceful_stop.is_set()
    try:
        report()
        if not release:
            executable = prepare_worker(project, work)
            state["workerExecutable"] = str(executable)
        missing = []
        archived = {}
        if release and archive_root.is_dir():
            # Switching back to the full release can reuse WAVs archived by a selected release.
            directories = sorted((path for path in archive_root.iterdir() if path.is_dir() and not path.is_symlink()),
                                 key=lambda path: path.stat().st_mtime_ns, reverse=True)
            for directory in directories:
                for wav in directory.glob("*.wav"):
                    if wav.stem.upper() in selected and not wav.is_symlink():
                        archived.setdefault(wav.stem.upper(), []).append(wav)
        last_report = time.monotonic()
        for key, entry in selected.items():
            if should_stop():
                raise InterruptedError("Stop file detected; completed recordings retained")
            target = bundle / (key + ".wav")
            if valid_wave(target):
                state["existing"] += 1
            else:
                archived_sources = archived.get(key, [])
                sources = archived_sources + ([cache / target.name] if cache else [])
                source = next((path for path in sources if valid_wave(path)), None)
                if source is None:
                    missing.append(entry)
                else:
                    state["reusable"] += 1
                    if not args.prepare_only:
                        if source in archived_sources:
                            restore_archived_wave(source, target)
                        else:
                            copy_atomic(source, target)
                        state["copied"] += 1
                        copied_or_generated = True
            if time.monotonic() - last_report >= 10:
                state["scanned"] = state["existing"] + state["reusable"] + len(missing)
                report(True)
                last_report = time.monotonic()
        state["missing"] = state["remaining"] = len(missing)
        if missing and release:
            executable = prepare_worker(project, work)
            state["workerExecutable"] = str(executable)
        state["status"] = "prepared" if args.prepare_only else "reused" if args.reuse_only else "generating"
        report(True)
        if args.prepare_only:
            return 0
        if args.reuse_only:
            write_bundle_manifest()
            state["finished"] = now()
            report(True)
            return 0
        pending, events = queue.Queue(), queue.Queue()
        for entry in missing:
            pending.put(entry)
        model = project / "Assets/StreamingAssets/TTS/Kokoro"
        def run_worker(number):
            worker = None
            try:
                if stopped.is_set() or should_stop():
                    return
                worker = Worker(executable, model, staging, run / f"worker-{number}.stderr.log", stopped)
                with worker_lock:
                    workers.append(worker)
                ready = worker.receive(args.startup_timeout)
                if not ready.get("ready"):
                    raise RuntimeError(f"Worker startup failed: {ready}")
                while not stopped.is_set() and not should_stop():
                    try:
                        entry = pending.get_nowait()
                    except queue.Empty:
                        break
                    started = time.monotonic()
                    result = worker.generate(entry, args.request_timeout)
                    expected = staging / (entry["key"] + ".wav")
                    returned = Path(result.get("file", "")).resolve()
                    if os.path.normcase(str(returned)) != os.path.normcase(str(expected.resolve())) or not valid_wave(expected):
                        raise RuntimeError(f"Worker returned wrong path or invalid/silent audio: {entry['key']}")
                    os.replace(expected, bundle / expected.name)
                    events.put(("complete", dict(key=entry["key"], lineId=entry.get("lineId"), worker=number,
                                                  generationMs=result.get("elapsedMs"), elapsedSeconds=round(time.monotonic()-started, 3))))
            except Exception as error:
                if not stopped.is_set():
                    events.put(("error", f"Worker {number}: {type(error).__name__}: {error}"))
                    stopped.set()
            finally:
                try:
                    if worker is not None:
                        worker.close()
                finally:
                    events.put(("finished", number))
        count = min(args.workers, len(missing))
        for number in range(1, count + 1):
            thread = threading.Thread(target=run_worker, args=(number,), daemon=True)
            threads.append(thread)
            thread.start()
        finished, last_report, failure = 0, time.monotonic(), None
        with events_path.open("a", encoding="utf-8") as event_log:
            while finished < count:
                if should_stop() and state["status"] != "stopping":
                    state["status"] = "stopping"
                    report(True)
                try:
                    kind, result = events.get(timeout=1)
                except queue.Empty:
                    kind, result = None, None
                if kind == "complete":
                    state["generated"] += 1
                    state["remaining"] -= 1
                    copied_or_generated = True
                    event_log.write(json.dumps(result, ensure_ascii=False) + "\n")
                    event_log.flush()
                elif kind == "error":
                    failure = failure or result
                    with worker_lock:
                        active_workers = list(workers)
                    for worker in active_workers:
                        worker.close()
                elif kind == "finished":
                    finished += 1
                if time.monotonic() - last_report >= 10:
                    report(True)
                    last_report = time.monotonic()
        if failure:
            raise RuntimeError(failure)
        if should_stop():
            raise InterruptedError("Stop file detected; completed recordings retained")
        if hashlib.sha256(manifest_path.read_bytes()).hexdigest() != source_hash:
            raise RuntimeError("Selected manifest changed during bake; generated files retained, rerun with current manifest")
        invalid = [key for key in selected if not valid_wave(bundle / (key + ".wav"))]
        if invalid:
            raise RuntimeError(f"Final validation found {len(invalid)} missing/invalid selected recordings")
        if release:
            archive = within(project, archive_root / run.name)
            count = finalize_release(bundle, selected, archive, should_stop, write_bundle_manifest)
            state.update(archivedWavs=count, archiveDirectory=str(archive) if count else None)
        else:
            write_bundle_manifest()
        state.update(status="complete", remaining=0, finished=now())
        report(True)
        return 0
    except BaseException as error:
        stopped.set()
        with worker_lock:
            active_workers = list(workers)
        for worker in active_workers:
            worker.close()
        for thread in threads:
            thread.join(timeout=10)
        interrupted = isinstance(error, (KeyboardInterrupt, InterruptedError))
        state.update(status="interrupted" if interrupted else "failed",
                     remaining=len(selected) - state["existing"] - state["copied"] - state["generated"],
                     error=f"{type(error).__name__}: {error}", finished=now())
        try:
            if copied_or_generated:
                write_bundle_manifest()
        except Exception as manifest_error:
            state["manifestError"] = str(manifest_error)
        report(True)
        return 130 if interrupted else 1


if __name__ == "__main__":
    raise SystemExit(main())
