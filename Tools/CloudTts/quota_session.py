"""One supervised warm-cache run with a reboot-volatile quota override.

Install a root-owned copy under RUNTIME before launching via systemd-run.
ExecStopPost must invoke `restore` even when `run` fails or is terminated.
"""

import argparse
import json
import os
from pathlib import Path
import signal
import subprocess
import sys
import time
import urllib.request


APP = Path("/opt/novatech-tts")
RUNTIME = Path("/run/novatech-cloud-cache")
ENVIRONMENT = RUNTIME / "quota.env"
DROPIN = Path("/run/systemd/system/novatech-tts.service.d/90-cloud-cache-quota.conf")
RECORD = RUNTIME / "session.json"
UNIT = "novatech-cloud-cache-once"
LIMIT_KEY = "TTS_DAILY_GENERATION_CHARACTER_LIMIT"
TEMPORARY_LIMIT = 600000
BASE_LIMIT = 100000
ENV_CONTENT = f"{LIMIT_KEY}={TEMPORARY_LIMIT}\n"
DROPIN_CONTENT = f"[Service]\nEnvironmentFile={ENVIRONMENT}\n"


def command(*arguments):
    return subprocess.run(list(arguments), check=True, text=True, capture_output=True, timeout=90).stdout.strip()


def live_limit():
    pid = int(command("systemctl", "show", "novatech-tts", "--property=MainPID", "--value"))
    if pid <= 0:
        raise RuntimeError("Backend is not running.")
    for field in Path(f"/proc/{pid}/environ").read_bytes().split(b"\0"):
        key, _, value = field.partition(b"=")
        if key == LIMIT_KEY.encode():
            return int(value)
    return BASE_LIMIT


def healthy():
    for _ in range(20):
        try:
            with urllib.request.urlopen("http://127.0.0.1:8787/health", timeout=2) as response:
                if json.load(response).get("ok") is True:
                    return
        except (OSError, ValueError):
            pass
        time.sleep(1)
    raise RuntimeError("Backend health check failed.")


def record(status, **fields):
    previous = json.loads(RECORD.read_text()) if RECORD.exists() else {}
    previous.update(status=status, updatedAt=time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), **fields)
    temporary = RECORD.with_suffix(".tmp")
    temporary.write_text(json.dumps(previous, indent=2) + "\n")
    os.replace(temporary, RECORD)
    print(json.dumps(previous), flush=True)


def check_owned_configuration():
    for path, expected in ((ENVIRONMENT, ENV_CONTENT), (DROPIN, DROPIN_CONTENT)):
        if path.is_symlink() or (path.exists() and path.read_text() != expected):
            raise RuntimeError("Unexpected temporary configuration: " + str(path))


def apply_limit():
    if ENVIRONMENT.exists() or DROPIN.exists():
        raise RuntimeError("A temporary quota override already exists.")
    if live_limit() != BASE_LIMIT:
        raise RuntimeError("Expected the original 100000-character quota before starting.")
    DROPIN.parent.mkdir(parents=True, exist_ok=True)
    record("applying", temporaryLimit=TEMPORARY_LIMIT, restoreLimit=BASE_LIMIT)
    ENVIRONMENT.write_text(ENV_CONTENT)
    os.chmod(ENVIRONMENT, 0o600)
    DROPIN.write_text(DROPIN_CONTENT)
    command("systemctl", "daemon-reload")
    command("systemctl", "restart", "novatech-tts")
    healthy()
    if live_limit() != TEMPORARY_LIMIT:
        raise RuntimeError("Temporary quota did not take effect.")
    record("active", effectiveLimit=TEMPORARY_LIMIT)


