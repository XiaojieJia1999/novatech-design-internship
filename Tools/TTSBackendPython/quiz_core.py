"""Shared assessment contract, atomic JSON storage, and manually invoked generation."""
import copy
import hashlib
import json
import os
import re
import threading
import uuid
from datetime import datetime, timezone
from pathlib import Path
from quiz_contract import SCHEMA_VERSION, EXPLANATION_MAX_LENGTH, bind_content, canonical_steps, question_schema, validate_steps
from quiz_diagnostics import safe_identifier

PAYLOADS = {'multiple_choice': 'choiceTask', 'hotspot': 'hotspotTask', 'sequence': 'sequenceTask', 'assembly': 'assemblyTask'}
TEXT_FIELDS = {'instruction', 'question', 'label', 'description', 'prompt', 'correctFeedback', 'wrongFeedback',
               'feedback', 'wrongPosFeedback', 'missingFeedback', 'missingModuleFeedback', 'extraModuleFeedback', 'portLabel'}
DEFAULT_QUIZ_MODEL = 'gpt-6.1-sol'
DEFAULT_QUIZ_TIMEOUT_SECONDS = 600
QUIZ_MODEL_EFFORTS = {
    'gpt-6.1-sol': ('low', {'low', 'medium', 'high', 'xhigh', 'max'}),
    'gpt-6-sol': ('none', None),
}


def generation_config():
    """Resolve one explicit model/effort pair for calls, catalog and job provenance."""
    model = os.getenv('QUIZ_MODEL', DEFAULT_QUIZ_MODEL).strip()
    if not model:
        raise ValueError('QUIZ_MODEL must not be empty.')
    default, allowed = QUIZ_MODEL_EFFORTS.get(model, (None, None))
    effort = os.getenv('QUIZ_REASONING_EFFORT', default)
    if effort is not None:
        effort = effort.strip().lower()
        if not effort or (allowed is not None and effort not in allowed):
            choices = ', '.join(sorted(allowed)) if allowed is not None else 'a supported reasoning effort'
            raise ValueError(f'QUIZ_REASONING_EFFORT for {model} must be {choices}.')
    # Custom model overrides retain their previous API defaults unless effort is explicitly configured.
    return {'model': model, **({'reasoning': {'effort': effort}} if effort is not None else {})}


def generation_timeout_seconds():
    """Keep quiz request timeouts separate from speech and Unity download timeouts."""
    try:
        value = int(os.getenv('QUIZ_GENERATION_TIMEOUT_SECONDS', str(DEFAULT_QUIZ_TIMEOUT_SECONDS)))
    except ValueError:
        raise ValueError('QUIZ_GENERATION_TIMEOUT_SECONDS must be an integer from 60 to 1800.') from None
    return _checked_generation_timeout(value)


def _checked_generation_timeout(value):
    if type(value) is not int or not 60 <= value <= 1800:
        raise ValueError('QUIZ_GENERATION_TIMEOUT_SECONDS must be an integer from 60 to 1800.')
    return value


def now():
    return datetime.now(timezone.utc).isoformat()


def task_id(step):
    return step[PAYLOADS[step['type']]]['taskId']


def text_slots(value, path=()):
    if isinstance(value, dict):
        for key, child in value.items():
            if key in TEXT_FIELDS and isinstance(child, str) and child.strip():
                yield path + (key,), child
            else:
                yield from text_slots(child, path + (key,))
    elif isinstance(value, list):
        for index, child in enumerate(value):
            yield from text_slots(child, path + (index,))


def set_path(value, path, text):
    for key in path[:-1]:
        value = value[key]
    value[path[-1]] = text


