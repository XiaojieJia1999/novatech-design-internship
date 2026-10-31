"""Deployment safety checks; never contact Azure or start real services."""
import hashlib
import copy
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import remote_deploy as deploy

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from export_quiz_curriculum import digest, normalize_compatibility_contract


class DeploymentTests(unittest.TestCase):
    def test_unexpected_runtime_file_is_rejected(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            package = root / 'source.zip'
            with zipfile.ZipFile(package, 'w') as archive:
                archive.writestr('.env', 'must not be deployed')
            with self.assertRaisesRegex(ValueError, 'unexpected'):
                deploy.unpack(package, root / 'stage')
            self.assertFalse((root / 'stage/.env').exists())

    def test_checksums_detect_corrupt_package(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            package = root / 'source.zip'
            digest = hashlib.sha256(b'original').hexdigest()
            with zipfile.ZipFile(package, 'w') as archive:
                for name in deploy.FILES:
                    archive.writestr(name, 'modified' if name == 'app.py' else 'original')
                archive.writestr('release.json', json.dumps({'sha256': {n: digest for n in deploy.FILES}}))
            with self.assertRaisesRegex(ValueError, 'Checksum mismatch'):
                deploy.unpack(package, root / 'stage')

    def exercise(self, fail):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            app, stage, backup = root / 'app', root / 'stage', root / 'backup'
            for name in deploy.FILES:
                for base, content in [(app, 'previous'), (stage, 'next')]:
                    path = base / name
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.write_text(content)
            # Verify rollback removes files absent from the old release, too.
            (app / 'README.md').unlink()
            protected = {'.env': 'secret fixture', 'quiz_data/library.json': 'existing questions',
                         'cache/speech.wav': 'existing speech', '.venv/marker': 'existing environment'}
            for name, content in protected.items():
                path = app / name
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(content)
            (app / 'deployment.json').write_text('previous metadata')
            with patch.object(deploy, 'service') as service, patch.object(deploy, 'healthy') as health:
                if fail:
                    health.side_effect = [RuntimeError('simulated startup failure'), None]
                    with self.assertRaisesRegex(RuntimeError, 'startup failure'):
                        deploy.apply_release(app, stage, backup, {'sourceVersion': 'test'})
                    self.assertEqual('previous', (app / 'app.py').read_text())
                    self.assertFalse((app / 'README.md').exists())
                    self.assertEqual('previous metadata', (app / 'deployment.json').read_text())
                    self.assertEqual(['stop', 'start', 'stop', 'start'], [c.args[0] for c in service.call_args_list])
                else:
                    deploy.apply_release(app, stage, backup, {'sourceVersion': 'test'})
                    self.assertEqual('next', (app / 'app.py').read_text())
                    self.assertEqual('test', json.loads((app / 'deployment.json').read_text())['sourceVersion'])
                for name, content in protected.items():
                    self.assertEqual(content, (app / name).read_text())

    def test_success_preserves_runtime_data(self):
        self.exercise(False)

    def test_failed_start_rolls_back_without_touching_runtime_data(self):
        self.exercise(True)

    def migration_fixture(self):
        before = {'packs': {'set1': {'setId': 'set1', 'schemaVersion': 2, 'curriculumVersion': 'old',
                  'status': 'published', 'publishSequence': 7, 'revision': 2,
                  'steps': [{'type': 'sequence', 'sequenceTask': {'taskId': 'q1', 'cards': ['sense', 'act']}}]}},
                  'jobs': {'job1': {'status': 'completed'}}, 'sequences': {'room': 7}}
        after = copy.deepcopy(before)
        pack = after['packs']['set1']
        pack.update(schemaVersion=3, curriculumVersion='new')
        pack['steps'][0]['sequenceTask']['explanation'] = 'Sensing supplies the information needed before an action can be chosen.'
        raw = json.dumps(before).encode()
        return raw, {'beforeSha256': hashlib.sha256(raw).hexdigest(), 'library': after}

    def test_explanation_upgrade_preserves_answers_jobs_and_publication(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.migration_fixture()
            library.write_bytes(raw)
            self.assertEqual(1, deploy.verify_library_migration(library, migration))
            deploy.write_migrated_library(library, migration)
            self.assertEqual(migration['library'], json.loads(library.read_text()))
            self.assertFalse(library.with_name('library.explanation-upgrade.tmp').exists())

    def test_upgrade_rejects_changed_question_or_publication(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.migration_fixture()
            library.write_bytes(raw)
            for mutate in (
                lambda d: d['packs']['set1']['steps'][0]['sequenceTask']['cards'].reverse(),
                lambda d: d['packs']['set1'].update(status='draft'),
                lambda d: d['jobs']['job1'].update(status='failed'),
                lambda d: d['sequences'].update(room=8),
            ):
                altered = copy.deepcopy(migration)
                mutate(altered['library'])
                with self.assertRaisesRegex(ValueError, 'original questions or library metadata'):
                    deploy.verify_library_migration(library, altered)

    def test_upgrade_rejects_concurrent_library_edits(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.migration_fixture()
            library.write_bytes(raw + b' ')
            with self.assertRaisesRegex(ValueError, 'changed after preparation'):
                deploy.verify_library_migration(library, migration)

    def test_shortening_replaces_only_existing_explanations(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            _, migration = self.migration_fixture()
            before = copy.deepcopy(migration['library'])
            before['packs']['set1']['steps'][0]['sequenceTask']['explanation'] = 'Original explanation. ' * 20
            raw = json.dumps(before).encode()
            library.write_bytes(raw)
            migration.update(mode='shorten_explanations', beforeSha256=hashlib.sha256(raw).hexdigest())
            self.assertEqual(1, deploy.verify_library_migration(library, migration))
            migration['library']['packs']['set1']['steps'][0]['sequenceTask']['cards'].reverse()
            with self.assertRaisesRegex(ValueError, 'original questions or library metadata'):
                deploy.verify_library_migration(library, migration)

    def test_migration_enforces_display_limit_including_utf16(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.migration_fixture()
            library.write_bytes(raw)
            payload = migration['library']['packs']['set1']['steps'][0]['sequenceTask']
            payload['explanation'] = 'x' * deploy.EXPLANATION_MAX_LENGTH
            self.assertEqual(1, deploy.verify_library_migration(library, migration))
            for text in ('x' * (deploy.EXPLANATION_MAX_LENGTH + 1), '\U0001f600' * (deploy.EXPLANATION_MAX_LENGTH // 2 + 1)):
                payload['explanation'] = text
                with self.assertRaisesRegex(ValueError, 'at most 150'):
                    deploy.verify_library_migration(library, migration)

    def rebinding_fixture(self, running=False):
        _, upgrade = self.migration_fixture()
        before = copy.deepcopy(upgrade['library'])
        before['packs']['set1'].update(roomId='room', curriculumVersion='legacy')
        if running:
            before['jobs']['job1']['status'] = 'running'
        after = copy.deepcopy(before)
        after['packs']['set1']['curriculumVersion'] = 'stable'
        raw = json.dumps(before).encode()
        return raw, {'beforeSha256': hashlib.sha256(raw).hexdigest(), 'library': after,
                     'beforeCatalogSha256': hashlib.sha256(b'previous').hexdigest(),
                     'mode': 'rebind_curriculum', 'curriculumBindings': {'room': {'from': 'legacy', 'to': 'stable'}}}

    def test_curriculum_rebinding_preserves_all_other_library_values(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.rebinding_fixture()
            library.write_bytes(raw)
            self.assertEqual(1, deploy.verify_library_migration(library, migration))
            deploy.write_migrated_library(library, migration)
            actual = json.loads(library.read_text())
            self.assertEqual('stable', actual['packs']['set1']['curriculumVersion'])
            actual['packs']['set1']['curriculumVersion'] = 'legacy'
            self.assertEqual(json.loads(raw), actual)

    def test_curriculum_rebinding_rejects_question_schema_and_operational_changes(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.rebinding_fixture()
            library.write_bytes(raw)
            for mutate in (
                lambda d: d['packs']['set1'].update(schemaVersion=4),
                lambda d: d['packs']['set1'].update(status='draft'),
                lambda d: d['packs']['set1'].update(revision=3),
                lambda d: d['packs']['set1'].update(publishSequence=8),
                lambda d: d['packs']['set1'].update(roomId='other'),
                lambda d: d['packs']['set1']['steps'][0]['sequenceTask']['cards'].reverse(),
                lambda d: d['packs']['set1']['steps'][0]['sequenceTask'].update(explanation='Changed explanation.'),
                lambda d: d['jobs']['job1'].update(status='failed'),
                lambda d: d['sequences'].update(room=8),
                lambda d: d.update(extra='metadata'),
            ):
                altered = copy.deepcopy(migration)
                mutate(altered['library'])
                with self.subTest(mutation=mutate), self.assertRaisesRegex(ValueError, 'only curriculumVersion'):
                    deploy.verify_library_migration(library, altered)

    def test_curriculum_rebinding_rejects_added_removed_or_undeclared_sets(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.rebinding_fixture()
            library.write_bytes(raw)
            for mutate in (
                lambda d: d['library']['packs'].clear(),
                lambda d: d['library']['packs'].update(set2=copy.deepcopy(d['library']['packs']['set1'])),
                lambda d: d.pop('curriculumBindings'),
                lambda d: d['curriculumBindings']['room'].update(**{'from': 'unknown'}),
                lambda d: d['curriculumBindings']['room'].update(to='unknown'),
                lambda d: d['curriculumBindings'].update(other={'from': 'old', 'to': 'new'}),
                lambda d: d['library']['packs']['set1'].pop('curriculumVersion'),
            ):
                altered = copy.deepcopy(migration)
                mutate(altered)
                with self.subTest(mutation=mutate), self.assertRaises(ValueError):
                    deploy.verify_library_migration(library, altered)

    def test_curriculum_rebinding_rejects_stale_library_and_running_generation(self):
        with tempfile.TemporaryDirectory() as folder:
            library = Path(folder) / 'library.json'
            raw, migration = self.rebinding_fixture()
            library.write_bytes(raw + b' ')
            with self.assertRaisesRegex(ValueError, 'changed after preparation'):
                deploy.verify_library_migration(library, migration)
            raw, migration = self.rebinding_fixture(running=True)
            library.write_bytes(raw)
            with self.assertRaisesRegex(ValueError, 'generation job is running'):
                deploy.verify_library_migration(library, migration)

    def test_curriculum_binding_proof_checks_both_catalogs_and_compatibility(self):
        _, migration = self.rebinding_fixture()
        installed = {'rooms': [{'roomId': 'room', 'curriculumVersion': 'legacy', 'bindingSignature': 'same'}]}
        staged = {'rooms': [{'roomId': 'room', 'curriculumVersion': 'stable', 'bindingSignature': 'same',
                             'compatibilityContract': {'version': 'stable'}}]}
        get_signature, digest = lambda room: room['bindingSignature'], lambda contract: contract['version']
        deploy.verify_curriculum_bindings(migration, installed, staged, get_signature, digest)
        for catalog_index, key, value in (
            (0, 'curriculumVersion', 'another-legacy'), (1, 'curriculumVersion', 'another-target'),
            (0, 'bindingSignature', 'incompatible'), (1, 'bindingSignature', 'incompatible'),
            (1, 'compatibilityContract', {'version': 'incompatible'}),
            (0, 'compatibilityContract', {'version': 'incompatible'}),
            (0, 'roomId', 'missing'),
        ):
            catalogs = [copy.deepcopy(installed), copy.deepcopy(staged)]
            catalogs[catalog_index]['rooms'][0][key] = value
            with self.subTest(catalog=catalog_index, key=key), self.assertRaises(ValueError):
                deploy.verify_curriculum_bindings(migration, *catalogs, get_signature, digest)

    def test_curriculum_rebinding_removes_only_empty_legacy_task_transition(self):
        target_contract = {'schemaVersion': 1, 'roomId': 'room', 'compatibilityRevision': 1,
                           'tasks': [{'taskId': 'task1', 'pointValue': 5, 'coachYarnNode': 'Coach'}],
                           'objectives': [{'objectiveId': 'objective1', 'segments': [
                               {'teachingNode': 'Teach', 'testTaskIds': ['task1']}]}]}
        target_version = digest(target_contract)
        get_signature = lambda room: room['bindingSignature']

        def fixtures(source_contract):
            source_version = digest(source_contract)
            migration = {'curriculumBindings': {'room': {'from': source_version, 'to': target_version}}}
            installed = {'rooms': [{'roomId': 'room', 'curriculumVersion': source_version,
                                    'compatibilityContract': source_contract, 'bindingSignature': 'same'}]}
            staged = {'rooms': [{'roomId': 'room', 'curriculumVersion': target_version,
                                 'compatibilityContract': target_contract, 'bindingSignature': 'same'}]}
            return migration, installed, staged

        for empty in (None, ''):
            source = copy.deepcopy(target_contract)
            source['tasks'][0]['transitionText'] = empty
            args = fixtures(source)
            with self.subTest(empty=empty):
                # Normalization is explicit; ordinary deployment proofs remain exact.
                with self.assertRaises(ValueError):
                    deploy.verify_curriculum_bindings(*args, get_signature, digest)
                deploy.verify_curriculum_bindings(*args, get_signature, digest, normalize_compatibility_contract)
                self.assertIn('transitionText', source['tasks'][0])

        for mutate in (
            lambda c: c['tasks'][0].update(transitionText='Legacy content'),
            lambda c: c['tasks'][0].update(transitionText=' '),
            lambda c: c['tasks'][0].update(taskId='another-task'),
            lambda c: c['tasks'][0].update(pointValue=10),
            lambda c: c['tasks'][0].update(coachYarnNode='AnotherCoach'),
            lambda c: c.update(compatibilityRevision=2),
            lambda c: c['objectives'][0].update(objectiveId='another-objective'),
            lambda c: c['objectives'][0]['segments'][0].update(teachingNode='AnotherTeach'),
            lambda c: c['objectives'][0]['segments'][0].update(testTaskIds=['another-task']),
            lambda c: c['objectives'][0].update(transitionText=''),
            lambda c: c.update(unrecognized=None),
        ):
            source = copy.deepcopy(target_contract)
            source['tasks'][0]['transitionText'] = ''
            mutate(source)
            with self.subTest(mutation=mutate), self.assertRaises(ValueError):
                deploy.verify_curriculum_bindings(*fixtures(source), get_signature, digest, normalize_compatibility_contract)

    def test_curriculum_rebinding_rejects_changed_or_unpinned_installed_catalog(self):
        with tempfile.TemporaryDirectory() as folder:
            catalog = Path(folder) / 'quiz_curriculum.json'
            _, migration = self.rebinding_fixture()
            catalog.write_bytes(b'previous')
            deploy.verify_curriculum_catalog_snapshot(catalog, migration)
            catalog.write_bytes(b'previous ')
            with self.assertRaisesRegex(ValueError, 'catalog changed after preparation'):
                deploy.verify_curriculum_catalog_snapshot(catalog, migration)
            migration.pop('beforeCatalogSha256')
            with self.assertRaisesRegex(ValueError, 'catalog changed after preparation'):
                deploy.verify_curriculum_catalog_snapshot(catalog, migration)

    def test_curriculum_rebinding_success_or_failure_keeps_publication_and_answers(self):
        for fail in (False, True):
            with self.subTest(fail=fail), tempfile.TemporaryDirectory() as folder:
                root = Path(folder)
                app, stage, backup = root / 'app', root / 'stage', root / 'backup'
                for name in deploy.FILES:
                    for base, content in ((app, 'previous'), (stage, 'next')):
                        path = base / name
                        path.parent.mkdir(parents=True, exist_ok=True)
                        path.write_text(content)
                library = app / 'quiz_data/library.json'
                library.parent.mkdir()
                raw, migration = self.rebinding_fixture()
                library.write_bytes(raw)
                with patch.object(deploy, 'service'), patch.object(deploy, 'healthy') as health:
                    if fail:
                        health.side_effect = [RuntimeError('failed health'), None]
                        with self.assertRaisesRegex(RuntimeError, 'failed health'):
                            deploy.apply_release(app, stage, backup, {}, migration)
                        self.assertEqual(raw, library.read_bytes())
                        self.assertEqual('previous', (app / 'app.py').read_text())
                    else:
                        deploy.apply_release(app, stage, backup, {}, migration)
                        self.assertEqual(migration['library'], json.loads(library.read_text()))
                        audit = json.loads((app / 'deployment.json').read_text())['curriculumMigration']
                        self.assertEqual(1, audit['reboundSets'])
                        self.assertEqual(migration['curriculumBindings'], audit['curriculumBindings'])
                self.assertEqual(raw, (backup / 'library.before-explanations.json').read_bytes())
                self.assertFalse((app / '.quiz-explanation-upgrade').exists())

    def test_curriculum_rebinding_rechecks_library_after_stopping_service(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            app, stage, backup = root / 'app', root / 'stage', root / 'backup'
            for name in deploy.FILES:
                for base in (app, stage):
                    path = base / name
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.write_text('source')
            library = app / 'quiz_data/library.json'
            library.parent.mkdir()
            raw, migration = self.rebinding_fixture()
            library.write_bytes(raw)
            (app / 'quiz_curriculum.json').write_bytes(b'previous')
            stopped = False

            def stop_with_intervening_edit(action):
                nonlocal stopped
                if action == 'stop' and not stopped:
                    library.write_bytes(raw + b' ')
                    stopped = True

            with patch.object(deploy, 'service', side_effect=stop_with_intervening_edit), patch.object(deploy, 'healthy'):
                with self.assertRaisesRegex(ValueError, 'changed after preparation'):
                    deploy.apply_release(app, stage, backup, {}, migration)
            self.assertEqual(raw + b' ', library.read_bytes())
            self.assertFalse((app / '.quiz-explanation-upgrade').exists())

    def test_failed_upgrade_rolls_back_source_and_library_together(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            app, stage, backup = root / 'app', root / 'stage', root / 'backup'
            for name in deploy.FILES:
                for base, text in ((app, 'previous'), (stage, 'next')):
                    path = base / name
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.write_text(text)
            library = app / 'quiz_data/library.json'
            library.parent.mkdir()
            raw, migration = self.migration_fixture()
            library.write_bytes(raw)
            with patch.object(deploy, 'service'), patch.object(deploy, 'healthy', side_effect=[RuntimeError('failed health'), None]):
                with self.assertRaisesRegex(RuntimeError, 'failed health'):
                    deploy.apply_release(app, stage, backup, {}, migration)
            self.assertEqual(raw, library.read_bytes())
            self.assertEqual('previous', (app / 'app.py').read_text())
            self.assertEqual(raw, (backup / 'library.before-explanations.json').read_bytes())
            self.assertFalse((app / '.quiz-explanation-upgrade').exists())


if __name__ == '__main__':
    unittest.main()
