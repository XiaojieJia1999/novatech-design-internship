"""Run once with sudo on Azure. Creates credentials without printing any secret."""
import os
import pwd
import secrets
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from quiz_api import password_hash
from quiz_core import DEFAULT_QUIZ_MODEL

environment = Path('/etc/novatech-tts.env')
credentials = Path('/home/azureuser/.novatech-quiz-admin.txt')
text = environment.read_text(encoding='utf-8')
present = {line.split('=', 1)[0].strip() for line in text.splitlines() if '=' in line and not line.lstrip().startswith('#')}
required = {'QUIZ_ADMIN_PASSWORD_HASH', 'QUIZ_SESSION_SECRET'}
if required <= present:
    print('Quiz administration is already configured. Existing credentials preserved.')
    sys.exit(0)
if present & required:
    raise SystemExit('Partial quiz credentials exist; reconcile them before initial setup.')
if credentials.exists():
    raise SystemExit('A credentials file already exists; refusing to overwrite it.')
password = secrets.token_urlsafe(24)
secret = secrets.token_hex(32)
addition = '\n# Question library administration\nQUIZ_ADMIN_USERNAME=admin\n'
addition += 'QUIZ_ADMIN_PASSWORD_HASH=' + password_hash(password) + '\nQUIZ_SESSION_SECRET=' + secret + '\n'
addition += 'QUIZ_COOKIE_SECURE=1\n'
if 'QUIZ_MODEL' not in present:
    addition += 'QUIZ_MODEL=' + DEFAULT_QUIZ_MODEL + '\n'
    if 'QUIZ_REASONING_EFFORT' not in present:
        addition += 'QUIZ_REASONING_EFFORT=low\n'
addition += 'QUIZ_DATA_DIR=/opt/novatech-tts/quiz_data\n'
with credentials.open('x', encoding='utf-8') as stream:
    os.chmod(credentials, 0o600)
    stream.write('NovaTech Question Library\nURL: https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions\nUsername: admin\nPassword: ' + password + '\n')
account = pwd.getpwnam('azureuser')
os.chown(credentials, account.pw_uid, account.pw_gid)
temporary = environment.with_suffix('.quiz-tmp')
descriptor = os.open(temporary, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
with os.fdopen(descriptor, 'w', encoding='utf-8') as stream:
    stream.write(text.rstrip() + '\n' + addition)
    stream.flush()
    os.fsync(stream.fileno())
os.replace(temporary, environment)
print('Quiz administration configured; credentials saved in the private operator file.')
