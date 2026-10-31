"""Loopback-only UI verification server. Generation is mocked and cannot incur AI charges."""
import copy
import os
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'Tools/TTSBackendPython'))
from fastapi import FastAPI
from quiz_api import install_quiz, password_hash
import uvicorn

os.environ.update(QUIZ_ADMIN_PASSWORD_HASH=password_hash('quiz-preview-only'), QUIZ_SESSION_SECRET='local-ui-verification-' * 3,
                  QUIZ_COOKIE_SECURE='0', OPENAI_API_KEY='mock-generator-no-api-call')
app = FastAPI()
install_quiz(app, root / 'Temp/QuizVerification/preview_data', lambda room, guidance: copy.deepcopy(room['steps']))
uvicorn.run(app, host='127.0.0.1', port=8790)