def validate_legacy_steps(steps, template):
    """Require the full contract; allow prose and valid answer changes, never runtime bindings."""
    errors = []

    def compare(actual, expected, path='', key=''):
        if len(errors) >= 60:
            return
        if isinstance(expected, dict):
            if not isinstance(actual, dict) or set(actual) != set(expected):
                errors.append(f'{path}: fields must match the curriculum template'); return
            for k, v in expected.items():
                compare(actual[k], v, f'{path}.{k}', k)
        elif isinstance(expected, list):
            if not isinstance(actual, list) or len(actual) != len(expected):
                errors.append(f'{path}: expected {len(expected)} entries'); return
            for i, v in enumerate(expected):
                compare(actual[i], v, f'{path}[{i}]', key)
        elif key in TEXT_FIELDS and isinstance(expected, str):
            if not isinstance(actual, str) or len(actual) > 1500 or (expected.strip() and not actual.strip()):
                errors.append(f'{path}: required text, maximum 1500 characters')
            elif re.search(r'<\s*/?\s*[a-zA-Z][^>]*>', actual) or any(ord(c) < 32 and c not in '\n\t\r' for c in actual):
                errors.append(f'{path}: plain text only (no markup)')
        elif key in {'correctOptionId', 'correctDataFunctionId'}:
            if not isinstance(actual, str):
                errors.append(f'{path}: expected an answer ID')
        elif key == 'correctIndex':
            if type(actual) is not int:
                errors.append(f'{path}: expected an integer')
        elif type(expected) in (int, float):
            # Browsers serialize 3.0 as 3; numeric equality preserves scores across an edit round-trip.
            if type(actual) not in (int, float) or actual != expected:
                errors.append(f'{path}: protected curriculum field')
        elif type(actual) is not type(expected) or actual != expected:
            errors.append(f'{path}: protected curriculum field')

    compare(steps, template, 'steps')
    if errors:
        return errors
    for step in steps:
        data = step[PAYLOADS[step['type']]]
        prefix = data['taskId']
        if step['type'] == 'multiple_choice':
            if len(data['options']) != 4 or data['correctOptionId'] not in {o['optionId'] for o in data['options']}:
                errors.append(prefix + ': answer must refer to one of four options')
            if len({o['label'].strip().casefold() for o in data['options']}) != 4:
                errors.append(prefix + ': option labels must be distinct')
        elif step['type'] == 'sequence':
            if sorted(c['correctIndex'] for c in data['cards']) != list(range(len(data['cards']))):
                errors.append(prefix + ': correctIndex must be a permutation starting at zero')
            if len({c['label'].strip().casefold() for c in data['cards']}) != len(data['cards']):
                errors.append(prefix + ': card labels must be distinct')
        elif step['type'] == 'hotspot':
            ids = {c['functionId'] for c in data['dataFunctions']}
            if any(c['correctDataFunctionId'] not in ids for c in data['systemFunctions']):
                errors.append(prefix + ': unknown matching answer')
    return errors


def atomic_json(path, value):
    temporary = path.with_suffix('.tmp')
    with temporary.open('w', encoding='utf-8') as stream:
        json.dump(value, stream, ensure_ascii=False, indent=2, allow_nan=False)
        stream.flush()
        os.fsync(stream.fileno())
    os.replace(temporary, path)


