"""Verify original coverage and prove pre-existing WAV bytes were preserved."""

import argparse
import json
from pathlib import Path
import re
import sys

import warm_cache as warm


def check_baseline(cache_dir, baseline):
    changed = []
    for key, expected in baseline.items():
        if not re.fullmatch(r"[0-9a-f]{64}", key):
            raise ValueError("Invalid baseline cache key.")
        path = cache_dir / (key + ".wav")
        if not path.is_file() or warm.sha256(path) != expected:
            changed.append(key)
    return changed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-job", type=Path, required=True)
    parser.add_argument("--baseline-job", type=Path, required=True)
    parser.add_argument("--app-root", type=Path, default=Path("/opt/novatech-tts"))
    args = parser.parse_args()
    root = args.app_root.resolve()
    sys.path.insert(0, str(root))
    import app as backend
    source = warm.load_manifest(args.source_job / "CloudDialogueManifest.json")
    if warm.sha256(root / "voice_profiles.json") != source["profileSha256"]:
        raise RuntimeError("Voice profiles changed.")
    model = warm.service_snapshot(backend)["model"]
    original_model = json.loads((args.source_job / "state.json").read_text())["fingerprint"]["model"]
    if model != original_model:
        raise RuntimeError("Model changed.")
    entries = warm.build_plan(backend, source, model)
    baseline = json.loads((args.baseline_job / "preserved_cache_sha256.json").read_text())
    report = warm.inspect_plan(entries, backend.CACHE_DIR)
    report.update(checkedAt=warm.utc_now(), baselineCount=len(baseline),
                  changedBaselineKeys=check_baseline(backend.CACHE_DIR, baseline))
    warm.atomic_json(args.baseline_job / "verification.json", report)
    print(json.dumps(report, indent=2))
    if report["changedBaselineKeys"] or report["invalid"]:
        raise RuntimeError("Cache preservation or WAV validation failed.")


if __name__ == "__main__":
    main()
