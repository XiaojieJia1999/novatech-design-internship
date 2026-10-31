"""Apply verified source and an optional, narrowly verified question-library migration."""
import argparse
import copy
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import urllib.request
import zipfile

APP = Path('/opt/novatech-tts')
FILES = {
    'app.py', 'quiz_api.py', 'quiz_core.py', 'quiz_diagnostics.py', 'quiz_contract.py', 'quiz_curriculum.json',
    'requirements.txt', 'voice_profiles.json', 'export_quiz_curriculum.py', 'export_teaching_screens.py',
    'test_app.py', 'test_quiz.py', 'test_generation_diagnostics.py', 'README.md', 'QUESTION_LIBRARY.md',
    'quiz_admin/index.html', 'quiz_admin/admin.js', 'quiz_admin/admin.css',
}


def unpack(package, stage):
    with zipfile.ZipFile(package) as archive:
        names = archive.namelist()
        if len(names) != len(set(names)) or set(names) != FILES | {'release.json'}:
            raise ValueError('Package contains missing, duplicate or unexpected files.')
        if sum(info.file_size for info in archive.infolist()) > 32 * 1024 * 1024:
            raise ValueError('Package exceeds the 32 MB source limit.')
        for name in names:
            path = stage / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(archive.read(name))
    record = json.loads((stage / 'release.json').read_text(encoding='utf-8-sig'))
    if set(record['sha256']) != FILES:
        raise ValueError('Incomplete source manifest.')
    for name in FILES:
        if hashlib.sha256((stage / name).read_bytes()).hexdigest() != record['sha256'][name]:
            raise ValueError('Checksum mismatch: ' + name)
    return record


def check_paths(app):
    for name in FILES:
        path = app / name
        if path.is_symlink() or path.parent.is_symlink():
            raise ValueError('Deployment refuses symbolic links: ' + name)


def snapshot(app, backup):
    backup.mkdir(parents=True, mode=0o700)
    present = []
    for name in sorted(FILES | {'deployment.json'}):
        source = app / name
        if source.is_file():
            target = backup / name
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(source, target)
            present.append(name)
    (backup / 'previous-files.json').write_text(json.dumps(present), encoding='utf-8')


def restore(app, backup):
    present = set(json.loads((backup / 'previous-files.json').read_text()))
    for name in sorted(FILES | {'deployment.json'}):
        target = app / name
        if name in present:
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(backup / name, target)
        elif target.is_file():
            target.unlink()


def service(action):
    subprocess.run(['sudo', '-n', 'systemctl', action, 'novatech-tts'], check=True, timeout=45)


def healthy():
    for _ in range(15):
        try:
            with urllib.request.urlopen('http://127.0.0.1:8787/health', timeout=2) as response:
                if json.load(response).get('ok') is True:
                    return
        except (OSError, ValueError):
            pass
        time.sleep(1)
    raise RuntimeError('Backend did not pass its health check.')


EXPLANATION_MAX_LENGTH = 150  # Must match quiz_contract and the Unity dialogue limit.


def verify_curriculum_rebinding(before, after, migration):
    """Only rebind declared rooms; question content and operational metadata stay exact."""
    bindings = migration.get('curriculumBindings')
    if not isinstance(bindings, dict) or not bindings:
        raise ValueError('Curriculum rebinding requires explicit room version bindings.')
    for room_id, binding in bindings.items():
        if (not isinstance(room_id, str) or not room_id.strip()
                or not isinstance(binding, dict) or set(binding) != {'from', 'to'}
                or any(not isinstance(binding[key], str) or not binding[key].strip() for key in ('from', 'to'))
                or binding['from'] == binding['to']):
            raise ValueError('Invalid curriculum version binding.')
    if set(before['packs']) != set(after['packs']):
        raise ValueError('Curriculum rebinding cannot add or remove question sets.')
    restored = copy.deepcopy(after)
    changed_rooms, count = set(), 0
    for set_id, pack in after['packs'].items():
        original = before['packs'][set_id]
        if 'curriculumVersion' not in original or 'curriculumVersion' not in pack:
            raise ValueError('Curriculum rebinding requires existing version fields.')
        if original['curriculumVersion'] == pack['curriculumVersion']:
            continue
        room_id = original.get('roomId')
        binding = bindings.get(room_id)
        if (binding is None or original['curriculumVersion'] != binding['from']
                or pack['curriculumVersion'] != binding['to']):
            raise ValueError('Question set does not match its declared curriculum version binding.')
        restored['packs'][set_id]['curriculumVersion'] = original['curriculumVersion']
        changed_rooms.add(room_id)
        count += 1
    # JSON comparison also rejects changes such as a numeric 1 becoming boolean true.
    if json.dumps(before, sort_keys=True) != json.dumps(restored, sort_keys=True):
        raise ValueError('Curriculum rebinding may change only curriculumVersion; original questions and library metadata must remain exact.')
    if changed_rooms != set(bindings):
        raise ValueError('Curriculum version bindings must describe exactly the changed rooms.')
    return count


