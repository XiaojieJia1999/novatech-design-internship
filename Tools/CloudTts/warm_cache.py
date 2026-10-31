"""Warm the existing backend through loopback HTTP; never call OpenAI directly."""

import argparse
import contextlib
import hashlib
import importlib
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import sys
import time
import urllib.error
import urllib.request
import wave


GIB = 1024 ** 3
RETRYABLE = {408, 425, 502, 503, 504}
ENDPOINT = "http://127.0.0.1:8787/tts"


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def atomic_json(path, value):
    path = Path(path)
    temporary = path.with_name(path.name + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding="utf-8")
    os.replace(temporary, path)


def utc_now():
    return time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())


def valid_wav(path):
    try:
        with wave.open(str(path), "rb") as audio:
            if (audio.getnchannels(), audio.getsampwidth(), audio.getframerate(), audio.getcomptype()) != (1, 2, 24000, "NONE"):
                return False
            frames = audio.getnframes()
            if not 0 < frames <= 24000 * 120:
                return False
            audio.setpos(frames - 1)
            return len(audio.readframes(1)) == 2
    except (OSError, EOFError, wave.Error):
        return False


def load_manifest(path):
    manifest = json.loads(Path(path).read_text(encoding="utf-8-sig"))
    if manifest.get("schemaVersion") != 1 or not isinstance(manifest.get("entries"), list) or not manifest["entries"]:
        raise ValueError("Invalid or empty cloud manifest.")
    for key in ("profileSha256", "backendSha256"):
        digest = manifest.get(key, "")
        if len(digest) != 64 or any(character not in "0123456789abcdef" for character in digest):
            raise ValueError("Invalid manifest hash: " + key)
    for entry in manifest["entries"]:
        if not isinstance(entry, dict):
            raise ValueError("Each manifest entry must be an object.")
        for field in ("text", "speaker", "voice", "language"):
            if not isinstance(entry.get(field), str):
                raise ValueError("Manifest entry requires string " + field)
        if not 0 < len(entry["text"].strip()) <= 1000 or "{" in entry["text"]:
            raise ValueError("Unresolved or invalid manifest text.")
        if entry["speaker"].strip().lower() == "you" or entry["language"] != "en":
            raise ValueError("Expand You into actual avatars and export English dialogue.")
        if type(entry.get("priority")) is not int or not 0 <= entry["priority"] <= 3:
            raise ValueError("Invalid priority.")
    return manifest


def service_snapshot(backend):
    pid = int(subprocess.check_output(
        ["systemctl", "show", "novatech-tts", "--property=MainPID", "--value"], text=True).strip())
    if pid <= 0:
        raise RuntimeError("The backend service is not running.")
    # Read only operational settings into the report, never keys or credentials.
    wanted = {"OPENAI_TTS_MODEL", "TTS_GENERATION_TIMEOUT_SECONDS", "TTS_DAILY_GENERATION_CHARACTER_LIMIT", "TTS_RATE_LIMIT_PER_MINUTE"}
    values = {}
    for item in Path(f"/proc/{pid}/environ").read_bytes().split(b"\0"):
        key, _, value = item.partition(b"=")
        name = key.decode("utf-8", errors="replace")
        if name in wanted:
            values[name] = value.decode("utf-8")
    return {"pid": pid, "model": values.get("OPENAI_TTS_MODEL", backend.DEFAULT_MODEL).strip() or backend.DEFAULT_MODEL,
            "settings": values}


def verify_snapshot(root, manifest, backend, expected=None):
    if sha256(root / "app.py") != manifest["backendSha256"]:
        raise RuntimeError("Backend source changed; export and plan again.")
    if sha256(root / "voice_profiles.json") != manifest["profileSha256"]:
        raise RuntimeError("Voice profiles changed; export and plan again.")
    current = service_snapshot(backend)
    if not backend.is_realtime_model(current["model"]):
        raise RuntimeError("The running service does not use a Realtime model.")
    if expected is not None and current != expected:
        raise RuntimeError("Backend restarted or its model/settings changed; re-plan before continuing.")
    return current


def build_plan(backend, manifest, model):
    unique = {}
    for source in sorted(manifest["entries"], key=lambda entry: entry["priority"]):
        speaker, text = source["speaker"].strip(), source["text"].strip()
        profile = backend.get_voice_profile(speaker)
        voice = (profile.get("voice") or source["voice"] or backend.DEFAULT_VOICE).strip() or backend.DEFAULT_VOICE
        if voice not in backend.REALTIME_VOICES:
            raise ValueError("Unsupported effective voice for " + speaker)
        instructions = profile.get("instructions") or backend.build_instructions(speaker)
        path = backend.get_cache_path(model=model, voice=voice, speaker=speaker, text=text, instructions=instructions)
        key = path.stem
        if key in unique:
            continue
        sources = source.get("sources", [])
        unique[key] = {"key": key, "path": str(path), "speaker": speaker, "text": text,
                       "voice": voice, "language": "en", "priority": source["priority"],
                       "lineId": sources[0].get("lineId", "") if sources else ""}
    return list(unique.values())


