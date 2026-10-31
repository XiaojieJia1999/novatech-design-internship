"""Export the assessment contract and AI references from the game's local teaching sources."""
import argparse
import copy
import hashlib
import json
import re
from pathlib import Path

from export_teaching_screens import load_teaching_screens
from quiz_contract import PAYLOADS, content

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent


def digest(value):
    return hashlib.sha256(json.dumps(value, ensure_ascii=False, sort_keys=True).encode()).hexdigest()


def step_task_id(step):
    return next(value['taskId'] for key, value in step.items() if key.endswith('Task'))


def teaching_task_ids(room):
    """Mirror RoomSessionCoordinator's segmented teaching flow without reordering its contract."""
    ordered, all_ids = [], []
    for objective in room['learningObjectives']:
        ids = [step_task_id(step) for step in objective.get('tests', [])]
        all_ids.extend(ids)
        segments = objective.get('segments')
        references = ([task_id for segment in segments if segment
                       for task_id in (segment.get('testTaskIds') or [])] if segments else ids)
        for task_id in references:
            if task_id not in ids:
                raise ValueError(f"{room['roomId']}: teaching references unknown task '{task_id}' in this objective")
        ordered.extend(references)
    if any(not isinstance(task_id, str) or not task_id.strip() for task_id in all_ids):
        raise ValueError(f"{room['roomId']}: task IDs must be nonempty strings")
    if len(set(all_ids)) != len(all_ids):
        raise ValueError(f"{room['roomId']}: duplicate task IDs in assessment contract")
    if len(set(ordered)) != len(ordered):
        raise ValueError(f"{room['roomId']}: duplicate task IDs in teaching order")
    missing = set(all_ids) - set(ordered)
    if missing:
        raise ValueError(f"{room['roomId']}: teaching order omits tasks: {', '.join(sorted(missing))}")
    return ordered


def compatibility_contract(room):
    """Version the question slots and teaching bindings, not editable lesson prose.

    Changes to the knowledge being taught cannot be inferred reliably from prose.
    Increment the room's compatibilityRevision when its scope changes without a
    corresponding task, scoring, or teaching-binding change.
    """
    revision = room.get('compatibilityRevision', 1)
    if type(revision) is not int or revision < 1:
        raise ValueError(f"{room['roomId']}: compatibilityRevision must be a positive integer")
    teaching_task_ids(room)  # Fail closed on incomplete/ambiguous teaching bindings.
    tasks, objectives = [], []
    for objective in room['learningObjectives']:
        task_ids = []
        for step in objective.get('tests', []):
            payload = step[PAYLOADS[step['type']]]
            task_ids.append(payload['taskId'])
            tasks.append({'taskId': payload['taskId'], 'pointValue': payload.get('pointValue', 0),
                          'coachYarnNode': payload.get('coachYarnNode') or ''})
        segments = objective.get('segments') or [
            {'teachingNode': objective.get('teachingNode'), 'testTaskIds': task_ids}]
        objectives.append({'objectiveId': objective.get('objectiveId') or '', 'segments': [
            {'teachingNode': segment.get('teachingNode') or '',
             'testTaskIds': list(segment.get('testTaskIds') or [])}
            for segment in segments if segment]})
    return {'schemaVersion': 1, 'roomId': room['roomId'], 'compatibilityRevision': revision,
            'tasks': tasks, 'objectives': objectives}


def normalize_compatibility_contract(contract):
    """Remove only the unused empty task transition field from an old contract.

    This is a narrow migration equivalence, not a general contract projection:
    nonempty legacy values and all other fields must still compare exactly.
    """
    normalized = copy.deepcopy(contract)
    if isinstance(normalized, dict) and isinstance(normalized.get('tasks'), list):
        for task in normalized['tasks']:
            if isinstance(task, dict) and task.get('transitionText') in (None, ''):
                task.pop('transitionText', None)
    return normalized