def verify_curriculum_catalog_snapshot(catalog, migration):
    if hashlib.sha256(catalog.read_bytes()).hexdigest() != migration.get('beforeCatalogSha256'):
        raise ValueError('Installed curriculum catalog changed after preparation; fetch it again before migrating.')


def verify_curriculum_bindings(migration, installed_catalog, staged_catalog, binding_signature, digest,
                               normalize_contract=lambda contract: contract):
    """Prove bindings against actual catalogs using the staged compatibility algorithm."""
    installed = {room['roomId']: room for room in installed_catalog['rooms']}
    staged = {room['roomId']: room for room in staged_catalog['rooms']}
    for room_id, binding in migration['curriculumBindings'].items():
        if room_id not in installed or room_id not in staged:
            raise ValueError('Curriculum rebinding references a room missing from a catalog.')
        source, target = installed[room_id], staged[room_id]
        if source['curriculumVersion'] != binding['from'] or target['curriculumVersion'] != binding['to']:
            raise ValueError('Curriculum version binding does not match the installed and staged catalogs.')
        contract = target.get('compatibilityContract')
        if (not isinstance(contract, dict) or digest(contract) != binding['to']
                or binding_signature(source) != binding_signature(target)
                or ('compatibilityContract' in source
                    and normalize_contract(source['compatibilityContract']) != normalize_contract(contract))):
            raise ValueError('Curriculum rebinding requires identical compatible assessment contracts.')


