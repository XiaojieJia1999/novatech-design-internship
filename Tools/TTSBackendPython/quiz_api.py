"""Single-admin question library. Kept separate from the existing TTS endpoints."""
import base64
import copy
import hashlib
import hmac
import json
import os
import secrets
import threading
import time
from collections import defaultdict, deque
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from fastapi import HTTPException, Query, Request
from fastapi.responses import FileResponse, JSONResponse, Response
from pydantic import BaseModel, ConfigDict, Field

from quiz_core import QuizStore, generate_steps, generation_config, generation_timeout_seconds, now, task_id
from quiz_diagnostics import failure_details, log_generation_summary, sanitize_diagnostics

HERE = Path(__file__).resolve().parent
COOKIE = 'quiz_admin'


def password_hash(password):
    salt = secrets.token_hex(16)
    digest = hashlib.pbkdf2_hmac('sha256', password.encode(), bytes.fromhex(salt), 600000).hex()
    return f'pbkdf2_sha256$600000${salt}${digest}'


def password_matches(password, encoded):
    try:
        algorithm, rounds, salt, expected = encoded.split('$')
        if algorithm != 'pbkdf2_sha256' or not 100000 <= int(rounds) <= 2000000:
            return False
        actual = hashlib.pbkdf2_hmac('sha256', password.encode(), bytes.fromhex(salt), int(rounds)).hex()
        return hmac.compare_digest(actual, expected)
    except (ValueError, TypeError):
        return False


class Login(BaseModel):
    username: str = Field(max_length=80)
    password: str = Field(max_length=256)


class NewSet(BaseModel):
    model_config = ConfigDict(extra='forbid')
    roomId: str = Field(max_length=40)
    title: str = Field(min_length=1, max_length=100)


class Generate(NewSet):
    guidance: str = Field(default='', max_length=2000)
    requestId: str = Field(pattern=r'^[a-zA-Z0-9-]{16,80}$')


class Edit(BaseModel):
    model_config = ConfigDict(extra='forbid')
    revision: int = Field(ge=1)
    title: str = Field(min_length=1, max_length=100)
    steps: list = Field(max_length=100)


class Revision(BaseModel):
    model_config = ConfigDict(extra='forbid')
    revision: int = Field(ge=1)
    reviewed: bool = False


