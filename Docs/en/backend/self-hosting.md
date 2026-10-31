# Run the optional backend on your own server

[中文](../../zh/backend/self-hosting.md) · **English**

**To play the game**, clone the project with Git LFS and open `MainMenu` in Unity 6000.3.6f1. The shipped client can use the existing hosted service. On Windows it can also use bundled questions and Kokoro speech in Offline mode. Player progress and saves live on the player's computer. [Unity setup](../../../README.md) · [Offline settings](../systems/audio/settings.md)

**To run a separate question library or supply your own cloud speech**, follow the steps below. The result is one FastAPI process behind Caddy at your own HTTPS domain. An empty installation contains the curriculum and question templates. It starts with no published sets, generated audio, or administrator account from the hosted service.

## 1. Prepare a dedicated Ubuntu host

Use Ubuntu Server 22.04 LTS x86-64 with systemd, Python 3.10, a sudo-capable login, and a domain you control. Point its DNS A record to the host. Publish an AAAA record only if IPv6 reaches this VM. Allow inbound TCP 80 and 443 in both the provider's network rules and the host firewall. Keep port 8787 private. Caddy obtains a publicly trusted certificate for the domain. [Caddy HTTPS prerequisites](https://caddyserver.com/docs/automatic-https)

```bash
sudo apt-get update
sudo apt-get install -y git python3 python3-venv curl
python3 --version
```

Install Caddy 2 using its official Ubuntu package instructions and check `caddy version`. The existing service uses Python 3.10.12 and Caddy 2.11.4. The release helper applies the project's requirements and the Linux/Python 3.10 version constraints from the selected Git revision. [Install Caddy on Ubuntu](https://caddyserver.com/docs/install#debian-ubuntu-raspbian) · [Python dependency constraints](../../../Tools/TTSBackendPython/deploy/self-host/constraints-linux-py310.txt)

## 2. Get the source and prepare one release

Run the commands as your ordinary deployment user in **one Bash session**. The SSH clone URL below requires read access to the repository. You can substitute your authorized HTTPS clone URL. A backend-only checkout needs neither Unity nor its LFS model.

```bash
git clone --filter=blob:none --sparse git@github.com:livy365/novatech-design-internship.git novatech-source
cd novatech-source
git sparse-checkout set Tools/TTSBackendPython
# To match a specific game build, run git switch --detach <its-commit> here.
REV=$(git rev-parse HEAD)
TOOLS="$PWD/Tools/TTSBackendPython/deploy/self-host"
BASE=/opt/novatech-backend
STATE=/var/lib/novatech-backend
RELEASE="$BASE/releases/$REV"
printf 'Backend revision: %s\n' "$REV"
```

On this new VM, create a dedicated account, a release directory writable by your deployment user, and state directories writable by the service.

```bash
sudo useradd --system --user-group --home-dir "$STATE" --no-create-home --shell /usr/sbin/nologin novatech
sudo install -d -m 0755 "$BASE" "$STATE"
sudo install -d -o "$(id -un)" -g "$(id -gn)" -m 0755 "$BASE/releases"
sudo install -d -o novatech -g novatech -m 0750 "$STATE/cache" "$STATE/quiz_data"
umask 022
python3 "$TOOLS/prepare-release.py" --repo "$PWD"
```

Continue only after the helper succeeds. It exports the committed backend files, builds a virtual environment at its final path and connects the release's `cache` to persistent storage. Confirm `cat "$RELEASE/.prepared"` prints `$REV`. If a previous attempt failed, inspect that SHA directory and move it aside once no preparation is running. Then rerun the helper. A prepared release can be reused as it is. [Release helper](../../../Tools/TTSBackendPython/deploy/self-host/prepare-release.py)

## 3. Create credentials and check the service on loopback

Run the initializer once. Enter a new password (12–256 characters) for administrator `admin`. Leave the upstream API key blank to use manual question editing and publication only. The initializer generates a session secret and creates a private file for systemd to read directly. Keep it out of Git and backups shared with players. [Environment initializer](../../../Tools/TTSBackendPython/deploy/self-host/init-env.py)