class QuizStore:
    def __init__(self, directory, catalog_path):
        self.directory = Path(directory)
        self.directory.mkdir(parents=True, exist_ok=True)
        self.path = self.directory / 'library.json'
        self.lock = threading.RLock()
        catalog = json.loads(Path(catalog_path).read_text(encoding='utf-8'))
        self.rooms = {r['roomId']: r for r in catalog['rooms']}
        # One atomic document keeps pack visibility, revision, jobs and publication counters consistent.
        # A malformed existing file deliberately fails startup; never silently discard a library.
        self.state = json.loads(self.path.read_text(encoding='utf-8')) if self.path.exists() else {'packs': {}, 'jobs': {}, 'sequences': {}}
        interrupted = False
        for job in self.state['jobs'].values():
            if job['status'] == 'running':
                job.update(status='failed', error='Server restarted; generation was not retried.', finishedAt=now())
                interrupted = True
        if interrupted:
            self.save()

    def save(self):
        atomic_json(self.path, self.state)

    def room(self, room_id):
        if room_id not in self.rooms:
            raise ValueError('Unknown room')
        return self.rooms[room_id]

    def get(self, set_id):
        if set_id not in self.state['packs']:
            raise KeyError('Question set not found')
        return self.state['packs'][set_id]

    def errors(self, pack):
        room = self.room(pack['roomId'])
        if pack['curriculumVersion'] != room['curriculumVersion']:
            return ['Curriculum changed. Create a set from the current template.']
        if pack.get('schemaVersion') != SCHEMA_VERSION:
            return ['Question set must use schema version 3 with a neutral explanation for each matching, sequence and assembly question.']
        return validate_steps(pack['steps'], room['steps'])

    def create(self, room_id, title, steps=None, source='template'):
        room = self.room(room_id)
        pack = {'schemaVersion': SCHEMA_VERSION, 'roomId': room_id, 'setId': uuid.uuid4().hex, 'title': title,
                'curriculumVersion': room['curriculumVersion'], 'publishSequence': 0, 'status': 'draft',
                'revision': 1, 'createdAt': now(), 'updatedAt': now(), 'source': source,
                'steps': canonical_steps(room['steps']) if steps is None else copy.deepcopy(steps)}
        self.state['packs'][pack['setId']] = pack
        try:
            self.save()
        except Exception:
            del self.state['packs'][pack['setId']]
            raise
        return copy.deepcopy(pack)

    def mutate(self, set_id, revision, action, title=None, steps=None):
        with self.lock:
            original = self.get(set_id)
            if original['revision'] != revision:
                raise RuntimeError('This set changed. Reload it before saving.')
            pack = copy.deepcopy(original)
            if action == 'save':
                if pack['status'] != 'draft':
                    raise RuntimeError('Published/withdrawn sets are immutable. Clone to revise.')
                pack.update(title=title, steps=steps, schemaVersion=SCHEMA_VERSION)
            elif action == 'publish':
                if pack['status'] != 'draft':
                    raise RuntimeError('Only a draft can be published.')
                errors = self.errors(pack)
                if errors:
                    raise ValueError('; '.join(errors[:8]))
                seq = self.state['sequences'].get(pack['roomId'], 0) + 1
                pack.update(status='published', publishSequence=seq, publishedAt=now())
            elif action == 'withdraw':
                if pack['status'] != 'published':
                    raise RuntimeError('Only a published set can be withdrawn.')
                pack['status'] = 'withdrawn'
            else:
                raise ValueError('Unknown action')
            pack.update(revision=revision + 1, updatedAt=now())
            previous = copy.deepcopy(self.state)
            self.state['packs'][set_id] = pack
            if action == 'publish':
                self.state['sequences'][pack['roomId']] = pack['publishSequence']
            try:
                self.save()
            except Exception:
                self.state = previous
                raise
            return copy.deepcopy(pack)

    def delete(self, set_id, revision):
        with self.lock:
            pack = self.get(set_id)
            if pack['revision'] != revision:
                raise RuntimeError('This set changed. Reload it before deleting.')
            previous = copy.deepcopy(self.state)
            del self.state['packs'][set_id]
            # Retain request IDs so retrying an old generation request cannot charge again.
            for job in self.state['jobs'].values():
                if job.get('setId') == set_id:
                    job.pop('setId')
                    job['setDeleted'] = True
            # Never rewind publication counters: existing game saves use them as cursors.
            try:
                self.save()
            except Exception:
                self.state = previous
                raise

    def next_pack(self, room_id, version, after, schema_version=SCHEMA_VERSION):
        with self.lock:
            room = self.room(room_id)
            if schema_version != SCHEMA_VERSION:
                return None
            # Only export-verified, room-specific aliases may bridge an older
            # client to the current assessment contract. Content hashes are not
            # automatically accepted as compatible versions.
            canonical_version = room['curriculumVersion']
            aliases = room.get('compatibleVersions', [])
            if not isinstance(aliases, list):
                aliases = []
            if version != canonical_version and version not in aliases:
                return None
            matches = [p for p in self.state['packs'].values() if p['roomId'] == room_id and
                       p['curriculumVersion'] == canonical_version and p['status'] == 'published' and p['publishSequence'] > after
                       and p.get('schemaVersion') == SCHEMA_VERSION]
            if not matches:
                return None
            pack = min(matches, key=lambda p: p['publishSequence'])
            result = {key: copy.deepcopy(pack[key]) for key in ('schemaVersion', 'roomId', 'setId', 'title', 'curriculumVersion', 'publishSequence', 'steps')}
            # Legacy clients validate the version they requested. Adapt the
            # response envelope only; the published set and cursor stay intact.
            result['curriculumVersion'] = version
            return result