def restore():
    check_owned_configuration()
    state = json.loads(RECORD.read_text()) if RECORD.exists() else {}
    changed = ENVIRONMENT.exists() or DROPIN.exists() or state.get("status") in {
        "applying", "active", "worker-exited", "restoring", "restore-failed"}
    if not changed:
        return
    record("restoring")
    # Only remove these exact, checked files; the permanent environment stays untouched.
    DROPIN.unlink(missing_ok=True)
    ENVIRONMENT.unlink(missing_ok=True)
    error_name = ""
    for attempt in range(3):
        try:
            command("systemctl", "daemon-reload")
            command("systemctl", "restart", "novatech-tts")
            healthy()
            if live_limit() != BASE_LIMIT:
                raise RuntimeError("The permanent quota no longer matches the original 100000 limit.")
            record("restored", effectiveLimit=BASE_LIMIT)
            return
        except Exception as error:
            error_name = type(error).__name__
            time.sleep(attempt + 1)
    record("restore-failed", errorType=error_name)
    raise RuntimeError("Temporary files removed, but live quota/health restoration needs inspection.")


def validate_job(job):
    job = Path(job).resolve()
    if job.parent != APP / "cloud_cache_jobs" or not (job / "CloudDialogueManifest.json").is_file():
        raise ValueError("Expected an existing direct child of cloud_cache_jobs with a manifest.")
    library = APP / "quiz_data/library.json"
    if library.exists() and any(item.get("status") == "running" for item in
                                json.loads(library.read_text()).get("jobs", {}).values()):
        raise RuntimeError("An AI question-generation job is running; do not restart the backend.")
    return job


def run(job):
    import pwd
    sys.path.insert(0, str(APP / "cloud_cache_tools"))
    from warm_cache import atomic_json, job_lock, utc_now
    job = validate_job(job)
    worker = APP / "cloud_cache_tools/warm_cache.py"
    account = pwd.getpwnam("azureuser")
    stopping = [False]
    for number in (signal.SIGINT, signal.SIGTERM):
        signal.signal(number, lambda *_: stopping.__setitem__(0, True))
    with job_lock(APP / ".cloud-cache-launch.lock"):
        # Preflight under the worker lock before changing the live quota.
        with job_lock(APP / ".cloud-cache-warm.lock"):
            command(str(APP / ".venv/bin/python"), str(worker), "--manifest",
                    str(job / "CloudDialogueManifest.json"), "--job-dir", str(job), "--app-root", str(APP))
            if stopping[0]:
                return
            apply_limit()
        if stopping[0]:
            return
        (job / "STOP").unlink(missing_ok=True)
        arguments = [str(APP / ".venv/bin/python"), "-u", str(worker), "--manifest",
                     str(job / "CloudDialogueManifest.json"), "--job-dir", str(job), "--app-root", str(APP), "--run"]
        with (job / "worker.log").open("ab") as log:
            child = subprocess.Popen(arguments, cwd=APP, stdin=subprocess.DEVNULL, stdout=log,
                                     stderr=subprocess.STDOUT, start_new_session=True,
                                     user=account.pw_uid, group=account.pw_gid, extra_groups=[])
        atomic_json(job / "process.json", {"pid": child.pid, "startedAt": utc_now(), "supervisor": UNIT})
        os.chown(job / "process.json", account.pw_uid, account.pw_gid)
        record("active", workerPid=child.pid, job=str(job), effectiveLimit=TEMPORARY_LIMIT)
    signalled = False
    while child.poll() is None:
        if stopping[0] and not signalled:
            try:
                os.killpg(child.pid, signal.SIGTERM)
            except ProcessLookupError:
                pass
            signalled = True
        time.sleep(1)
    record("worker-exited", workerExitCode=child.returncode)
    if child.returncode:
        raise RuntimeError("Cache worker exited unsuccessfully; ExecStopPost will restore the quota.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("run", "restore", "status"))
    parser.add_argument("--job-dir", type=Path)
    args = parser.parse_args()
    if os.geteuid() != 0:
        parser.error("Run this maintenance supervisor as root.")
    os.umask(0o077)
    if args.action == "status":
        print(json.dumps({"effectiveLimit": live_limit(), "session":
                          json.loads(RECORD.read_text()) if RECORD.exists() else None}, indent=2))
    elif args.action == "restore":
        restore()
    elif args.job_dir is None:
        parser.error("run requires --job-dir")
    else:
        run(args.job_dir)


if __name__ == "__main__":
    main()