def catalog_binding_signature(room):
    """Compare legacy/new exports using only provable assessment/teaching bindings.

    Older catalogs lack compatibilityContract. Their generation references still
    identify the objective and teaching reached at every slot. Missing references
    must never become an implicit assertion of compatibility during migration.
    """
    tasks = []
    for step in room['steps']:
        payload = step[PAYLOADS[step['type']]]
        tasks.append({'taskId': payload['taskId'], 'pointValue': payload.get('pointValue', 0),
                      'coachYarnNode': payload.get('coachYarnNode') or ''})
    task_ids = [task['taskId'] for task in tasks]
    ordered_ids = room.get('teachingTaskIds', task_ids)
    refs = room.get('generationReferences')
    if (not task_ids or len(set(task_ids)) != len(task_ids)
            or len(ordered_ids) != len(task_ids) or set(ordered_ids) != set(task_ids)
            or not isinstance(refs, dict) or set(refs) != set(task_ids)):
        raise ValueError(f"{room['roomId']}: incomplete assessment/teaching references cannot prove compatibility")
    references = []
    for task_id in ordered_ids:
        ref = refs[task_id]
        teaching, prior = ref.get('teaching'), ref.get('priorTeachingNodes')
        if (not isinstance(ref.get('objectiveId'), str) or not isinstance(teaching, list) or not teaching
                or any(not isinstance(item, dict) or not isinstance(item.get('node'), str)
                       or not item['node'].strip() for item in teaching)
                or not isinstance(prior, list) or any(not isinstance(node, str) or not node.strip() for node in prior)):
            raise ValueError(f"{room['roomId']}: incomplete teaching reference for '{task_id}' cannot prove compatibility")
        references.append({'taskId': task_id, 'objectiveId': ref['objectiveId'],
                           'teachingNodes': [item['node'] for item in teaching], 'priorTeachingNodes': list(prior)})
    revision = room.get('compatibilityContract', {}).get('compatibilityRevision', room.get('compatibilityRevision', 1))
    return {'roomId': room['roomId'], 'compatibilityRevision': revision, 'tasks': tasks,
            'teachingTaskIds': list(ordered_ids), 'references': references}


def compatible_versions(room, previous_rooms):
    """Carry version aliases only across proven compatible catalog snapshots."""
    aliases, signature = set(), catalog_binding_signature(room)
    for previous in previous_rooms:
        if previous['roomId'] != room['roomId']:
            continue
        if catalog_binding_signature(previous) != signature:
            continue
        if ('compatibilityContract' in previous
                and normalize_compatibility_contract(previous['compatibilityContract'])
                != normalize_compatibility_contract(room['compatibilityContract'])):
            continue
        candidates = [previous['curriculumVersion'], *previous.get('compatibleVersions', [])]
        for version in candidates:
            if not isinstance(version, str) or not re.fullmatch(r'[a-f0-9]{64}', version):
                raise ValueError(f"{room['roomId']}: invalid compatible curriculum version")
            if version != room['curriculumVersion']:
                aliases.add(version)
    return sorted(aliases)


def teaching_text(source):
    """Keep displayed dialogue, including choices, without Yarn commands or line identifiers."""
    source = re.sub(r'<<.*?>>', '', source, flags=re.S)
    source = re.sub(r'\s+#line:[^\s]+', '', source)
    return '\n'.join(line.strip() for line in source.splitlines() if line.strip())


def screen_ids(source):
    return list(dict.fromkeys(re.findall(r'<<TeachFullScreenStep\s+([^\s>]+)\s*>>', source)))


def generation_teaching_text(source, screens):
    sections = [teaching_text(source)]
    for step_id in screen_ids(source):
        if not screens.get(step_id):
            raise ValueError(f"Missing teaching screen content for TeachFullScreenStep {step_id}")
        sections.append(f'Teaching screen: {step_id}\n{screens[step_id]}')
    return '\n\n'.join(section for section in sections if section)


