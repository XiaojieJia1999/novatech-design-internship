"""Prepare missing-only repair inputs and preserve hashes of every existing clip."""

import argparse
import copy
import json
import os
from pathlib import Path
import sys

import warm_cache as warm


def prepare(backend, original, model):
    entries = warm.build_plan(backend, original, model)
    missing = {entry["key"] for entry in entries if not Path(entry["path"]).exists()}
    invalid = [entry["key"] for entry in entries if Path(entry["path"]).exists() and not warm.valid_wav(entry["path"])]
    if invalid:
        raise ValueError("Invalid existing WAVs require inspection; nothing will be replaced.")
    baseline = {entry["key"]: warm.sha256(entry["path"]) for entry in entries if entry["key"] not in missing}
    selected = []
    for entry in original["entries"]:
        key = warm.build_plan(backend, {"entries": [entry]}, model)[0]["key"]
        if key in missing:
            selected.append(copy.deepcopy(entry))
    result = copy.deepcopy(original)
    result["entries"] = selected
    return result, baseline, missing


def select_probe(entries, count):
    chosen = []
    speakers = set()
    for entry in entries:
        if entry["speaker"] not in speakers:
            chosen.append(entry)
            speakers.add(entry["speaker"])
    candidates = sorted(entries, key=lambda entry: -len(entry["text"])) + entries
    for entry in candidates:
        if len(chosen) >= count:
            break
        if entry not in chosen:
            chosen.append(entry)
    return chosen[:count]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-job", type=Path, required=True)
    parser.add_argument("--job-dir", type=Path, required=True)
    parser.add_argument("--expected-backend-sha256", required=True)
    parser.add_argument("--app-root", type=Path, default=Path("/opt/novatech-tts"))
    parser.add_argument("--probe-count", type=int, default=0)
    args = parser.parse_args()
    os.umask(0o077)
    root = args.app_root.resolve()
    for job in (args.source_job.resolve(), args.job_dir.resolve()):
        if job.parent != root / "cloud_cache_jobs":
            parser.error("Jobs must be direct children of cloud_cache_jobs.")
    if args.job_dir.exists():
        parser.error("Use a new repair job; never reset existing attempt records.")
    if not 0 <= args.probe_count <= 30:
        parser.error("Probe count must be 0..30.")
    sys.path.insert(0, str(root))
    import app as backend
    source = args.source_job / "CloudDialogueManifest.json"
    original = warm.load_manifest(source)
    state = json.loads((args.source_job / "state.json").read_text()) if (args.source_job / "state.json").exists() else None
    live = warm.service_snapshot(backend)
    if state and state["fingerprint"]["model"] != live["model"]:
        raise RuntimeError("Model changed; do not re-key old cached audio.")
    if warm.sha256(root / "voice_profiles.json") != original["profileSha256"]:
        raise RuntimeError("Voice profiles changed; cannot preserve the same cache keys.")
    if warm.sha256(root / "app.py") != args.expected_backend_sha256:
        raise RuntimeError("Backend is not the explicitly reviewed revision.")
    with warm.job_lock(root / ".cloud-cache-warm.lock"):
        manifest, baseline, missing = prepare(backend, original, live["model"])
        if not missing:
            print("All source entries already cached; no repair created.")
            return
        manifest.update(backendSha256=args.expected_backend_sha256, exportedAt=warm.utc_now(),
                        repairOf={"manifestSha256": warm.sha256(source), "sourceJob": str(args.source_job),
                                  "previousBackendSha256": original["backendSha256"], "reason": "Explicit missing-cache repair"})
        args.job_dir.mkdir(mode=0o700)
        warm.atomic_json(args.job_dir / "CloudDialogueManifest.json", manifest)
        warm.atomic_json(args.job_dir / "preserved_cache_sha256.json", baseline)
        warm.atomic_json(backend.DIAGNOSTIC_KEYS_PATH, sorted(missing))
        if args.probe_count:
            probe = args.job_dir.with_name(args.job_dir.name + "-probe")
            probe.mkdir(mode=0o700)
            sample = copy.deepcopy(manifest)
            sample["entries"] = select_probe(manifest["entries"], args.probe_count)
            warm.atomic_json(probe / "CloudDialogueManifest.json", sample)
        print(json.dumps({"job": str(args.job_dir), "missing": len(missing), "preserved": len(baseline),
                          "missingCharacters": sum(len(entry["text"]) for entry in manifest["entries"]),
                          "probeCount": min(args.probe_count, len(manifest["entries"]))}))


if __name__ == "__main__":
    main()