```bash
sudo "$RELEASE/.venv/bin/python" "$TOOLS/init-env.py" --app-dir "$RELEASE" --output /etc/novatech-backend.env
sudo ln -s "$RELEASE" "$BASE/current"
sudo install -m 0644 "$TOOLS/novatech-backend.service" /etc/systemd/system/novatech-backend.service
sudo systemctl daemon-reload
sudo systemctl enable --now novatech-backend
curl -fsS --retry 10 --retry-connrefused http://127.0.0.1:8787/health
```

Expect `{"ok":true}`. If that fails, run `sudo journalctl -u novatech-backend -n 50 --no-pager`. Check the release path, its Python environment and permissions on both state directories. Keep one worker and one running service per question library. [Service unit](../../../Tools/TTSBackendPython/deploy/self-host/novatech-backend.service)

## 4. Expose the service over HTTPS

Enter the real DNS hostname, without a scheme or path. The commands install a single-site configuration on a **fresh dedicated VM**. If your Caddy already serves other sites, add just this site's block to the existing configuration, then validate the combined file before reloading.

```bash
read -rp "Public DNS hostname: " DOMAIN
SITE=$(mktemp)
sed "s/backend\.example\.com/$DOMAIN/" "$TOOLS/Caddyfile.example" > "$SITE"
caddy validate --config "$SITE" --adapter caddyfile &&
  sudo install -m 0644 "$SITE" /etc/caddy/Caddyfile &&
  sudo systemctl enable --now caddy &&
  sudo systemctl reload caddy
curl -fsS "https://$DOMAIN/health"
```

Allow time for Caddy to obtain its first certificate. Visit `https://YOUR-DOMAIN/admin/questions` from another computer and sign in. A healthy host returns HTTP 200 on `/health` and serves the editor on `/admin/questions`. Its root `/` returns 404 by design. If loopback works but HTTPS does not, check DNS, both firewalls and `sudo journalctl -u caddy -n 50 --no-pager`. Keep `QUIZ_COOKIE_SECURE=1` on HTTPS. [Caddy site template](../../../Tools/TTSBackendPython/deploy/self-host/Caddyfile.example)

## 5. Publish and retrieve a set without an API key

The sparse checkout includes the server's curriculum. Use its Mechatronics version to test the same request a matching Unity client sends.

```bash
VERSION=$(python3 -c 'import json, sys; rooms = json.load(open(sys.argv[1]))["rooms"]; print(next(r["curriculumVersion"] for r in rooms if r["roomId"] == "mechatronics"))' "$RELEASE/quiz_curriculum.json")
NEXT="https://$DOMAIN/quiz/v1/rooms/mechatronics/next?curriculumVersion=$VERSION&schemaVersion=3"
curl -sS -o /dev/null -w '%{http_code}\n' "$NEXT&after=0"
```

1. Expect **204** on an empty host. In the editor, choose **Mechatronics**, give the set a title and select **Create from template**. Review the questions and answers, then use **Save and validate**. Confirm review and select **Publish to game**. [Question editor guide](../../../Tools/TTSBackendPython/QUESTION_LIBRARY.md)
2. Run `curl -fsS "$NEXT&after=0" | python3 -m json.tool`. Expect **200**, `roomId` equal to `mechatronics`, the matching curriculum version and a positive `publishSequence`. Replace `0` with that sequence in the first command. Expect **204** if this is the only published set.
3. On this new host, run `sudo systemctl restart novatech-backend`. After loopback health succeeds again, repeat the download with `after=0`. The same set ID and sequence should still be present.

New cloud speech and **Generate with AI** require an upstream key with access to the configured models. The health and template checks do not call AI. The public `/tts` route accepts requests without a game-client token and requires a server key even for cache hits. Before enabling it, choose an audience/access policy and set positive `TTS_RATE_LIMIT_PER_MINUTE` and `TTS_DAILY_GENERATION_CHARACTER_LIMIT` values appropriate to your budget. Put changes in the private environment file and restart the service. [Speech settings and limits](speech-service.md)