def local_examples(step):
    """Export base + local variants 1/2, using Unity's whole-payload variant selection."""
    variants = step.get('variants') or []
    if len(variants) != 2 or {v.get('variantIndex') for v in variants} != {1, 2}:
        raise ValueError(f"{step_task_id(step)}: expected exactly local variants 1 and 2")
    examples = []
    for set_number in range(1, 4):
        variant = {} if set_number == 1 else next(v for v in variants if v['variantIndex'] == set_number - 1)
        kind = variant.get('type') or step['type']
        if kind not in PAYLOADS:
            raise ValueError(f"{step_task_id(step)}: unsupported local question type '{kind}'")
        key = PAYLOADS[kind]
        payload = variant.get(key) if variant.get(key) is not None else step.get(key)
        if payload is None:
            raise ValueError(f"{step_task_id(step)}: missing local set {set_number} question payload")
        example = {'type': kind, key: content({'type': kind, key: payload})}
        examples.append({'setNumber': set_number, 'example': example})
    return examples


def generation_metadata(room, nodes, screens=None):
    """Bind each question slot to teaching reached at that point, never a later lesson."""
    references, sources, prior_nodes = {}, {}, []
    for objective in room['learningObjectives']:
        steps = {step_task_id(step): step for step in objective.get('tests', [])}
        segments = objective.get('segments') or [
            {'title': objective.get('title'), 'teachingNode': objective.get('teachingNode'),
             'testTaskIds': list(steps)}]
        supporting = []
        for segment in segments:
            if not segment:
                continue
            node = segment.get('teachingNode')
            if not node or node not in nodes:
                raise ValueError(f"{room['roomId']}: missing teaching node '{node}' for AI references")
            text = generation_teaching_text(nodes[node], screens or {})
            if not text:
                raise ValueError(f"{room['roomId']}: teaching node '{node}' has no displayed teaching text")
            current = {'node': node, 'title': segment.get('title') or objective.get('title'), 'text': text}
            sources[node] = text
            task_ids = segment.get('testTaskIds') or []
            for task_id in task_ids:
                if task_id not in steps:
                    raise ValueError(f"{room['roomId']}: teaching references unknown task '{task_id}' in this objective")
                if task_id in references:
                    raise ValueError(f"{room['roomId']}: duplicate teaching reference for '{task_id}'")
                references[task_id] = {
                    'objectiveId': objective.get('objectiveId', ''),
                    'objectiveTitle': objective.get('title', ''),
                    'learningObjective': objective.get('learningObjective', ''),
                    'teaching': [current, *supporting],
                    'priorTeachingNodes': list(prior_nodes),
                    'localExamples': local_examples(steps[task_id]),
                }
            if not task_ids:
                supporting.append(current)
            if node not in prior_nodes:
                prior_nodes.append(node)
    if set(references) != set(teaching_task_ids(room)):
        raise ValueError(f"{room['roomId']}: AI references do not cover every question slot")
    return references, sources


def read_teaching_nodes():
    nodes = {}
    for path in (ROOT / 'Assets').rglob('*.yarn'):
        source = path.read_text(encoding='utf-8-sig')
        for match in re.finditer(r'^title:\s*(.+?)\s*\n.*?^---\s*\n(.*?)^===', source, re.M | re.S):
            nodes[match[1].strip()] = match[2].strip()
    return nodes


