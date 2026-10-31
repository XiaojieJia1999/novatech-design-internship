"""Start, inspect or stop a detached cloud-cache worker on the backend VM."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

from warm_cache import atomic_json, job_lock, utc_now


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("start", "status", "stop"))
    parser.add_argument("--job-dir", type=Path, required=True)
    parser.add_argument("--app-root", type=Path, default=Path("/opt/novatech-tts"))
    args = parser.parse_args()
    os.umask(0o077)
    job = args.job_dir.resolve()
    root = args.app_root.resolve()
    if job.parent != root / "cloud_cache_jobs" or not job.is_dir():
        parser.error("Job must be an existing direct child of app-root/cloud_cache_jobs.")
    worker = Path(__file__).resolve().with_name("warm_cache.py")
    manifest = job / "CloudDialogueManifest.json"
    process_file = job / "process.json"
    with job_lock(root / ".cloud-cache-launch.lock"):
        process = json.loads(process_file.read_text()) if process_file.exists() else {}
        pid = process.get("pid", 0)
        try:
            command = Path(f"/proc/{pid}/cmdline").read_bytes().split(b"\0") if pid else []
            running = str(worker).encode() in command and str(job).encode() in command
        except OSError:
            running = False
        if args.action == "start" and not running:
            if not manifest.is_file():
                parser.error("Missing CloudDialogueManifest.json in job directory.")
            (job / "STOP").unlink(missing_ok=True)
            command = [sys.executable, "-u", str(worker), "--manifest", str(manifest), "--job-dir", str(job),
                       "--app-root", str(root), "--run"]
            with (job / "worker.log").open("ab") as log:
                child = subprocess.Popen(command, cwd=root, stdin=subprocess.DEVNULL, stdout=log,
                                         stderr=subprocess.STDOUT, start_new_session=True)
            process = {"pid": child.pid, "startedAt": utc_now()}
            atomic_json(process_file, process)
            running = True
        elif args.action == "stop":
            (job / "STOP").touch()
        state_file = job / "state.json"
        state = json.loads(state_file.read_text(encoding="utf-8")) if state_file.exists() else {}
        print(json.dumps({"process": process, "running": running, "stopRequested": (job / "STOP").exists(),
                          "job": str(job), "state": {key: state.get(key) for key in
                          ("status", "reason", "total", "ready", "failed", "attemptedCharacters", "updatedAt", "current")}}, indent=2))


if __name__ == "__main__":
    main()
