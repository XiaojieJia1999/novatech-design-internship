"""Initialize a private systemd EnvironmentFile for a new NovaTech backend."""

import argparse
import getpass
import os
from pathlib import Path
import re
import secrets
import sys
import tempfile
import warnings


def read_settings(app_dir, username):
    if not (app_dir / "quiz_api.py").is_file():
        raise ValueError("The release directory must contain quiz_api.py.")
    if not re.fullmatch(r"[A-Za-z0-9_.-]{1,80}", username):
        raise ValueError("Use 1–80 letters, digits, dots, hyphens, or underscores for the username.")

    # app.py loads local configuration and initializes writable stores on import.
    # quiz_api defines the login hash without starting the service or opening its stores.
    sys.path.insert(0, str(app_dir))
    try:
        from quiz_api import password_hash
    finally:
        sys.path.pop(0)

    with warnings.catch_warnings():
        # getpass can fall back to echoed input when it cannot open a terminal.
        warnings.simplefilter("error", getpass.GetPassWarning)
        password = getpass.getpass("New question administrator password (12–256 characters): ")
        if not 12 <= len(password) <= 256:
            raise ValueError("The password must contain 12–256 characters.")
        if password != getpass.getpass("Confirm the administrator password: "):
            raise ValueError("The passwords do not match.")
        api_key = getpass.getpass("OpenAI API key (leave blank to skip): ")

    # Single quotes in the EnvironmentFile preserve the dollar signs in the PBKDF2 hash.
    if any(not 33 <= ord(c) <= 126 or c == "'" for c in api_key):
        raise ValueError("The API key must contain printable ASCII without whitespace or single quotes.")
    return {
        "QUIZ_ADMIN_USERNAME": username,
        "QUIZ_ADMIN_PASSWORD_HASH": password_hash(password),
        "QUIZ_SESSION_SECRET": secrets.token_hex(32),
        "QUIZ_COOKIE_SECURE": "1",
        "OPENAI_API_KEY": api_key,
    }


def create_private_file(output, settings):
    # Publish the complete file without replacing anything created while credentials
    # were entered. POSIX rename would overwrite an existing destination.
    staged = None
    try:
        with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", newline="\n",
                                         dir=output.parent, prefix=".novatech-env-", delete=False) as handle:
            staged = Path(handle.name)
            if os.name == "posix":
                os.fchmod(handle.fileno(), 0o600)
            for name, value in settings.items():
                handle.write(f"{name}='{value}'\n")
            handle.flush()
            os.fsync(handle.fileno())
        if os.name == "nt":
            os.rename(staged, output)  # Windows rename refuses an existing destination.
        else:
            os.link(staged, output)
    finally:
        if staged is not None:
            staged.unlink(missing_ok=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--app-dir", type=Path, default=Path("/opt/novatech-backend/current"),
                        help="trusted backend release containing quiz_api.py (default: %(default)s)")
    parser.add_argument("--output", type=Path, default=Path("/etc/novatech-backend.env"),
                        help="new environment file, never overwritten (default: %(default)s)")
    parser.add_argument("--username", default="admin", help="question administrator username (default: admin)")
    args = parser.parse_args()
    try:
        if os.path.lexists(args.output):
            raise FileExistsError
        if not args.output.parent.is_dir():
            raise ValueError("The output directory must already exist.")
        settings = read_settings(args.app_dir.resolve(), args.username)
        create_private_file(args.output, settings)
    except FileExistsError:
        parser.exit(1, "The output path already exists. Existing configuration was preserved.\n")
    except (EOFError, KeyboardInterrupt, getpass.GetPassWarning):
        parser.exit(1, "Initialization cancelled. Enter credentials in an interactive terminal.\n")
    except ImportError:
        parser.exit(1, "Use the release's Python environment with requirements.txt installed.\n")
    except (OSError, ValueError) as exc:
        parser.exit(1, f"Initialization failed: {exc}\n")
    print(f"Created {args.output}. Keep this private configuration outside version control.")


if __name__ == "__main__":
    sys.dont_write_bytecode = True
    main()