def inspect_plan(entries, cache_dir):
    cached, missing, invalid, bytes_used = [], [], [], 0
    for entry in entries:
        path = Path(entry["path"])
        if valid_wav(path):
            cached.append(entry)
            bytes_used += path.stat().st_size
        elif path.exists():
            invalid.append(entry)
        else:
            missing.append(entry)
    return {"total": len(entries), "cached": len(cached), "missing": len(missing), "invalid": len(invalid),
            "missingCharacters": sum(len(entry["text"]) for entry in missing), "plannedCacheBytes": bytes_used,
            "freeBytes": shutil.disk_usage(cache_dir).free,
            "byPriority": {str(priority): {"total": sum(entry["priority"] == priority for entry in entries),
                "missing": sum(entry["priority"] == priority for entry in missing)} for priority in range(4)},
            "invalidKeys": [entry["key"] for entry in invalid]}


def post_tts(entry, timeout):
    payload = {field: entry[field] for field in ("speaker", "text", "voice", "language", "lineId")}
    request = urllib.request.Request(ENDPOINT, data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
                                     headers={"Content-Type": "application/json"}, method="POST")
    # No proxy and no redirects: all synthesis must go through this VM's running backend.
    class NoRedirect(urllib.request.HTTPRedirectHandler):
        def redirect_request(self, *_args, **_kwargs):
            return None
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())
    try:
        with opener.open(request, timeout=timeout) as response:
            for _ in iter(lambda: response.read(65536), b""):
                pass
            return response.status, response.headers.get("X-TTS-Cache", "")
    except urllib.error.HTTPError as error:
        error.close()
        return error.code, ""
    except (urllib.error.URLError, TimeoutError, OSError):
        return 0, ""