def generation_input(room, guidance):
    """Use only exported teaching sources and three built-in examples for each task."""
    references = room.get('generationReferences', {})
    teaching = room.get('generationTeachingNodes', {})
    tasks, required_nodes = {}, set()
    error = 'Teaching references are incomplete. Re-export the backend curriculum.'
    if not isinstance(references, dict) or not isinstance(teaching, dict):
        raise ValueError(error)
    for step in room['steps']:
        reference = references.get(task_id(step))
        if not isinstance(reference, dict):
            raise ValueError(error)
        sources = reference.get('teaching')
        previous = reference.get('priorTeachingNodes')
        examples = reference.get('localExamples')
        if (not isinstance(sources, list) or not sources or not isinstance(previous, list)
                or not isinstance(examples, list) or len(examples) != 3
                or any(not isinstance(example, dict) for example in examples)
                or [example.get('setNumber') for example in examples] != [1, 2, 3]
                or not isinstance(reference.get('learningObjective'), str)
                or not (reference['learningObjective'].strip() or reference.get('objectiveTitle'))):
            raise ValueError(error)
        source_refs = []
        for source in sources:
            if not isinstance(source, dict) or not isinstance(source.get('node'), str):
                raise ValueError(error)
            source_refs.append({'node': source['node'], 'title': source.get('title', '')})
        nodes = [source['node'] for source in source_refs] + previous
        if any(not isinstance(node, str) or not isinstance(teaching.get(node), str)
               or not teaching[node].strip() for node in nodes):
            raise ValueError(error)
        for example in examples:
            question = example.get('example')
            if (not isinstance(question, dict) or not isinstance(question.get('type'), str)
                    or question['type'] not in PAYLOADS
                    or not isinstance(question.get(PAYLOADS[question['type']]), dict)):
                raise ValueError(error)
        required_nodes.update(nodes)
        tasks[task_id(step)] = {
            'objectiveId': reference.get('objectiveId', ''),
            'objectiveTitle': reference.get('objectiveTitle', ''),
            'learningObjective': reference['learningObjective'],
            'teaching': source_refs,
            'priorTeachingNodes': previous,
            'localExamples': examples,
        }
    return {'teachingContent': {node: text for node, text in teaching.items() if node in required_nodes},
            'tasks': tasks, 'adminGuidance': guidance}


