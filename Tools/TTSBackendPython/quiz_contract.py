"""Version 3: fixed curriculum slots and neutral, question-specific explanations."""
import copy
import math
import re

PAYLOADS = {'multiple_choice': 'choiceTask', 'hotspot': 'hotspotTask', 'sequence': 'sequenceTask', 'assembly': 'assemblyTask'}
BINDINGS = ('taskId', 'pointValue', 'coachYarnNode')
SCHEMA_VERSION = 3
EXPLANATION_MAX_LENGTH = 150


def obj(**properties):
    return {'type': 'object', 'properties': properties, 'required': list(properties), 'additionalProperties': False}


def array(items, minimum=2, maximum=8):
    return {'type': 'array', 'items': items, 'minItems': minimum, 'maxItems': maximum}


TEXT = {'type': 'string', 'maxLength': 1500}
EXPLANATION = {'type': 'string', 'minLength': 1, 'maxLength': EXPLANATION_MAX_LENGTH,
               'description': f'Required neutral explanation in one or two concise sentences; '
                              f'hard maximum {EXPLANATION_MAX_LENGTH} UTF-16 code units including spaces and punctuation. '
                              'Count only this field; the game adds the mentor name separately. '
                              'Use natural spoken English with complete sentences and contractions where they fit. '
                              'Keep the wording conversational while retaining precise technical terms. '
                              'State this question\'s core correct relationship and why it works; do not enumerate every label. '
                              'Spoken after success or three unsuccessful attempts. No correctness marker, '
                              'praise, blame or assumptions about the learner\'s response.'}
ID = {'type': 'string', 'pattern': r'^[A-Za-z0-9_-]{1,80}$'}
PORT = obj(portId=ID, portLabel=TEXT)
EDGE = obj(fromModuleId=ID, fromPortId=ID, toModuleId=ID, toPortId=ID, feedback=TEXT)
FORBIDDEN_EDGE = obj(fromModuleId=ID, fromPortId={'type': 'string', 'pattern': r'^[A-Za-z0-9_-]{0,80}$'},
                     toModuleId=ID, toPortId={'type': 'string', 'pattern': r'^[A-Za-z0-9_-]{0,80}$'}, feedback=TEXT)
CONTENT_SCHEMAS = {
    'multiple_choice': obj(instruction=TEXT, question=TEXT, correctOptionId=ID, correctFeedback=TEXT, wrongFeedback=TEXT,
                           options=array(obj(optionId=ID, label=TEXT, feedback=TEXT), 4, 4)),
    'sequence': obj(instruction=TEXT, explanation=EXPLANATION, cards=array(obj(cardId=ID, label=TEXT,
                    correctIndex={'type': 'integer', 'minimum': 0, 'maximum': 7}, wrongPosFeedback=TEXT))),
    'hotspot': obj(instruction=TEXT, explanation=EXPLANATION, dataFunctions=array(obj(functionId=ID, label=TEXT, description=TEXT,
                    spritePath={'type': 'string', 'enum': ['']})),
                    systemFunctions=array(obj(functionId=ID, prompt=TEXT, correctDataFunctionId=ID,
                    correctFeedback=TEXT, wrongFeedback=TEXT))),
    'assembly': obj(instruction=TEXT, explanation=EXPLANATION, missingModuleFeedback=TEXT, extraModuleFeedback=TEXT,
                    modules=array(obj(moduleId=ID, label=TEXT, description=TEXT, isRequired={'type': 'boolean'},
                        missingFeedback=TEXT, outputPorts=array(PORT, 0, 3), inputPorts=array(PORT, 0, 3))),
                    requiredEdges=array(EDGE, 1, 18), forbiddenEdges=array(FORBIDDEN_EDGE, 0, 18)),
}

# Catch explicit outcome judgments. Factual relevance and subtler tone still require human review.
NON_NEUTRAL_EXPLANATION = re.compile(
    r'(^|[.!?]\s+)(?:(?:correct|incorrect|wrong)(?:[.!:]|$)|'
    r'(?:well done|good job|great job|excellent work|nice work|congratulations)\b)'
    r'|\b(?:you(?:\s+have|[\u2019\']ve)?\s+(?:passed|failed|succeeded|answered|selected|chose|'
    r'matched|connected|ordered|forgot|missed|confused|misunderstood|got it)|'
    r'your\s+(?:answer|response|attempt|solution|match|order|connection)\s+'
    r'(?:is|was|shows|suggests)|after\s+(?:three|3)\s+(?:wrong|failed|unsuccessful)\s+attempts)\b',
    re.IGNORECASE)


