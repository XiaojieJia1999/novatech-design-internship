import json
import os
import tempfile
import time
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from fastapi import FastAPI
from fastapi.testclient import TestClient

from quiz_api import install_quiz, password_hash
from quiz_contract import PAYLOADS, content
from quiz_core import QuizStore, task_id
from quiz_diagnostics import LOGGER, failure_details, safe_identifier, sanitize_diagnostics


PASSWORD_HASH = password_hash('diagnostics-test-password')
SECRET = 'sk-test-private-diagnostics-123456789'
RAW_MESSAGE = 'PRIVATE_RAW_RESPONSE_BODY_OR_PROMPT'


class APIConnectionError(Exception):
    """SDK-shaped fixtures keep diagnostic tests independent of HTTP transport packages."""
    def __init__(self, *, request=None, message=RAW_MESSAGE):
        super().__init__(message)
        self.request = request


class APITimeoutError(APIConnectionError):
    pass


class APIStatusError(Exception):
    def __init__(self, message, *, response, body):
        super().__init__(message)
        self.response = response
        self.status_code = response.status_code
        self.request_id = response.headers.get('x-request-id')
        self.code = body.get('code')
        self.body = body


class InternalServerError(APIStatusError):
    pass


def upstream_error(status, code, request_id='req_diagnostic123'):
    request = SimpleNamespace(headers={'authorization': 'Bearer ' + SECRET})
    response = SimpleNamespace(status_code=status, request=request, headers={'x-request-id': request_id})
    body = {'code': code, 'message': RAW_MESSAGE + SECRET}
    error_class = InternalServerError if status == 500 else APIStatusError
    return error_class(RAW_MESSAGE + SECRET, response=response, body=body)


class SafeDiagnosticTests(unittest.TestCase):
    def test_only_safe_tokens_and_known_fields_survive(self):
        with patch.dict(os.environ, {'OPENAI_API_KEY': SECRET, 'QUIZ_SESSION_SECRET': 'private-session-token-123'}):
            for value in (SECRET, 'private-session-token-123', 'req_' + SECRET, '<script>bad</script>',
                          'error\nmessage', 'a' * 257, {'message': RAW_MESSAGE}, True, ''):
                self.assertIsNone(safe_identifier(value, 'request_id'))
            self.assertEqual('req_trace-1234', safe_identifier('req_trace-1234', 'request_id'))
            self.assertEqual('123e4567-e89b-12d3-a456-426614174000',
                             safe_identifier('123e4567-e89b-12d3-a456-426614174000', 'request_id'))
            self.assertEqual({'httpStatus': 500, 'elapsedSeconds': 1.23}, sanitize_diagnostics({
                'httpStatus': 500, 'timeoutSeconds': True, 'elapsedSeconds': 1.2345,
                'errorCode': SECRET, 'requestId': RAW_MESSAGE + ' unsafe body', 'body': RAW_MESSAGE,
                'responseStatus': RAW_MESSAGE}))
            self.assertEqual({}, sanitize_diagnostics({'elapsedSeconds': float('nan'), 'httpStatus': True}))

    def test_sdk_error_categories_do_not_expose_messages(self):
        cases = [(401, 'invalid_api_key', 'authentication'), (403, 'permission_denied', 'access'),
                 (404, 'model_not_found', 'not found'), (400, 'invalid_request_error', 'rejected'),
                 (422, 'unprocessable_entity', 'rejected'), (429, 'insufficient_quota', 'quota'),
                 (408, 'request_timeout', 'reported a request timeout'),
                 (429, 'project_spend_limit_exceeded', 'quota'),
                 (429, 'rate_limit_exceeded', 'rate limit'), (500, 'server_error', 'server error'),
                 (503, None, 'server error')]
        for status, code, expected in cases:
            with self.subTest(status=status, code=code):
                message, details = failure_details(upstream_error(status, code), {'timeoutSeconds': 600})
                self.assertIn(expected, message)
                self.assertEqual(status, details['httpStatus'])
                self.assertEqual('req_diagnostic123', details['requestId'])
                if code:
                    self.assertEqual(code, details['errorCode'])
                self.assertNotIn(SECRET, json.dumps([message, details]))
                self.assertNotIn(RAW_MESSAGE, json.dumps([message, details]))

    def test_timeout_connection_validation_and_header_fallback(self):
        request = SimpleNamespace(url='https://api.openai.com/v1/responses')
        for exc, expected_code in ((APITimeoutError(request=request), 'request_timeout'),
                                   (APIConnectionError(request=request, message=RAW_MESSAGE), 'connection_error'),
                                   (ValueError(RAW_MESSAGE + SECRET), 'invalid_generated_content')):
            message, details = failure_details(exc, {'timeoutSeconds': 600, 'clientRequestId': 'quiz_1234'})
            self.assertEqual(expected_code, details['errorCode'])
            self.assertNotIn('httpStatus', details)
            self.assertNotIn('requestId', details)
            self.assertNotIn(RAW_MESSAGE, message)
        exc = upstream_error(500, SECRET, 'req_header123')
        exc.request_id = None
        message, details = failure_details(exc)
        self.assertEqual('req_header123', details['requestId'])
        self.assertNotIn('errorCode', details)