**Optional paid speech check.** If you have enabled cloud synthesis and want to test it, request one short line. Expect HTTP 200 with WAV audio. `X-TTS-Cache: MISS` means the server synthesized the line. `HIT` or `WAIT-HIT` means it served an existing result.

```bash
WAV=$(mktemp --suffix=.wav)
curl -fsS -D - -o "$WAV" -H 'Content-Type: application/json' \
  --data '{"speaker":"Nick","text":"Welcome to NovaTech."}' "https://$DOMAIN/tts" &&
  python3 -c 'import sys, wave; w = wave.open(sys.argv[1]); print(w.getframerate(), "Hz,", w.getnframes(), "frames")' "$WAV"
```

## 6. Point your own Unity build at the new domain

In a **full game clone** at the same Git revision, update the settings below and rebuild the Player. Replace the example `https://backend.example.com` with the HTTPS domain you configured in step 4. Starting a backend on another host does not redirect existing installations.

| Feature | What to edit in your clone |
| --- | --- |
| Dialogue and preloading | Set the `ttsEndpoint` on dialogue controllers in the 15 gameplay scenes, all four `endpoint` entries in the [room speech catalog](../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset), and `DefaultTtsEndpoint` in [DialogueTtsController.cs](../../../Assets/Scripts/Audio/DialogueTtsController.cs) to your speech endpoint, for example `https://backend.example.com/tts`. |
| Published questions | Set `baseUrl` in [RemoteQuizSettings.json](../../../Assets/Resources/Training/RemoteQuizSettings.json) to your base URL, for example `https://backend.example.com`. Preserve the room IDs and curriculum contracts. If you regenerate settings, update the URL written by the [curriculum exporter](../../../Tools/TTSBackendPython/export_quiz_curriculum.py). |
| Web editor | In [MainMenu](../../../Assets/Scenes/MainMenu.unity), set the `OpenWebPageOnClick` URL on `ButtonEnterEditor` to your administration page, for example `https://backend.example.com/admin/questions`, and save the scene. |

From the game repository root, search by configuration field to locate the relevant files. The `-l` flag lists filenames without displaying addresses or changing files.

```bash
git grep -l -E 'ttsEndpoint:|endpoint: https://|DefaultTtsEndpoint =|"baseUrl"|url: https://.*/admin/questions' -- Assets/Scenes Assets/Scripts Assets/Resources
```

If you reuse the existing site's maintenance tools, also check `Backend.ps1` (health-check target), `Caddyfile` (site domain), and `configure_quiz_admin.py` (URL in the administrator instructions) under `Tools/TTSBackendPython/deploy/`. For a new installation, use the `self-host/Caddyfile.example` from step 4. Its upstream target `127.0.0.1:8787` points to the server itself.

From `MainMenu`, check that **Enter Editor** opens your domain. Start **New Game** in a fresh slot and enter the room you published for. Check for a successful `/quiz/v1/rooms/mechatronics/next` request in your service log. In the Unity Console, `RemoteQuiz: Frozen set` followed by the published set ID confirms the game selected it. An existing save can keep a previous pack or cursor. To verify offline play, enable **Offline mode** and begin a fresh round on Windows. Check the built-in questions, local speech and locally saved progress. [Game flow](../overview/internship-flow.md) · [Audio settings](../systems/audio/settings.md)

## Updates and recovery

Keep the Git SHA with the release. Preserve `/etc/novatech-backend.env` privately and back up `/var/lib/novatech-backend/{quiz_data,cache}` with the service stopped so the files form a consistent snapshot. The state includes published questions and generated WAVs. Back it up independently of Git.

For an update, check out the intended commit, record the current link with `readlink -f "$BASE/current"` and repeat the release preparation for the new SHA. Compare any unit or configuration changes. With no active generation job, stop the service, take the backup, switch `current` to the prepared release with `sudo ln -sfnT "$RELEASE" "$BASE/current"`, start it and repeat the health and pack checks. To roll back, stop the service and use the same command with the recorded previous release. Restore matching state/configuration if the new release changed their format. The separately documented `Backend.ps1` operates the original Azure installation and checks its public URL. [Hosted service maintenance](README.md)