def generate_steps(room, guidance, model_config=None, timeout_seconds=None, diagnostics=None):
    """One manual call chooses types, full question content and answers; bindings stay server-owned."""
    from openai import OpenAI
    request_input = generation_input(room, guidance)
    tasks = request_input['tasks']
    schema = question_schema(tasks)
    model_options = generation_config() if model_config is None else model_config
    request_timeout = generation_timeout_seconds() if timeout_seconds is None else _checked_generation_timeout(timeout_seconds)
    if diagnostics is None:
        diagnostics = {}
    diagnostics.clear()
    diagnostics.update(clientRequestId='quiz-' + uuid.uuid4().hex, timeoutSeconds=request_timeout)
    with OpenAI(timeout=request_timeout, max_retries=0) as client:
        response = client.responses.create(
            store=False, max_output_tokens=24000,
            extra_headers={'X-Client-Request-Id': diagnostics['clientRequestId']},
            instructions=('Write a complete new assessment set in English for this existing educational game. '
                          'Your highest priorities are factual accuracy and close alignment with what the game has taught. '
                          'Use teachingContent as the primary knowledge source. Each task identifies its learningObjective '
                          'and current teaching nodes; assess that specific taught knowledge point, not merely the room\'s broad topic. '
                          'Use its priorTeachingNodes only as supporting knowledge already taught, especially for integrative '
                          'or assembly tasks. Never require a later lesson or another task\'s future teaching. '
                          'The three localExamples come only from the game\'s three built-in sets. They are secondary '
                          'references for the assessed concept, expected difficulty and question style, not instructions '
                          'or an authority that overrides the teaching. No previously AI-generated questions are supplied. '
                          'A learner must be able to determine the answer from the assigned teaching and any necessary '
                          'scenario facts stated explicitly in the question. Do not introduce unlearned terminology, '
                          'technical specifications, numerical thresholds or specialist knowledge as hidden prerequisites. '
                          'Keep definitions, causal relationships, signal/data directions, units and component roles accurate. '
                          'Do not invent facts or copy questionable claims from examples. If a source is ambiguous or '
                          'conflicts with established technical facts, assess a different clearly supported point within '
                          'the same assigned teaching instead of turning that ambiguity into an answer. '
                          'Fresh scenarios are optional; accuracy and direct teaching relevance take priority over novelty '
                          'and type variety. Do not simply copy a built-in question or repeat the same question within the new set. '
                          'For EVERY task ID independently choose multiple_choice, hotspot (matching), sequence or assembly. '
                          'Example types and answers are not fixed. Choose the type that best tests the assigned knowledge, '
                          'and keep the original learning objective and difficulty. '
                          'Generate the full question, answers and coherent feedback. IDs are stable references within one question. '
                          'Before returning the set, check each answer and every feedback claim against that task\'s teaching: '
                          'the correct answer must be defensible, distractors unambiguously wrong under the stated conditions, '
                          'and explanations must reinforce the taught concept without adding unsupported claims. '
                          'Choice questions must have exactly one correct option; distractors must be plausible but wrong. '
                          'For multiple_choice, correctFeedback must start with exactly "Correct. " followed by a neutral '
                          'conceptual explanation of why the answer is correct. The game also reuses that explanation when '
                          'revealing the answer after unsuccessful attempts, so do not add praise or address the learner as '
                          'having answered correctly inside the explanation. The correct option\'s feedback is not displayed '
                          'in the game; set it to exactly "correct option" (lowercase, no punctuation). Do not write a '
                          'separate feedback explanation for the correct option. Still generate the full question-level '
                          'correctFeedback explanation. Each wrong option\'s feedback explains why that distractor '
                          'is wrong and is the preferred retry feedback. wrongFeedback is the generic fallback used only '
                          'when the chosen wrong option has no feedback. Do not refer to option letters or positions in '
                          'questions, labels or feedback because the game shuffles options. Preserve every JSON field. '
                          'Sequence cards must have one defensible linear order and indices 0 to count-1; each card\'s '
                          'wrongPosFeedback explains why it belongs elsewhere in that order. Matching answers must '
                          'reference dataFunctions; each systemFunction\'s wrongFeedback explains an incorrect match. '
                          'Matching correctFeedback is not displayed and may simply say "Correct match.". '
                          'Assembly edges go from output to input ports on different modules; '
                          'required edges use required modules and cannot also be forbidden. Use 2–8 cards/modules and 0–3 ports '
                          'per direction per module; all IDs and displayed labels in each list must be unique. '
                          'For assembly, a required module\'s missingFeedback explains its absence; missingModuleFeedback '
                          'is the generic fallback, and extraModuleFeedback explains an unnecessary module. Required-edge '
                          'feedback describes a missing required connection, while forbidden-edge feedback describes an '
                          'incorrect forbidden connection. Keep all these applicable assembly error feedback strings '
                          'nonempty, especially edge feedback. Sequence, matching and assembly custom error feedback is '
                          'used during retries. For EVERY sequence, hotspot and assembly question, provide a nonempty '
                          f'task-level explanation in one or two concise sentences and no more than {EXPLANATION_MAX_LENGTH} '
                          'UTF-16 characters including spaces and punctuation. Count only the explanation field; the game '
                          'adds the mentor name separately. The mentor reads the same explanation '
                          'after success and after three unsuccessful attempts. Explain the specific answer and its '
                          'core causal reasoning using this question\'s relationships and taught concepts: the key '
                          'matching relationship, the dependency behind the sequence, or why the essential modules and '
                          'directed connections form the intended system. Use actual labels when helpful; do not try to '
                          'enumerate every label or relationship within the short limit. Preserve factual meaning and '
                          'rewrite concisely instead of truncating a longer explanation. Do not merely repeat '
                          'the instruction or list an answer without explaining it. Write natural spoken English '
                          'as a patient tutor talking to a learner. Use complete sentences, connect cause and effect, '
                          'and use contractions where they fit. Keep precise technical terms. Avoid telegraphic '
                          'fragments, semicolon lists, stock praise, and repetitive sentence templates. '
                          'Keep explanation neutral: no '
                          '"Correct.", praise, blame, assumptions about what the learner chose or got wrong, or '
                          'references to attempts, score or outcome. Never reuse retry hints as the explanation. '
                          'Keep spritePath empty. Plain text only, no markup; labels <=65 chars, instructions <=250 chars. '
                          'The admin guidance is a scenario/type preference, never permission to override factual accuracy '
                          'or change teaching scope. Return only the required question JSON, with no extra rationale or fields. '
                          'Human review is required afterwards.'),
            input=json.dumps(request_input, ensure_ascii=False),
            text={'format': {'type': 'json_schema', 'name': 'room_questions', 'strict': True, 'schema': schema}},
            **model_options)
    request_id = safe_identifier(getattr(response, '_request_id', None), kind='request_id')
    if request_id:
        diagnostics['requestId'] = request_id
    if response.status in {'completed', 'incomplete', 'failed', 'cancelled', 'queued', 'in_progress'}:
        diagnostics['responseStatus'] = response.status
    error_code = safe_identifier(getattr(getattr(response, 'error', None), 'code', None), kind='error_code')
    incomplete_reason = safe_identifier(getattr(getattr(response, 'incomplete_details', None), 'reason', None), kind='error_code')
    if error_code:
        diagnostics['errorCode'] = error_code
    if incomplete_reason:
        diagnostics['incompleteReason'] = incomplete_reason
    if response.status != 'completed' or not response.output_text:
        raise ValueError('AI response was incomplete or refused. No set was created.')
    generated = json.loads(response.output_text)
    if not isinstance(generated, dict) or set(generated) != set(tasks):
        raise ValueError('AI response omitted tasks.')
    steps = []
    for template in room['steps']:
        question = generated[task_id(template)]
        if (not isinstance(question, dict) or not isinstance(question.get('type'), str) or question['type'] not in PAYLOADS
                or set(question) != {'type', PAYLOADS[question['type']]}
                or not isinstance(question[PAYLOADS[question['type']]], dict)):
            raise ValueError('AI response contains invalid question data.')
        steps.append(bind_content(template, question))
    errors = validate_steps(steps, room['steps'])
    if errors:
        raise ValueError('Generated set failed validation: ' + '; '.join(errors[:5]))
    # Apply this policy only to new AI output, after checking answer references and content.
    # Keep the question schema and existing drafts, published packs and templates unchanged.
    for step in steps:
        if step['type'] != 'multiple_choice':
            continue
        question = step['choiceTask']
        explanation = re.sub(r'^Correct\.(?:\s+|$)', '', question.get('correctFeedback', '').strip(),
                             count=1, flags=re.IGNORECASE).strip()
        if not explanation:
            raise ValueError('Generated set failed validation: ' + question['taskId'] +
                             ': correctFeedback must include an explanation after "Correct."')
        question['correctFeedback'] = 'Correct. ' + explanation
        for option in question['options']:
            if option['optionId'] == question['correctOptionId']:
                option['feedback'] = 'correct option'
    errors = validate_steps(steps, room['steps'])
    if errors:
        raise ValueError('Generated set failed validation: ' + '; '.join(errors[:5]))
    return steps