def install_quiz(app, directory=None, generator=generate_steps):
    store = QuizStore(directory or os.getenv('QUIZ_DATA_DIR', str(HERE / 'quiz_data')), HERE / 'quiz_curriculum.json')
    executor = ThreadPoolExecutor(max_workers=1, thread_name_prefix='quiz-generation')
    attempts = defaultdict(deque)
    auth_lock = threading.Lock()
    app.state.quiz_store = store

    def secret():
        value = os.getenv('QUIZ_SESSION_SECRET', '')
        if len(value) < 32 or not os.getenv('QUIZ_ADMIN_PASSWORD_HASH'):
            raise HTTPException(503, 'Question administration has not been configured.')
        return value.encode()

    def sign(value):
        return hmac.new(secret(), value.encode(), hashlib.sha256).hexdigest()

    def require_admin(request, write=False):
        token = request.cookies.get(COOKIE, '')
        try:
            data, signature = token.rsplit('.', 1)
            if not hmac.compare_digest(sign(data), signature):
                raise ValueError()
            expiry, nonce = data.split(':')
            if int(expiry) < int(time.time()) or len(nonce) != 32:
                raise ValueError()
        except (ValueError, TypeError):
            raise HTTPException(401, 'Please sign in.')
        csrf = sign('csrf:' + token)
        if write and not hmac.compare_digest(request.headers.get('x-csrf-token', ''), csrf):
            raise HTTPException(403, 'Session token missing. Reload the page.')
        return csrf

    def pack_view(pack):
        return {**copy.deepcopy(pack), 'validationErrors': store.errors(pack)}

    def translate_error(exc):
        if isinstance(exc, KeyError):
            return HTTPException(404, 'Question set not found.')
        if isinstance(exc, RuntimeError):
            return HTTPException(409, str(exc))
        return HTTPException(422, str(exc))

    @app.middleware('http')
    async def quiz_headers(request: Request, call_next):
        is_admin = request.url.path.startswith('/admin/')
        if is_admin and request.method in {'POST', 'PUT', 'DELETE'}:
            if (HERE / '.quiz-explanation-upgrade').exists():
                return JSONResponse(
                    {'detail': 'Question administration is being updated. Try again shortly.'},
                    status_code=503, headers={'Retry-After': '30', 'Cache-Control': 'no-store'})
            # Bound actual bytes, including requests without a Content-Length header.
            data = bytearray()
            async for chunk in request.stream():
                data.extend(chunk)
                if len(data) > 1024 * 1024:
                    return JSONResponse({'detail': 'Request exceeds 1 MB.'}, status_code=413)
            request._body = bytes(data)
            origin = request.headers.get('origin')
            if origin and origin != str(request.base_url).rstrip('/'):
                return JSONResponse({'detail': 'Cross-origin administration is not allowed.'}, status_code=403)
        response = await call_next(request)
        if is_admin or request.url.path.startswith('/quiz/'):
            response.headers['Cache-Control'] = 'no-store'
            response.headers['X-Content-Type-Options'] = 'nosniff'
        if is_admin:
            response.headers['Content-Security-Policy'] = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'"
            response.headers['Referrer-Policy'] = 'same-origin'
        if request.url.path.startswith('/quiz/'):
            response.headers['Access-Control-Allow-Origin'] = '*'
        return response

    @app.get('/admin/questions', include_in_schema=False)
    def admin_page():
        return FileResponse(HERE / 'quiz_admin/index.html')

    @app.get('/admin/assets/{name}', include_in_schema=False)
    def admin_asset(name: str):
        if name not in {'admin.css', 'admin.js'}:
            raise HTTPException(404)
        return FileResponse(HERE / 'quiz_admin' / name)

    @app.post('/admin/api/login')
    def login(body: Login, request: Request):
        secret()
        ip = request.client.host if request.client else 'unknown'
        with auth_lock:
            cutoff = time.monotonic() - 300
            for key in list(attempts):
                while attempts[key] and attempts[key][0] < cutoff:
                    attempts[key].popleft()
                if not attempts[key]:
                    del attempts[key]
            if len(attempts[ip]) >= 8:
                raise HTTPException(429, 'Too many attempts. Try again in five minutes.')
            attempts[ip].append(time.monotonic())
        valid = password_matches(body.password, os.getenv('QUIZ_ADMIN_PASSWORD_HASH', ''))
        if body.username != os.getenv('QUIZ_ADMIN_USERNAME', 'admin') or not valid:
            raise HTTPException(401, 'Incorrect username or password.')
        data = f'{int(time.time()) + 28800}:{secrets.token_hex(16)}'
        token = data + '.' + sign(data)
        response = JSONResponse({'csrf': sign('csrf:' + token)})
        response.set_cookie(COOKIE, token, max_age=28800, httponly=True, secure=os.getenv('QUIZ_COOKIE_SECURE', '1') != '0', samesite='strict', path='/admin')
        return response

    @app.get('/admin/api/session')
    def session(request: Request):
        return {'csrf': require_admin(request)}

    @app.post('/admin/api/logout')
    def logout(request: Request):
        require_admin(request, True)
        response = JSONResponse({'ok': True})
        response.delete_cookie(COOKIE, path='/admin')
        return response

    @app.get('/admin/api/catalog')
    def catalog(request: Request):
        require_admin(request)
        try:
            config = generation_config()
            timeout_seconds = generation_timeout_seconds()
        except ValueError as exc:
            raise translate_error(exc)
        return {'rooms': [{'roomId': r['roomId'], 'name': r['name'], 'taskCount': len(r['steps']),
                           'curriculumVersion': r['curriculumVersion'],
                           'contentVersion': r.get('contentVersion', ''),
                           'compatibilityRevision': r.get('compatibilityRevision', 1),
                           'teachingTaskIds': r.get('teachingTaskIds', [task_id(step) for step in r['steps']])}
                          for r in store.rooms.values()],
                'model': config['model'], 'reasoningEffort': config.get('reasoning', {}).get('effort'),
                'generationTimeoutSeconds': timeout_seconds,
                'generationAvailable': bool(os.getenv('OPENAI_API_KEY'))}

    @app.get('/admin/api/packs')
    def packs(request: Request):
        require_admin(request)
        with store.lock:
            return [{'setId': p['setId'], 'roomId': p['roomId'], 'title': p['title'], 'status': p['status'], 'revision': p['revision'],
                     'publishSequence': p['publishSequence'], 'updatedAt': p['updatedAt']} for p in reversed(list(store.state['packs'].values()))]

    @app.post('/admin/api/packs')
    def create(body: NewSet, request: Request):
        require_admin(request, True)
        with store.lock:
            try:
                return pack_view(store.create(body.roomId, body.title))
            except ValueError as exc:
                raise translate_error(exc)

    @app.get('/admin/api/packs/{set_id}')
    def read_pack(set_id: str, request: Request):
        require_admin(request)
        with store.lock:
            try:
                return pack_view(store.get(set_id))
            except (ValueError, KeyError) as exc:
                raise translate_error(exc)

    @app.put('/admin/api/packs/{set_id}')
    def edit_pack(set_id: str, body: Edit, request: Request):
        require_admin(request, True)
        try:
            return pack_view(store.mutate(set_id, body.revision, 'save', body.title, body.steps))
        except (KeyError, ValueError, RuntimeError) as exc:
            raise translate_error(exc)

    @app.delete('/admin/api/packs/{set_id}')
    def delete_pack(set_id: str, body: Revision, request: Request):
        require_admin(request, True)
        try:
            store.delete(set_id, body.revision)
            return {'ok': True, 'setId': set_id}
        except (KeyError, ValueError, RuntimeError) as exc:
            raise translate_error(exc)

    @app.post('/admin/api/packs/{set_id}/clone')
    def clone_pack(set_id: str, request: Request):
        require_admin(request, True)
        with store.lock:
            try:
                pack = store.get(set_id)
                if pack['curriculumVersion'] != store.room(pack['roomId'])['curriculumVersion']:
                    raise ValueError('Cannot clone an obsolete curriculum. Create a current template instead.')
                return pack_view(store.create(pack['roomId'], (pack['title'] + ' (copy)')[:100], pack['steps'], 'clone'))
            except (KeyError, ValueError) as exc:
                raise translate_error(exc)

    @app.post('/admin/api/packs/{set_id}/{action}')
    def action_pack(set_id: str, action: str, body: Revision, request: Request):
        require_admin(request, True)
        if action not in {'publish', 'withdraw'}:
            raise HTTPException(404)
        if action == 'publish' and not body.reviewed:
            raise HTTPException(422, 'Review the entire set and confirm before publishing.')
        try:
            return pack_view(store.mutate(set_id, body.revision, action))
        except (KeyError, ValueError, RuntimeError) as exc:
            raise translate_error(exc)

    @app.get('/admin/api/packs/{set_id}/export')
    def export_pack(set_id: str, request: Request):
        require_admin(request)
        with store.lock:
            try:
                pack = copy.deepcopy(store.get(set_id))
            except KeyError as exc:
                raise translate_error(exc)
        return Response(json.dumps(pack, ensure_ascii=False, indent=2), media_type='application/json',
                        headers={'Content-Disposition': f'attachment; filename="quiz-{pack["setId"]}.json"'})

    def run_generation(job_id, body, config, timeout_seconds):
        started = time.monotonic()
        diagnostics = {'timeoutSeconds': timeout_seconds}
        try:
            room = store.room(body.roomId)
            if generator is generate_steps:
                steps = generator(room, body.guidance, model_config=config, timeout_seconds=timeout_seconds,
                                  diagnostics=diagnostics)
            else:
                steps = generator(room, body.guidance)
            with store.lock:
                # Validate even injected/test generators before persisting a successful AI job.
                from quiz_core import validate_steps
                errors = validate_steps(steps, room['steps'])
                if errors:
                    raise ValueError('Generated set failed validation: ' + '; '.join(errors[:5]))
                pack = store.create(body.roomId, body.title, steps, 'ai:' + config['model'])
                diagnostics['elapsedSeconds'] = time.monotonic() - started
                store.state['jobs'][job_id].update(status='completed', setId=pack['setId'], finishedAt=now(),
                                                  diagnostics=sanitize_diagnostics(diagnostics))
                store.save()
                result = copy.deepcopy(store.state['jobs'][job_id])
        except Exception as exc:
            # Do not persist upstream HTTP bodies, keys or prompts in error messages.
            diagnostics['elapsedSeconds'] = time.monotonic() - started
            message, safe_diagnostics = failure_details(exc, diagnostics)
            with store.lock:
                store.state['jobs'][job_id].update(status='failed', error=message, finishedAt=now(),
                                                  diagnostics=safe_diagnostics)
                store.save()
                result = copy.deepcopy(store.state['jobs'][job_id])
        log_generation_summary(result)

    @app.post('/admin/api/generate', status_code=202)
    def generate(body: Generate, request: Request):
        require_admin(request, True)
        with store.lock:
            if body.requestId in store.state['jobs']:
                return copy.deepcopy(store.state['jobs'][body.requestId])
            if any(j['status'] == 'running' for j in store.state['jobs'].values()):
                raise HTTPException(409, 'A set is already being generated. Wait for it to finish.')
            if not os.getenv('OPENAI_API_KEY'):
                raise HTTPException(503, 'AI service is not configured. Existing published sets remain available.')
            try:
                store.room(body.roomId)
                config = generation_config()
                timeout_seconds = generation_timeout_seconds()
            except ValueError as exc:
                raise translate_error(exc)
            job = {'jobId': body.requestId, 'roomId': body.roomId, 'title': body.title, 'status': 'running', 'createdAt': now(),
                   'model': config['model'], 'reasoningEffort': config.get('reasoning', {}).get('effort'),
                   'timeoutSeconds': timeout_seconds}
            store.state['jobs'][body.requestId] = job
            store.save()
            executor.submit(run_generation, body.requestId, body, config, timeout_seconds)
            return copy.deepcopy(job)

    @app.get('/admin/api/jobs')
    def jobs(request: Request):
        require_admin(request)
        with store.lock:
            return copy.deepcopy(list(store.state['jobs'].values())[-20:][::-1])

    @app.get('/quiz/v1/rooms/{room_id}/next')
    def next_pack(room_id: str, curriculumVersion: str = Query(max_length=64), after: int = Query(default=0, ge=0, le=2147483647),
                  schemaVersion: int = Query(default=3, ge=3, le=3)):
        try:
            result = store.next_pack(room_id, curriculumVersion, after, schemaVersion)
        except ValueError as exc:
            raise HTTPException(404, str(exc))
        return result if result else Response(status_code=204)

    @app.on_event('shutdown')
    def shutdown_quiz():
        executor.shutdown(wait=False, cancel_futures=True)

    return store