def build_catalog(data, nodes):
    referenced_screens = set()
    for room in data['rooms']:
        for objective in room['learningObjectives']:
            for segment in objective.get('segments') or [objective]:
                if segment:
                    referenced_screens.update(screen_ids(nodes.get(segment.get('teachingNode'), '')))
    screens = load_teaching_screens(ROOT, referenced_screens)
    rooms = []
    for room in data['rooms']:
        steps, lessons = [], []
        for objective in room['learningObjectives']:
            steps.extend({k: v for k, v in step.items() if k not in ('variants', 'transitionText')}
                         for step in objective.get('tests', []))
            node_names = [objective.get('teachingNode')] + [s.get('teachingNode') for s in objective.get('segments', [])]
            lessons.append({'title': objective.get('title'), 'learningObjective': objective.get('learningObjective'),
                            'teaching': [nodes[n] for n in node_names if n in nodes],
                            'taskIds': [step_task_id(t) for t in objective.get('tests', [])]})
        entry = {'roomId': room['roomId'], 'name': room['conceptName'], 'steps': steps, 'lessons': lessons}
        # Keep the previous fingerprint for an explicit, validated one-time migration.
        entry['legacyCurriculumVersion'] = digest(entry)
        entry['compatibilityContract'] = compatibility_contract(room)
        entry['curriculumVersion'] = digest(entry['compatibilityContract'])
        entry['compatibleVersions'] = []
        # Admin display metadata must not invalidate already published question sets.
        entry['teachingTaskIds'] = teaching_task_ids(room)
        # Generation-only references do not change the game's question JSON or course compatibility.
        entry['generationReferences'], entry['generationTeachingNodes'] = generation_metadata(room, nodes, screens)
        # This fingerprint tracks generation/reference freshness independently of
        # whether already-published questions still fit the game's assessment slots.
        teaching_nodes = {name: nodes[name] for name in entry['generationTeachingNodes']}
        teaching_screens = {step_id: screens[step_id] for source in teaching_nodes.values()
                            for step_id in screen_ids(source)}
        entry['contentVersion'] = digest({'room': room, 'teachingNodes': teaching_nodes,
                                          'teachingScreens': teaching_screens})
        rooms.append(entry)
    return {'schemaVersion': 1, 'rooms': rooms}


def export(write_unity_settings=True, compatible_catalogs=()):
    training_text = (ROOT / 'Assets/Resources/Training/training.json').read_text(encoding='utf-8-sig')
    catalog = build_catalog(json.loads(training_text), read_teaching_nodes())
    previous_rooms = []
    catalog_path = HERE / 'quiz_curriculum.json'
    for previous_path in ([catalog_path] if catalog_path.exists() else []) + [Path(path) for path in compatible_catalogs]:
        previous_rooms.extend(json.loads(previous_path.read_text(encoding='utf-8-sig'))['rooms'])
    for room in catalog['rooms']:
        room['compatibleVersions'] = compatible_versions(room, previous_rooms)
    if write_unity_settings:
        settings_path = ROOT / 'Assets/Resources/Training/RemoteQuizSettings.json'
        settings = {'enabled': True, 'baseUrl': 'https://seriousgame.polandcentral.cloudapp.azure.com', 'timeoutSeconds': 8,
                    'rooms': []}
        if settings_path.exists():
            existing = json.loads(settings_path.read_text(encoding='utf-8-sig'))
            if not isinstance(existing, dict) or not isinstance(existing.get('rooms', []), list):
                raise ValueError('RemoteQuizSettings.json must be an object with a rooms array')
            settings.update(existing)
        previous_settings = {room['roomId']: room for room in settings.get('rooms', [])}
        settings['trainingSha256'] = hashlib.sha256(training_text.encode()).hexdigest()
        settings['rooms'] = [{**previous_settings.get(room['roomId'], {}), 'roomId': room['roomId'],
                              **{key: room[key] for key in ('curriculumVersion', 'contentVersion',
                                                            'compatibilityContract', 'compatibleVersions')}}
                             for room in catalog['rooms']]
    # Parse/prove every input before writing either generated artifact.
    catalog_path.write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    if write_unity_settings:
        settings_path.write_text(json.dumps(settings, indent=2) + '\n', encoding='utf-8')
    print('Exported: ' + ', '.join(f"{r['roomId']} ({len(r['steps'])} tasks)" for r in catalog['rooms']))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--backend-only', action='store_true', help='Refresh backend references without writing Unity settings.')
    parser.add_argument('--compatible-catalog', action='append', default=[], metavar='PATH',
                        help='Admit previous version aliases only after proving its exported bindings match (repeatable).')
    args = parser.parse_args()
    export(write_unity_settings=not args.backend_only, compatible_catalogs=args.compatible_catalog)
