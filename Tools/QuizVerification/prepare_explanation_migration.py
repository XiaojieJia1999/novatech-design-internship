"""Prepare (never upload) an explicit schema 3 cloud explanation addition or shortening.

Existing questions, publication state, jobs and counters are compared before writing.
The deployment transaction repeats that check against the stopped server's live file.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'Tools/TTSBackendPython'))
sys.path.insert(0, str(ROOT / 'Tools/TTSBackendPython/deploy'))
from quiz_contract import PAYLOADS, SCHEMA_VERSION, validate_steps
from remote_deploy import verify_library_migration


def prepare(before_path, explanations_path, output_path, shorten_existing=False):
    original = before_path.read_bytes()
    library = json.loads(original)
    explanations = json.loads(explanations_path.read_text(encoding='utf-8'))
    catalog = json.loads((ROOT / 'Tools/TTSBackendPython/quiz_curriculum.json').read_text(encoding='utf-8'))
    rooms = {room['roomId']: room for room in catalog['rooms']}
    if set(explanations) != set(library['packs']):
        raise ValueError('Explanation map must cover exactly the existing sets.')
    before = copy.deepcopy(library)
    for set_id, pack in library['packs'].items():
        expected = {step[PAYLOADS[step['type']]]['taskId'] for step in pack['steps'] if step['type'] != 'multiple_choice'}
        if set(explanations[set_id]) != expected:
            raise ValueError('Explanation map must cover exactly the actual non-choice tasks in ' + set_id)
        for step in pack['steps']:
            if step['type'] == 'multiple_choice':
                continue
            payload = step[PAYLOADS[step['type']]]
            if 'explanation' in payload and not shorten_existing:
                raise ValueError('This one-time upgrade will not replace an existing explanation.')
            if shorten_existing and not isinstance(payload.get('explanation'), str):
                raise ValueError('Shortening requires an existing explanation: ' + payload['taskId'])
            payload['explanation'] = explanations[set_id][payload['taskId']]
        pack['schemaVersion'] = SCHEMA_VERSION
        pack['curriculumVersion'] = rooms[pack['roomId']]['curriculumVersion']
        errors = validate_steps(pack['steps'], rooms[pack['roomId']]['steps'])
        if errors:
            raise ValueError(f'{set_id}: {errors}')
    migration = {'mode': 'shorten_explanations' if shorten_existing else 'add_explanations',
                 'beforeSha256': hashlib.sha256(original).hexdigest(), 'library': library}
    count = verify_library_migration(before_path, migration)
    output_path.write_text(json.dumps(migration, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    assert library['jobs'] == before['jobs'] and library['sequences'] == before['sequences']
    print(f'Prepared {len(library["packs"])} existing sets / {count} explanations; original questions, status, jobs and counters unchanged.')
    return migration


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('before', type=Path)
    parser.add_argument('explanations', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--shorten-existing', action='store_true',
                        help='Explicitly revise only existing explanations to the current dialogue length limit.')
    args = parser.parse_args()
    prepare(args.before, args.explanations, args.output, args.shorten_existing)