def question_schema(task_ids):
    alternatives = [obj(type={'type': 'string', 'enum': [kind]}, **{PAYLOADS[kind]: schema})
                    for kind, schema in CONTENT_SCHEMAS.items()]
    schema = obj(**{tid: {'$ref': '#/$defs/question'} for tid in task_ids})
    schema['$defs'] = {'question': {'anyOf': alternatives}}
    return schema


def content(step):
    """Canonicalize optional legacy prose, dropping engine-only metadata from AI input."""
    kind = step['type']
    data = step[PAYLOADS[kind]]
    return {k: copy.deepcopy(data.get(k, '')) for k in CONTENT_SCHEMAS[kind]['properties']}


def bind_content(template, question):
    kind = question['type']
    data = copy.deepcopy(question[PAYLOADS[kind]])
    original = template[PAYLOADS[template['type']]]
    data.update({key: original.get(key, '') for key in BINDINGS})
    return {'type': kind, PAYLOADS[kind]: data}


def canonical_steps(steps):
    return [bind_content(s, {'type': s['type'], PAYLOADS[s['type']]: content(s)}) for s in steps]


def utf16_length(value):
    """Match Unity string.Length and HTML maxlength; spaces/punctuation are counted."""
    return len(value.encode('utf-16-le', errors='surrogatepass')) // 2


def check_shape(value, schema, path, errors):
    if len(errors) >= 60:
        return
    kind = schema['type']
    if kind == 'object':
        if not isinstance(value, dict) or set(value) != set(schema['properties']):
            errors.append(path + ': missing or unexpected fields'); return
        for key, child in schema['properties'].items():
            check_shape(value[key], child, path + '.' + key, errors)
    elif kind == 'array':
        if not isinstance(value, list) or not schema['minItems'] <= len(value) <= schema['maxItems']:
            errors.append(f"{path}: expected {schema['minItems']}–{schema['maxItems']} entries"); return
        for index, item in enumerate(value):
            check_shape(item, schema['items'], f'{path}[{index + 1}]', errors)
    elif kind == 'string':
        field = path.rsplit('.', 1)[-1]
        if not isinstance(value, str):
            errors.append(path + ': invalid text'); return
        length = utf16_length(value) if field == 'explanation' else len(value)
        if length > schema.get('maxLength', 1500):
            if field == 'explanation':
                errors.append(f'{path}: maximum {EXPLANATION_MAX_LENGTH} characters including spaces and punctuation '
                              '(UTF-16 units; the mentor name is added separately)')
            else:
                errors.append(path + ': invalid text')
            return
        if ('pattern' in schema and not re.fullmatch(schema['pattern'], value)
                or 'enum' in schema and value not in schema['enum']):
            errors.append(path + ': invalid identifier or unsupported value')
        if re.search(r'<\s*/?\s*[a-zA-Z][^>]*>', value) or any(ord(c) < 32 and c not in '\n\t\r' for c in value):
            errors.append(path + ': plain text only')
        if field in {'instruction', 'question', 'label', 'prompt', 'portLabel', 'explanation'} and not value.strip():
            errors.append(path + ': text is required')
        if field == 'explanation' and NON_NEUTRAL_EXPLANATION.search(value.strip()):
            errors.append(path + ': explain the answer neutrally without correctness markers, praise, blame or learner-outcome assumptions')
    elif kind == 'integer':
        if type(value) is not int or not schema['minimum'] <= value <= schema['maximum']:
            errors.append(path + ': invalid position')
    elif kind == 'boolean' and type(value) is not bool:
        errors.append(path + ': expected true or false')