@contextlib.contextmanager
def job_lock(path):
    import fcntl
    with Path(path).open("a") as handle:
        try:
            fcntl.flock(handle.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError as error:
            raise RuntimeError("Another cloud cache job is running.") from error
        try:
            yield
        finally:
            fcntl.flock(handle.fileno(), fcntl.LOCK_UN)


def run_job(entries, job_dir, snapshot, verify, *, max_attempts=2, max_characters=1000000,
            min_free_gib=10, max_cache_gib=10, delay=0.75, request_timeout=140,
            post=post_tts, sleep=time.sleep):
    state_path = job_dir / "state.json"
    state = json.loads(state_path.read_text(encoding="utf-8")) if state_path.exists() else {
        "fingerprint": snapshot, "startedAt": utc_now(), "attemptedCharacters": 0, "attempts": {}, "results": {}}
    if state["fingerprint"] != snapshot:
        raise RuntimeError("Job inputs changed; use a new job directory. Existing WAV files can still be reused.")
    stopped = [False]
    old_handlers = {}
    for number in (signal.SIGTERM, signal.SIGINT):
        old_handlers[number] = signal.signal(number, lambda *_: stopped.__setitem__(0, True))
    failures = 0
    cache_dir = Path(entries[0]["path"]).parent
    last_size_check, cache_bytes = -float("inf"), 0
    for entry in entries:
        if valid_wav(entry["path"]):
            if state["results"].get(entry["key"]) not in {"generated", "shared-hit"}:
                state["results"][entry["key"]] = "cached"
        elif state["results"].get(entry["key"]) in {"cached", "generated", "shared-hit"}:
            state["results"].pop(entry["key"])

    def save(status, reason=""):
        state.update(status=status, reason=reason, updatedAt=utc_now(), total=len(entries),
                     ready=sum(result in {"cached", "generated", "shared-hit"} for result in state["results"].values()),
                     failed=sum(result.startswith("failed") for result in state["results"].values()))
        atomic_json(state_path, state)

    try:
        save("running")
        for index, entry in enumerate(entries):
            key = entry["key"]
            state["current"] = {"index": index + 1, "key": key, "speaker": entry["speaker"], "priority": entry["priority"]}
            if stopped[0] or (job_dir / "STOP").exists():
                save("paused", "stop-requested")
                return state
            verify()
            if valid_wav(entry["path"]):
                failures = 0
                state["results"].setdefault(key, "cached")
                if state["results"][key].startswith("failed"):
                    state["results"][key] = "cached"
                if index % 25 == 0:
                    save("running")
                continue
            if Path(entry["path"]).exists():
                save("paused", "invalid-existing-wav:" + key)
                return state
            succeeded = False
            if state["attempts"].get(key, 0) >= max_attempts:
                if not state["results"].get(key, "").startswith("failed"):
                    state["results"][key] = "failed-attempt-limit"
                if index % 25 == 0:
                    save("running")
                # Historical failures are not new requests in this resumed run.
                continue
            while state["attempts"].get(key, 0) < max_attempts:
                if stopped[0] or (job_dir / "STOP").exists():
                    save("paused", "stop-requested")
                    return state
                verify()
                if valid_wav(entry["path"]):
                    state["results"][key] = "shared-hit"
                    succeeded = True
                    break
                if shutil.disk_usage(cache_dir).free < min_free_gib * GIB:
                    save("paused", "low-disk-space")
                    return state
                if time.monotonic() - last_size_check >= 60:
                    cache_bytes = sum(path.stat().st_size for path in cache_dir.glob("*.wav"))
                    last_size_check = time.monotonic()
                if cache_bytes >= max_cache_gib * GIB:
                    save("paused", "cache-size-limit")
                    return state
                if state["attemptedCharacters"] + len(entry["text"]) > max_characters:
                    save("paused", "job-character-budget")
                    return state
                state["attempts"][key] = state["attempts"].get(key, 0) + 1
                state["attemptedCharacters"] += len(entry["text"])
                save("running")
                status, cache_status = post(entry, request_timeout)
                verify()
                if status == 200 and valid_wav(entry["path"]):
                    state["results"][key] = "generated" if cache_status == "MISS" else "shared-hit"
                    cache_bytes += Path(entry["path"]).stat().st_size
                    succeeded = True
                    break
                state["results"][key] = "failed-http-" + str(status)
                if status in {401, 403, 429, 500} or 300 <= status < 400:
                    save("paused", "service-http-" + str(status))
                    return state
                if status not in RETRYABLE and status != 0:
                    break
                if state["attempts"][key] < max_attempts:
                    sleep(2)
            failures = 0 if succeeded else failures + 1
            save("running")
            print(json.dumps({"at": utc_now(), "position": index + 1, "total": len(entries), "ready": state["ready"],
                              "failed": state["failed"], "attemptedCharacters": state["attemptedCharacters"]}), flush=True)
            if failures >= 5:
                save("paused", "five-consecutive-failed-lines")
                return state
            sleep(delay)
        report = inspect_plan(entries, cache_dir)
        state["verification"] = report
        save("complete" if report["cached"] == report["total"] else "complete-with-failures")
        return state
    except Exception as error:
        save("paused", type(error).__name__ + ": " + str(error))
        raise
    finally:
        for number, handler in old_handlers.items():
            signal.signal(number, handler)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--app-root", type=Path, default=Path("/opt/novatech-tts"))
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--job-dir", type=Path, required=True)
    parser.add_argument("--run", action="store_true", help="Generate missing audio (paid API use); default is a read-only cache inspection.")
    parser.add_argument("--max-attempts", type=int, choices=(1, 2, 3), default=2)
    parser.add_argument("--max-attempted-characters", type=int, default=1000000)
    parser.add_argument("--min-free-gib", type=float, default=10)
    parser.add_argument("--max-cache-gib", type=float, default=10)
    args = parser.parse_args()
    if args.max_attempted_characters <= 0 or args.min_free_gib <= 0 or args.max_cache_gib <= 0:
        parser.error("Budgets and disk limits must be positive.")
    os.umask(0o077)
    root = args.app_root.resolve()
    args.job_dir.mkdir(parents=True, exist_ok=True)
    sys.path.insert(0, str(root))
    backend = importlib.import_module("app")
    if Path(backend.__file__).resolve() != root / "app.py":
        raise RuntimeError("Imported the wrong backend module.")
    manifest = load_manifest(args.manifest)
    live = verify_snapshot(root, manifest, backend)
    entries = build_plan(backend, manifest, live["model"])
    snapshot = {"manifestSha256": sha256(args.manifest), "profileSha256": manifest["profileSha256"],
                "backendSha256": manifest["backendSha256"], "model": live["model"]}
    report = inspect_plan(entries, backend.CACHE_DIR)
    report.update(snapshot, service=live, inspectedAt=utc_now())
    atomic_json(args.job_dir / "plan.json", report)
    print(json.dumps(report, ensure_ascii=False, indent=2), flush=True)
    if not args.run:
        return
    if report["invalid"]:
        raise RuntimeError("Invalid cached WAVs exist; inspect them before generating. Nothing was deleted.")
    def verify():
        if sha256(args.manifest) != snapshot["manifestSha256"]:
            raise RuntimeError("Manifest changed during the job.")
        verify_snapshot(root, manifest, backend, live)
    with job_lock(root / ".cloud-cache-warm.lock"):
        state = run_job(entries, args.job_dir, snapshot, verify, max_attempts=args.max_attempts,
                        max_characters=args.max_attempted_characters, min_free_gib=args.min_free_gib,
                        max_cache_gib=args.max_cache_gib)
    print(json.dumps({field: state[field] for field in ("status", "reason", "total", "ready", "failed", "attemptedCharacters")}), flush=True)


if __name__ == "__main__":
    main()
