#!/usr/bin/env python3
"""Prepare, but do not activate, a backend release from a local Git commit."""
import argparse
import json
from pathlib import Path
import re
import subprocess
import sys


BACKEND = "Tools/TTSBackendPython/"
ALLOWLIST = "deploy/files.json"
CONSTRAINTS = "constraints-linux-py310.txt"
READY_MARKER = ".prepared"


def git(repo, *arguments):
    return subprocess.run(
        ["git", "-C", str(repo), *arguments], check=True, stdout=subprocess.PIPE
    ).stdout


def committed_files(repo, commit):
    # Reading blob IDs from this one tree excludes uncommitted edits and never
    # follows a symlink in either the checked-out source or the committed tree.
    entries = {}
    for entry in git(repo, "ls-tree", "--full-tree", "-r", "-z", commit, "--", BACKEND).split(b"\0"):
        if entry:
            header, path = entry.split(b"\t", 1)
            mode, _kind, blob_id = header.split()
            entries[path] = (mode, blob_id.decode("ascii"))

    def read_file(name):
        item = entries.get((BACKEND + name).encode("utf-8"))
        if item is None or item[0] not in (b"100644", b"100755"):
            raise ValueError(f"Missing or non-regular file in commit {commit}: {name}")
        return git(repo, "cat-file", "blob", item[1])

    names = json.loads(read_file(ALLOWLIST).decode("utf-8-sig"))
    if not isinstance(names, list):
        raise ValueError(f"{ALLOWLIST} must be an array of relative filenames")
    files = {}
    for name in names:
        if not isinstance(name, str) or not all(
            re.fullmatch(r"[A-Za-z0-9_][A-Za-z0-9_.-]*", part) for part in name.split("/")
        ):
            raise ValueError(f"Invalid release path in {ALLOWLIST}: {name!r}")
        if name in files or name.split("/", 1)[0] in {"cache", "quiz_data", CONSTRAINTS}:
            raise ValueError(f"Duplicate or reserved release path in {ALLOWLIST}: {name}")
        files[name] = read_file(name)
    if not {"app.py", "requirements.txt"}.issubset(files):
        raise ValueError(f"{ALLOWLIST} must include app.py and requirements.txt")
    files[CONSTRAINTS] = read_file(f"deploy/self-host/{CONSTRAINTS}")
    return files


def existing_directory(path):
    if not path.is_absolute() or path != path.resolve(strict=True) or not path.is_dir():
        raise ValueError(f"Use an existing absolute directory without symlinks or '..': {path}")
    return path


def prepare(repo, releases_root, state_root):
    if sys.platform != "linux" or sys.implementation.name != "cpython" or sys.version_info[:2] != (3, 10):
        raise ValueError("Run this tool with CPython 3.10 on the target Linux machine. "
                         f"{CONSTRAINTS} targets that environment.")
    repo = repo.resolve(strict=True)
    git_root = Path(git(repo, "rev-parse", "--show-toplevel").decode().strip()).resolve()
    if repo != git_root:
        raise ValueError(f"--repo must be the root of the Git checkout: {git_root}")
    roots = (repo, existing_directory(releases_root), existing_directory(state_root))
    for i, root in enumerate(roots):
        for other in roots[:i]:
            if root.is_relative_to(other) or other.is_relative_to(root):
                raise ValueError(f"Checkout, releases, and state must be separate directories: {root}, {other}")
    cache = existing_directory(state_root / "cache")
    existing_directory(state_root / "quiz_data")

    commit = git(repo, "rev-parse", "--verify", "HEAD^{commit}").decode("ascii").strip()
    if not re.fullmatch(r"(?:[0-9a-f]{40}|[0-9a-f]{64})", commit):
        raise ValueError("Git did not return a full commit ID")
    files = committed_files(repo, commit)
    release = releases_root / commit
    try:
        release.mkdir()  # An exclusive claim, including when two operators run this at once.
    except FileExistsError:
        raise ValueError(f"Release path already exists: {release}. No files were changed. "
                         f"A completed release has {READY_MARKER} containing its commit ID. "
                         "If a previous attempt failed, inspect it before retrying.") from None

    try:
        for name, content in files.items():
            target = release / name
            target.parent.mkdir(parents=True, exist_ok=True)
            with target.open("xb") as stream:
                stream.write(content)
        (release / "cache").symlink_to(cache, target_is_directory=True)

        # venv launchers embed absolute paths. Build directly in the final
        # release directory and publish the marker only after pip check passes.
        venv = release / ".venv"
        subprocess.run([sys.executable, "-m", "venv", str(venv)], cwd=release, check=True)
        pip = [str(venv / "bin" / "python"), "-I", "-m", "pip", "--isolated", "--disable-pip-version-check"]
        subprocess.run([*pip, "install", "-r", "requirements.txt", "-c", CONSTRAINTS], cwd=release, check=True)
        subprocess.run([*pip, "check"], cwd=release, check=True)
        marker = release / (READY_MARKER + ".tmp")
        marker.write_text(commit + "\n", encoding="ascii")
        marker.rename(release / READY_MARKER)
    except BaseException:
        print(f"Preparation interrupted for {release}. Do not activate an incomplete release. "
              f"If {READY_MARKER} is absent, confirm no preparation is still running, inspect and "
              "move the incomplete directory aside, then rerun the same command. Persistent state "
              "and the active release were not changed.", file=sys.stderr)
        raise
    return release


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=Path("."), help="Git checkout root (default: current directory)")
    parser.add_argument("--releases-root", type=Path, default=Path("/opt/novatech-backend/releases"),
                        help="existing directory for new immutable releases")
    parser.add_argument("--state-root", type=Path, default=Path("/var/lib/novatech-backend"),
                        help="existing persistent directory containing cache/ and quiz_data/")
    args = parser.parse_args()
    try:
        release = prepare(args.repo, args.releases_root, args.state_root)
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        parser.exit(1, f"Preparation failed: {error}\n")
    except KeyboardInterrupt:
        parser.exit(130, "Preparation interrupted.\n")
    print(f"Prepared {release}. The active service has not been changed.")


if __name__ == "__main__":
    main()
