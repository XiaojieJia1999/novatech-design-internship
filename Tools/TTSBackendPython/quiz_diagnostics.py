"""Bounded, credential-free generation diagnostics for admin jobs and service logs."""
import logging
import math
import os
import re


LOGGER = logging.getLogger('uvicorn.error.quiz_generation')
_TOKEN = re.compile(r'^[A-Za-z0-9][A-Za-z0-9_.:-]*$', re.ASCII)
_STATUSES = {'completed', 'incomplete', 'failed', 'cancelled', 'queued', 'in_progress'}


def safe_identifier(value, kind='identifier'):
    """Accept only small opaque tokens, never HTTP bodies, messages or credentials."""
    if not isinstance(value, str):
        return None
    limit = 256 if kind == 'request_id' else 96
    if not 1 <= len(value) <= limit or not _TOKEN.fullmatch(value):
        return None
    if value.lower().startswith(('sk-', 'sk_')):
        return None
    for name, secret in os.environ.items():
        if len(secret) >= 8 and any(word in name.upper() for word in ('API_KEY', 'TOKEN', 'PASSWORD', 'SECRET')):
            if secret in value:
                return None
    return value


def sanitize_diagnostics(values):
    result = {}
    for key, kind in (('exceptionType', 'exception_type'), ('errorCode', 'error_code'),
                      ('requestId', 'request_id'), ('clientRequestId', 'request_id'),
                      ('incompleteReason', 'error_code')):
        token = safe_identifier(values.get(key), kind)
        if token:
            result[key] = token
    status = values.get('httpStatus')
    if type(status) is int and 100 <= status <= 599:
        result['httpStatus'] = status
    timeout = values.get('timeoutSeconds')
    if type(timeout) is int and 60 <= timeout <= 1800:
        result['timeoutSeconds'] = timeout
    elapsed = values.get('elapsedSeconds')
    if type(elapsed) in (int, float) and math.isfinite(elapsed) and elapsed >= 0:
        result['elapsedSeconds'] = round(elapsed, 2)
    status = values.get('responseStatus')
    if isinstance(status, str) and status in _STATUSES:
        result['responseStatus'] = status
    return result


def failure_details(exc, diagnostics=None):
    """Read only structured SDK metadata. Never stringify an upstream exception."""
    values = dict(diagnostics or {})
    values['exceptionType'] = type(exc).__name__
    status = getattr(exc, 'status_code', None)
    if type(status) is int:
        values['httpStatus'] = status
    code = safe_identifier(getattr(exc, 'code', None), 'error_code')
    if code:
        values['errorCode'] = code
    request_id = safe_identifier(getattr(exc, 'request_id', None), 'request_id')
    if not request_id:
        response = getattr(exc, 'response', None)
        headers = getattr(response, 'headers', None)
        if headers is not None:
            request_id = safe_identifier(headers.get('x-request-id'), 'request_id')
    if request_id:
        values['requestId'] = request_id
    details = sanitize_diagnostics(values)
    status = details.get('httpStatus')
    exception_types = {cls.__name__ for cls in type(exc).__mro__}
    if isinstance(exc, TimeoutError) or 'APITimeoutError' in exception_types:
        timeout = details.get('timeoutSeconds')
        duration = f' ({timeout} seconds)' if timeout else ''
        message = f'The AI request timed out{duration}. No set was created. Retry manually.'
        details.setdefault('errorCode', 'request_timeout')
    elif isinstance(exc, ConnectionError) or 'APIConnectionError' in exception_types:
        message = 'Could not connect to the AI service. Check the server connection and retry manually.'
        details.setdefault('errorCode', 'connection_error')
    elif status in (401, 403):
        message = 'The AI service rejected authentication or access. Check the API key and model permissions.'
    elif status == 404:
        message = 'The requested AI model or endpoint was not found. Check the AI configuration.'
    elif status in (400, 422):
        message = 'The AI service rejected the generation request. Check the model settings and request diagnostics.'
    elif status == 408:
        message = 'The AI service reported a request timeout. No set was created. Retry manually.'
    elif status == 429:
        if details.get('errorCode') in {'insufficient_quota', 'billing_hard_limit_reached', 'billing_not_active',
                                       'organization_spend_limit_exceeded', 'project_spend_limit_exceeded',
                                       'organization_usage_limit_exceeded'}:
            message = 'The AI account has insufficient quota. Check account billing and usage limits before retrying.'
        else:
            message = 'The AI service rate limit was reached. Wait before retrying manually.'
    elif status is not None and status >= 500:
        message = 'The AI service returned a server error. Retry manually; use the request ID if the problem continues.'
    elif details.get('responseStatus') in {'incomplete', 'failed', 'cancelled'}:
        message = 'The AI response did not complete. No set was created. Check the response diagnostics before retrying.'
        details.setdefault('errorCode', 'incomplete_response')
    elif isinstance(exc, ValueError):
        message = 'The generated question set failed validation. No set was created. Retry manually.'
        details.setdefault('errorCode', 'invalid_generated_content')
    else:
        message = 'Generation failed. No set was created. Check the service logs using the job ID before retrying.'
        details.setdefault('errorCode', 'generation_failed')
    return message, details


def log_generation_summary(job):
    """Emit one machine-readable summary without content, titles, keys or exceptions."""
    import json
    record = {'event': 'quiz_generation_finished'}
    for key in ('jobId', 'roomId', 'model', 'reasoningEffort', 'status'):
        value = safe_identifier(job.get(key))
        if value:
            record[key] = value
    record['diagnostics'] = sanitize_diagnostics(job.get('diagnostics', {}))
    level = logging.INFO if job.get('status') == 'completed' else logging.WARNING
    LOGGER.log(level, '%s', json.dumps(record, ensure_ascii=True, separators=(',', ':')))