def verify_library_migration(library, migration):
    """Permit only the declared migration while guarding against intervening edits."""
    original_bytes = library.read_bytes()
    if hashlib.sha256(original_bytes).hexdigest() != migration['beforeSha256']:
        raise ValueError('Question library changed after preparation; fetch it again before migrating.')
    before = json.loads(original_bytes)
    after = migration['library']
    mode = migration.get('mode', 'add_explanations')
    if mode not in ('add_explanations', 'shorten_explanations', 'rebind_curriculum'):
        raise ValueError('Unknown library migration mode.')
    if any(job.get('status') == 'running' for job in before.get('jobs', {}).values()):
        raise ValueError('An AI generation job is running.')
    if mode == 'rebind_curriculum':
        return verify_curriculum_rebinding(before, after, migration)
    stripped_before, stripped_after = copy.deepcopy(before), copy.deepcopy(after)
    if set(before['packs']) != set(after['packs']):
        raise ValueError('Explanation migration cannot add or remove question sets.')
    count = 0
    for set_id, pack in after['packs'].items():
        if pack.get('schemaVersion') != 3:
            raise ValueError('Explanation migration requires schema version 3.')
        for field in ('schemaVersion', 'curriculumVersion'):
            stripped_before['packs'][set_id].pop(field, None)
            stripped_after['packs'][set_id].pop(field, None)
        if mode == 'shorten_explanations' and before['packs'][set_id].get('schemaVersion') != 3:
            raise ValueError('Shortening explanations requires an existing schema version 3 set.')
        for index, step in enumerate(stripped_after['packs'][set_id]['steps']):
            payload_key = {'hotspot': 'hotspotTask', 'sequence': 'sequenceTask', 'assembly': 'assemblyTask'}.get(step['type'])
            if payload_key:
                explanation = step[payload_key].pop('explanation', None)
                if (not isinstance(explanation, str) or not explanation.strip()
                        or len(explanation.encode('utf-16-le', errors='surrogatepass')) // 2 > EXPLANATION_MAX_LENGTH):
                    raise ValueError(f'Every migrated mini-game needs a nonempty explanation of at most {EXPLANATION_MAX_LENGTH} UTF-16 characters.')
                if mode == 'shorten_explanations':
                    previous = stripped_before['packs'][set_id]['steps'][index].get(payload_key, {})
                    if not isinstance(previous.pop('explanation', None), str):
                        raise ValueError('Shortening requires an existing explanation for every mini-game.')
                count += 1
    # Strip only the explicitly authorized text field; answers and all operational metadata remain exact.
    if stripped_before != stripped_after:
        raise ValueError('Explanation migration attempted to change original questions or library metadata.')
    return count


def write_migrated_library(library, migration):
    temporary = library.with_name('library.explanation-upgrade.tmp')
    try:
        temporary.write_text(json.dumps(migration['library'], ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
        shutil.copymode(library, temporary)
        os.replace(temporary, library)
    finally:
        if temporary.exists():
            temporary.unlink()


def apply_release(app, stage, backup, record, migration=None):
    check_paths(app)
    library = app / 'quiz_data/library.json'
    if migration is not None:
        if library.is_symlink() or library.parent.is_symlink():
            raise ValueError('Library migration refuses symbolic links.')
        verify_library_migration(library, migration)
        if migration.get('mode') == 'rebind_curriculum':
            verify_curriculum_catalog_snapshot(app / 'quiz_curriculum.json', migration)
        if (app / '.quiz-explanation-upgrade').exists():
            raise ValueError('A library migration marker already exists; inspect the previous deployment first.')
    snapshot(app, backup)
    service('stop')
    library_backup = backup / 'library.before-explanations.json'
    maintenance = app / '.quiz-explanation-upgrade'
    try:
        if migration is not None:
            # Recheck after stopping the only writer; never overwrite intervening admin edits.
            count = verify_library_migration(library, migration)
            if migration.get('mode') == 'rebind_curriculum':
                verify_curriculum_catalog_snapshot(app / 'quiz_curriculum.json', migration)
            shutil.copy2(library, library_backup)
            library_backup.chmod(0o600)
            # The new API refuses admin writes until health checks and commit finish.
            # Read-only downloads and TTS remain available after startup.
            maintenance.write_text('Question-library migration in progress.\n', encoding='utf-8')
            maintenance.chmod(0o600)
        for name in sorted(FILES):
            target = app / name
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(stage / name, target)
            target.chmod(0o640)
        if migration is not None:
            write_migrated_library(library, migration)
            mode = migration.get('mode', 'add_explanations')
            audit = {'sets': len(migration['library']['packs']), 'mode': mode,
                     'beforeSha256': migration['beforeSha256'],
                     'afterSha256': hashlib.sha256(library.read_bytes()).hexdigest()}
            if mode == 'rebind_curriculum':
                audit.update(reboundSets=count, curriculumBindings=migration['curriculumBindings'],
                             beforeCatalogSha256=migration['beforeCatalogSha256'])
                record['curriculumMigration'] = audit
            else:
                audit.update(questions=count, maxExplanationLength=EXPLANATION_MAX_LENGTH)
                record['explanationMigration'] = audit
        service('start')
        healthy()
        (app / 'deployment.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
        if migration is not None:
            maintenance.unlink()
    except BaseException:
        print('Deployment failed. Restoring previous source files.', flush=True)
        service('stop')
        restore(app, backup)
        if library_backup.exists():
            # Preserve the live library's permissions while restoring its original bytes.
            shutil.copyfile(library_backup, library)
        if migration is not None and maintenance.exists():
            maintenance.unlink()
        service('start')
        healthy()
        print('Previous source restored and healthy.', flush=True)
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('package', type=Path)
    parser.add_argument('--library-migration', type=Path,
                        help='Explicit explanation or compatibility-version migration with beforeSha256 and the prepared library; backed up and rolled back with source.')
    args = parser.parse_args()
    import fcntl  # Linux deployment lock; module functions remain testable on Windows.
    with (APP / '.deploy.lock').open('w') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        with tempfile.TemporaryDirectory(prefix='novatech-stage-') as folder:
            stage = Path(folder)
            record = unpack(args.package, stage)
            current_requirements = (APP / 'requirements.txt').read_text().splitlines()
            if current_requirements != (stage / 'requirements.txt').read_text().splitlines():
                raise ValueError('Dependencies changed. Update and verify the server environment before deploying.')
            library = APP / 'quiz_data/library.json'
            if library.exists():
                data = json.loads(library.read_text())
                if any(job.get('status') == 'running' for job in data.get('jobs', {}).values()):
                    raise RuntimeError('An AI generation job is running. Deploy after it finishes.')
            env = {k: v for k, v in os.environ.items() if not k.startswith(('OPENAI_', 'QUIZ_'))}
            env['PYTHONDONTWRITEBYTECODE'] = '1'
            print('Running isolated backend tests (no AI requests).', flush=True)
            subprocess.run([str(APP / '.venv/bin/python'), '-m', 'unittest', 'test_app', 'test_quiz', 'test_generation_diagnostics'],
                           cwd=stage, env=env, check=True, timeout=180)
            migration = None
            if args.library_migration:
                migration = json.loads(args.library_migration.read_text(encoding='utf-8-sig'))
                verify_library_migration(library, migration)
                # Use the staged contract and current server environment without importing production app.py.
                validation = '''import json, sys
from pathlib import Path
from quiz_contract import validate_steps
sys.path.insert(0, sys.argv[3])
from remote_deploy import verify_curriculum_bindings, verify_curriculum_catalog_snapshot
migration = json.load(open(sys.argv[1], encoding='utf-8-sig'))
catalog = json.load(open('quiz_curriculum.json', encoding='utf-8'))
rooms = {room['roomId']: room for room in catalog['rooms']}
packs = list(migration['library']['packs'].values())
if migration.get('mode') == 'rebind_curriculum':
    from export_quiz_curriculum import catalog_binding_signature, digest, normalize_compatibility_contract
    installed_path = Path(sys.argv[2])
    verify_curriculum_catalog_snapshot(installed_path, migration)
    installed = json.loads(installed_path.read_text(encoding='utf-8-sig'))
    verify_curriculum_bindings(migration, installed, catalog, catalog_binding_signature, digest, normalize_compatibility_contract)
    bindings = migration['curriculumBindings']
    packs = [pack for pack in packs if pack['roomId'] in bindings
             and pack['curriculumVersion'] == bindings[pack['roomId']]['to']]
errors = [(pack['setId'], validate_steps(pack['steps'], rooms[pack['roomId']]['steps'])) for pack in packs]
if any(pack['curriculumVersion'] != rooms[pack['roomId']]['curriculumVersion'] for pack in packs):
    raise ValueError('Prepared question set does not match the staged curriculum version.')
if any(error for _, error in errors):
    raise ValueError(errors)
print('Prepared cloud question library validated.')
'''
                subprocess.run([str(APP / '.venv/bin/python'), '-c', validation, str(args.library_migration.resolve()),
                                str(APP / 'quiz_curriculum.json'), str(Path(__file__).resolve().parent)],
                               cwd=stage, env=env, check=True, timeout=30)
            release_id = time.strftime('%Y%m%dT%H%M%SZ', time.gmtime())
            backup = APP / '.releases' / release_id
            record.update(deployedAt=release_id, previousSource=str(backup))
            apply_release(APP, stage, backup, record, migration)
            print('Deployment succeeded: ' + release_id, flush=True)
            print('Previous source snapshot: ' + str(backup), flush=True)


if __name__ == '__main__':
    main()