class GenerationJobDiagnosticTests(unittest.TestCase):
    def setUp(self):
        scratch = Path(__file__).with_name('quiz_data')
        scratch.mkdir(exist_ok=True)
        self.temp = tempfile.TemporaryDirectory(dir=scratch)
        self.environment = patch.dict(os.environ, {
            'QUIZ_ADMIN_PASSWORD_HASH': PASSWORD_HASH, 'QUIZ_SESSION_SECRET': 'x' * 48,
            'QUIZ_COOKIE_SECURE': '1', 'OPENAI_API_KEY': SECRET,
            'QUIZ_MODEL': 'gpt-6.1-sol', 'QUIZ_REASONING_EFFORT': 'low',
            'QUIZ_GENERATION_TIMEOUT_SECONDS': '600'})
        self.environment.start()
        app = FastAPI()
        self.store = install_quiz(app, self.temp.name)
        self.client = TestClient(app, base_url='https://testserver')
        self.client.__enter__()
        login = self.client.post('/admin/api/login', json={'username': 'admin', 'password': 'diagnostics-test-password'})
        self.assertEqual(200, login.status_code)
        self.csrf = {'x-csrf-token': login.json()['csrf']}

    def tearDown(self):
        self.client.__exit__(None, None, None)
        self.environment.stop()
        self.temp.cleanup()

    def generate(self, response=None, error=None, request_id='diagnostic-request-123456'):
        with self.assertLogs(LOGGER.name, level='INFO') as logs, patch('openai.OpenAI') as factory:
            upstream = factory.return_value.__enter__.return_value.responses.create
            upstream.return_value = response
            upstream.side_effect = error
            queued = self.client.post('/admin/api/generate', json={
                'roomId': 'iot', 'title': RAW_MESSAGE, 'guidance': RAW_MESSAGE,
                'requestId': request_id}, headers=self.csrf)
            self.assertEqual(202, queued.status_code, queued.text)
            self.assertEqual(600, queued.json()['timeoutSeconds'])
            for _ in range(200):
                job = next(job for job in self.client.get('/admin/api/jobs').json() if job['jobId'] == request_id)
                if job['status'] != 'running' and logs.records:
                    break
                time.sleep(.01)
            else:
                self.fail('Generation worker did not finish or emit a summary')
            factory.assert_called_once_with(timeout=600, max_retries=0)
            self.assertEqual(1, upstream.call_count)
            request_args = upstream.call_args.kwargs
        self.assertEqual(1, len(logs.records))
        summary = json.loads(logs.records[0].getMessage())
        self.assertEqual(job['diagnostics'], summary['diagnostics'])
        persisted = json.loads(self.store.path.read_text(encoding='utf-8'))['jobs'][request_id]
        self.assertEqual(job, persisted)
        self.assertNotIn(SECRET, json.dumps([job, summary]))
        self.assertNotIn(RAW_MESSAGE, json.dumps(summary))
        self.assertEqual(request_args['extra_headers']['X-Client-Request-Id'], job['diagnostics']['clientRequestId'])
        self.assertGreaterEqual(job['diagnostics']['elapsedSeconds'], 0)
        return job

    def test_failed_http_request_persists_code_request_id_and_safe_log(self):
        job = self.generate(error=upstream_error(500, 'server_error'))
        self.assertEqual('failed', job['status'])
        self.assertEqual(500, job['diagnostics']['httpStatus'])
        self.assertEqual('server_error', job['diagnostics']['errorCode'])
        self.assertEqual('req_diagnostic123', job['diagnostics']['requestId'])
        self.assertEqual('InternalServerError', job['diagnostics']['exceptionType'])
        self.assertNotIn(RAW_MESSAGE, job['error'])
        self.assertNotIn('setId', job)
        self.assertEqual({}, self.store.state['packs'])

    def test_timeout_keeps_client_id_without_inventing_upstream_id_or_status(self):
        job = self.generate(error=APITimeoutError(request=SimpleNamespace(url='https://api.openai.com/v1/responses')))
        self.assertEqual('failed', job['status'])
        self.assertIn('600 seconds', job['error'])
        self.assertEqual('request_timeout', job['diagnostics']['errorCode'])
        self.assertNotIn('httpStatus', job['diagnostics'])
        self.assertNotIn('requestId', job['diagnostics'])

    def test_success_and_invalid_content_keep_response_request_id(self):
        room = self.store.room('iot')
        payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)}
                   for step in room['steps']}
        for index, output in enumerate((json.dumps(payload), 'this is not JSON: ' + RAW_MESSAGE + SECRET)):
            with self.subTest(valid=index == 0):
                job = self.generate(response=SimpleNamespace(status='completed', output_text=output,
                                    _request_id='req_completed123'), request_id=f'diagnostic-response-12345{index}')
                self.assertEqual('req_completed123', job['diagnostics']['requestId'])
                self.assertEqual('completed', job['diagnostics']['responseStatus'])
                if index == 0:
                    self.assertEqual('completed', job['status'])
                    self.assertIn('setId', job)
                else:
                    self.assertEqual('failed', job['status'])
                    self.assertEqual('invalid_generated_content', job['diagnostics']['errorCode'])
                    self.assertNotIn(RAW_MESSAGE, job['error'])

    def test_old_jobs_without_diagnostics_remain_readable(self):
        old = {'jobId': 'old-generation-job', 'status': 'failed', 'error': 'Old safe summary'}
        with self.store.lock:
            self.store.state['jobs'][old['jobId']] = old
            self.store.save()
        self.assertEqual([old], self.client.get('/admin/api/jobs').json())
        restored = QuizStore(self.temp.name, Path(__file__).with_name('quiz_curriculum.json'))
        self.assertEqual(old, restored.state['jobs'][old['jobId']])
        self.client.cookies.clear()
        self.assertEqual(401, self.client.get('/admin/api/jobs').status_code)


if __name__ == '__main__':
    unittest.main()