def validate_steps(steps, template):
    errors = []
    if not isinstance(steps, list) or len(steps) != len(template):
        return ['Question count must match the curriculum.']
    for index, (step, original) in enumerate(zip(steps, template), 1):
        prefix = f'Question {index}'
        if not isinstance(step, dict) or not isinstance(step.get('type'), str) or step['type'] not in PAYLOADS:
            errors.append(prefix + ': unsupported question type'); continue
        key = PAYLOADS[step['type']]
        required = {'type', key}
        if set(step) != required:
            errors.append(prefix + ': use exactly one matching question payload'); continue
        data, base = step[key], original[PAYLOADS[original['type']]]
        if not isinstance(data, dict):
            errors.append(prefix + ': missing question data'); continue
        # JsonUtility treats omitted/null optional text as empty. Match the same
        # normalization used by the structural compatibility contract and client.
        def binding_text(value):
            return '' if value is None else value
        if (any(data.get(k, '') != base.get(k, '') for k in BINDINGS if k != 'coachYarnNode')
                or binding_text(data.get('coachYarnNode')) != binding_text(base.get('coachYarnNode'))):
            errors.append(prefix + ': task ID, points and teaching bindings must be preserved')
        score = data.get('pointValue')
        if type(score) not in (int, float) or not math.isfinite(score) or score <= 0:
            errors.append(prefix + ': invalid points')
        # Older exported assembly tasks contain metadata unused by Unity.
        allowed = set(CONTENT_SCHEMAS[step['type']]['properties']) | set(BINDINGS)
        if 'archetypeId' in data and data['archetypeId'] == base.get('archetypeId'):
            allowed.add('archetypeId')
        if set(data) - allowed:
            errors.append(prefix + ': unexpected question fields')
        before = len(errors)
        clean = content(step)
        check_shape(clean, CONTENT_SCHEMAS[step['type']], prefix, errors)
        if len(errors) != before:
            continue

        def unique(items, field):
            values = [item[field].strip().casefold() if field in {'label', 'prompt'} else item[field] for item in items]
            if len(set(values)) != len(values):
                errors.append(prefix + ': duplicate ' + field)
            return set(values)

        if step['type'] == 'multiple_choice':
            ids = unique(data['options'], 'optionId'); unique(data['options'], 'label')
            if data['correctOptionId'] not in ids:
                errors.append(prefix + ': correct option does not exist')
        elif step['type'] == 'sequence':
            unique(data['cards'], 'cardId'); unique(data['cards'], 'label')
            if sorted(c['correctIndex'] for c in data['cards']) != list(range(len(data['cards']))):
                errors.append(prefix + ': positions must form a complete order')
        elif step['type'] == 'hotspot':
            ids = unique(data['dataFunctions'], 'functionId'); unique(data['dataFunctions'], 'label')
            unique(data['systemFunctions'], 'functionId'); unique(data['systemFunctions'], 'prompt')
            if any(f['correctDataFunctionId'] not in ids for f in data['systemFunctions']):
                errors.append(prefix + ': matching answer does not exist')
        else:
            unique(data['modules'], 'moduleId'); unique(data['modules'], 'label')
            modules = {m['moduleId']: m for m in data['modules']}
            if not any(m['isRequired'] for m in data['modules']):
                errors.append(prefix + ': at least one module must be required')
            for module in data['modules']:
                unique(module['inputPorts'], 'portId'); unique(module['outputPorts'], 'portId')
            seen = set()
            for group in ('requiredEdges', 'forbiddenEdges'):
                for edge in data[group]:
                    identity = tuple(edge[k] for k in ('fromModuleId', 'fromPortId', 'toModuleId', 'toPortId'))
                    source, target = modules.get(edge['fromModuleId']), modules.get(edge['toModuleId'])
                    if (identity in seen or source is None or target is None or source is target
                            or not (group == 'forbiddenEdges' and not edge['fromPortId']) and not any(p['portId'] == edge['fromPortId'] for p in source['outputPorts'])
                            or not (group == 'forbiddenEdges' and not edge['toPortId']) and not any(p['portId'] == edge['toPortId'] for p in target['inputPorts'])):
                        errors.append(prefix + ': invalid, duplicate or conflicting connection')
                    elif group == 'requiredEdges' and (not source['isRequired'] or not target['isRequired']):
                        errors.append(prefix + ': required connections must use required modules')
                    seen.add(identity)
            for required in data['requiredEdges']:
                for forbidden in data['forbiddenEdges']:
                    if (required['fromModuleId'] == forbidden['fromModuleId'] and required['toModuleId'] == forbidden['toModuleId']
                            and all(not forbidden[k] or required[k] == forbidden[k] for k in ('fromPortId', 'toPortId'))):
                        errors.append(prefix + ': a required connection is forbidden')
    return errors[:60]
