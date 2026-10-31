"""Local exporter tests; the Unity teaching sources are not needed on the server."""
import copy
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from export_quiz_curriculum import (ROOT, build_catalog, catalog_binding_signature, compatibility_contract, compatible_versions,
                                    digest, export, generation_metadata, generation_teaching_text, local_examples,
                                    normalize_compatibility_contract, read_teaching_nodes, teaching_task_ids, teaching_text)
from export_teaching_screens import load_teaching_screens
from quiz_contract import PAYLOADS, content


class TeachingOrderExportTests(unittest.TestCase):
    def room(self):
        return {'roomId': 'example', 'learningObjectives': [
            {'tests': [{'choiceTask': {'taskId': 'first'}}, {'choiceTask': {'taskId': 'second'}}],
             'segments': [{'testTaskIds': ['second']}, {'testTaskIds': ['first']}]},
            {'tests': [{'choiceTask': {'taskId': 'third'}}]},
        ]}

    def test_segment_order_and_unsegmented_fallback(self):
        self.assertEqual(['second', 'first', 'third'], teaching_task_ids(self.room()))
        room = self.room()
        room['learningObjectives'][0]['segments'] = []
        self.assertEqual(['first', 'second', 'third'], teaching_task_ids(room))

    def test_unknown_or_other_objective_reference_is_rejected(self):
        for reference in ('unknown', 'third'):
            room = self.room()
            room['learningObjectives'][0]['segments'][0]['testTaskIds'] = [reference]
            with self.subTest(reference=reference), self.assertRaisesRegex(ValueError, 'unknown task'):
                teaching_task_ids(room)

    def test_omitted_and_duplicate_teaching_tasks_are_rejected(self):
        room = self.room()
        room['learningObjectives'][0]['segments'][0]['testTaskIds'] = []
        with self.assertRaisesRegex(ValueError, 'omits tasks: second'):
            teaching_task_ids(room)
        room['learningObjectives'][0]['segments'][0]['testTaskIds'] = ['first']
        with self.assertRaisesRegex(ValueError, 'duplicate task IDs in teaching order'):
            teaching_task_ids(room)

    def test_duplicate_contract_task_ids_are_rejected(self):
        room = self.room()
        room['learningObjectives'].append(copy.deepcopy(room['learningObjectives'][1]))
        with self.assertRaisesRegex(ValueError, 'duplicate task IDs in assessment contract'):
            teaching_task_ids(room)

    def test_all_four_exported_rooms_match_teaching_and_keep_course_versions(self):
        training = json.loads((ROOT / 'Assets/Resources/Training/training.json').read_text(encoding='utf-8-sig'))
        catalog = json.loads(Path(__file__).with_name('quiz_curriculum.json').read_text(encoding='utf-8'))
        settings = json.loads((ROOT / 'Assets/Resources/Training/RemoteQuizSettings.json').read_text(encoding='utf-8-sig'))
        versions = {room['roomId']: room['curriculumVersion'] for room in settings['rooms']}
        self.assertEqual({'mechatronics', 'iot', 'cps', 'big_data'}, set(versions))
        self.assertEqual(set(versions), {room['roomId'] for room in catalog['rooms']})
        for room in catalog['rooms']:
            source = next(candidate for candidate in training['rooms'] if candidate['roomId'] == room['roomId'])
            self.assertEqual(teaching_task_ids(source), room['teachingTaskIds'])
            self.assertEqual(versions[room['roomId']], room['curriculumVersion'])
            self.assertEqual(compatibility_contract(source), room['compatibilityContract'])
            self.assertEqual(room['curriculumVersion'], digest(room['compatibilityContract']))
            self.assertEqual(room['legacyCurriculumVersion'],
                             digest({key: room[key] for key in ('roomId', 'name', 'steps', 'lessons')}))
            self.assertEqual(room['contentVersion'], next(
                item['contentVersion'] for item in settings['rooms'] if item['roomId'] == room['roomId']))


class GenerationReferencesExportTests(unittest.TestCase):
    @staticmethod
    def step(task_id):
        return {'type': 'multiple_choice', 'choiceTask': {'taskId': task_id, 'question': 'Local base'},
                'variants': [
                    {'variantIndex': 1, 'type': 'multiple_choice', 'choiceTask': {'question': 'Local variant one'}},
                    {'variantIndex': 2, 'type': 'multiple_choice', 'choiceTask': {'question': 'Local variant two'}}]}

    def room(self):
        return {'roomId': 'example', 'conceptName': 'Example', 'learningObjectives': [
            {'objectiveId': 'fundamentals', 'title': 'Fundamentals', 'learningObjective': 'Know the basics',
             'teachingNode': 'intro', 'tests': [self.step('first')]},
            {'objectiveId': 'application', 'title': 'Application', 'learningObjective': 'Apply the concept',
             'segments': [
                 {'title': 'Checklist', 'teachingNode': 'checklist', 'testTaskIds': []},
                 {'title': 'Current application', 'teachingNode': 'current', 'testTaskIds': ['current_task']},
                 {'title': 'Later application', 'teachingNode': 'future', 'testTaskIds': ['later_task']}],
             'tests': [self.step('later_task'), self.step('current_task')]}]}

    def test_current_teaching_support_and_prior_scope_follow_gameplay_not_json_order(self):
        nodes = {'intro': 'Mentor: Basics.', 'checklist': 'Mentor: Use the checklist.',
                 'current': 'Mentor: Current application.', 'future': 'Mentor: Future application.'}
        refs, sources = generation_metadata(self.room(), nodes)
        current = refs['current_task']
        self.assertEqual(['current', 'checklist'], [entry['node'] for entry in current['teaching']])
        self.assertEqual(['intro', 'checklist'], current['priorTeachingNodes'])
        self.assertNotIn('future', current['priorTeachingNodes'])
        self.assertEqual(['intro', 'checklist', 'current'], refs['later_task']['priorTeachingNodes'])
        self.assertEqual('Apply the concept', current['learningObjective'])
        self.assertEqual([], refs['first']['priorTeachingNodes'])
        self.assertEqual(nodes, sources)

    def test_missing_teaching_and_incomplete_local_references_fail_export(self):
        with self.assertRaisesRegex(ValueError, 'missing teaching node'):
            generation_metadata(self.room(), {})
        step = self.step('example')
        step['variants'].pop()
        with self.assertRaisesRegex(ValueError, 'exactly local variants 1 and 2'):
            local_examples(step)

    def test_three_local_examples_drop_runtime_bindings_and_preserve_source(self):
        step = self.step('example')
        original = copy.deepcopy(step)
        examples = local_examples(step)
        self.assertEqual([1, 2, 3], [entry['setNumber'] for entry in examples])
        self.assertEqual(['Local base', 'Local variant one', 'Local variant two'],
                         [entry['example']['choiceTask']['question'] for entry in examples])
        self.assertTrue(all('taskId' not in entry['example']['choiceTask'] for entry in examples))
        self.assertEqual(original, step)

    def test_teaching_cleanup_preserves_dialogue_choices_and_removes_control_metadata(self):
        source = '<<SetDialogueSpeaker Mentor>>\nMentor: Explain the concept. #line:abc\n-> A learner choice\n  You: Why?\n<<return>>'
        self.assertEqual('Mentor: Explain the concept.\n-> A learner choice\nYou: Why?', teaching_text(source))

    def test_referenced_screen_content_is_part_of_teaching_and_missing_pages_fail(self):
        source = 'Mentor: Read this table. #line:abc\n<<TeachFullScreenStep sensor_table>>'
        exported = generation_teaching_text(source, {'sensor_table': 'Sensor = RTD | Accuracy = high'})
        self.assertIn('Mentor: Read this table.', exported)
        self.assertIn('Teaching screen: sensor_table\nSensor = RTD | Accuracy = high', exported)
        self.assertNotIn('<<', exported)
        with self.assertRaisesRegex(ValueError, 'Missing teaching screen content'):
            generation_teaching_text(source, {})

    def test_backend_only_export_does_not_write_unity_sources_or_settings(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            training_dir = root / 'Assets/Resources/Training'
            training_dir.mkdir(parents=True)
            backend = root / 'backend'
            backend.mkdir()
            training = json.dumps({'rooms': [self.room()]}, ensure_ascii=False).encode('utf-8')
            (training_dir / 'training.json').write_bytes(training)
            settings = b'User-owned Unity settings bytes\r\n'
            (training_dir / 'RemoteQuizSettings.json').write_bytes(settings)
            (root / 'Assets/Lessons.yarn').write_text(''.join(
                f'title: {node}\n---\nMentor: {node}.\n===\n'
                for node in ('intro', 'checklist', 'current', 'future')), encoding='utf-8')
            with patch('export_quiz_curriculum.ROOT', root), patch('export_quiz_curriculum.HERE', backend):
                export(write_unity_settings=False)
            self.assertEqual(training, (training_dir / 'training.json').read_bytes())
            self.assertEqual(settings, (training_dir / 'RemoteQuizSettings.json').read_bytes())
            catalog = json.loads((backend / 'quiz_curriculum.json').read_text(encoding='utf-8'))
            self.assertEqual(3, len(catalog['rooms'][0]['generationReferences']['first']['localExamples']))

    def test_refreshing_generation_only_sources_keeps_question_contract_version(self):
        data = {'rooms': [self.room()]}
        nodes = {name: f'Mentor: {name}.' for name in ('intro', 'checklist', 'current', 'future')}
        nodes['intro'] += '\n<<TeachFullScreenStep intro_table>>'
        with patch('export_quiz_curriculum.load_teaching_screens', return_value={'intro_table': 'Current table text'}):
            before = build_catalog(data, nodes)['rooms'][0]
        data['rooms'][0]['learningObjectives'][0]['tests'][0]['variants'][0]['choiceTask']['question'] = 'Updated local variant'
        with patch('export_quiz_curriculum.load_teaching_screens', return_value={'intro_table': 'Updated editable table text'}):
            after = build_catalog(data, nodes)['rooms'][0]
        self.assertEqual(before['curriculumVersion'], after['curriculumVersion'])
        self.assertEqual(before['steps'], after['steps'])
        self.assertEqual(before['lessons'], after['lessons'])
        self.assertNotEqual(before['generationReferences'], after['generationReferences'])
        self.assertNotEqual(before['generationTeachingNodes'], after['generationTeachingNodes'])
        self.assertNotEqual(before['contentVersion'], after['contentVersion'])

    def test_all_four_rooms_export_exact_local_three_and_precise_teaching_scope(self):
        training = json.loads((ROOT / 'Assets/Resources/Training/training.json').read_text(encoding='utf-8-sig'))
        catalog = json.loads(Path(__file__).with_name('quiz_curriculum.json').read_text(encoding='utf-8'))
        nodes = read_teaching_nodes()
        screens = load_teaching_screens(ROOT)
        self.assertEqual(4, len(catalog['rooms']))
        for source, room in zip(training['rooms'], catalog['rooms']):
            self.assertEqual(source['roomId'], room['roomId'])
            refs, prior = room['generationReferences'], []
            self.assertEqual(set(room['teachingTaskIds']), set(refs))
            for objective in source['learningObjectives']:
                steps = {next(v['taskId'] for k, v in step.items() if k.endswith('Task')): step
                         for step in objective.get('tests', [])}
                segments = objective.get('segments') or [
                    {'teachingNode': objective['teachingNode'], 'testTaskIds': list(steps)}]
                for segment in segments:
                    node = segment['teachingNode']
                    self.assertEqual(generation_teaching_text(nodes[node], screens), room['generationTeachingNodes'][node])
                    for task_id in segment.get('testTaskIds', []):
                        reference, step = refs[task_id], steps[task_id]
                        self.assertEqual(node, reference['teaching'][0]['node'])
                        self.assertEqual(prior, reference['priorTeachingNodes'])
                        self.assertEqual(objective['objectiveId'], reference['objectiveId'])
                        self.assertEqual([1, 2, 3], [x['setNumber'] for x in reference['localExamples']])
                        source_steps = [step, *sorted(step['variants'], key=lambda v: v['variantIndex'])]
                        for example, original in zip(reference['localExamples'], source_steps):
                            self.assertEqual({'type': original['type'], PAYLOADS[original['type']]: content(original)},
                                             example['example'])
                    if node not in prior:
                        prior.append(node)


class CurriculumVersionTests(unittest.TestCase):
    def setUp(self):
        self.source = GenerationReferencesExportTests().room()
        for objective in self.source['learningObjectives']:
            for step in objective['tests']:
                step['choiceTask'].update(pointValue=1, coachYarnNode='coach')
        self.nodes = {name: f'Mentor: {name}.' for name in ('intro', 'checklist', 'current', 'future')}

    def catalog_room(self, source=None, nodes=None):
        return build_catalog({'rooms': [source or self.source]}, nodes or self.nodes)['rooms'][0]

    def test_prose_polish_only_changes_content_version(self):
        before = self.catalog_room()
        changed = copy.deepcopy(self.source)
        changed['conceptName'] = 'Renamed display title'
        first = changed['learningObjectives'][0]
        first.update(title='Reworded title', learningObjective='Rephrased unchanged objective',
                     transitionText='Now apply the same concept.')
        first['tests'][0]['choiceTask'].update(question='Reworded question', instruction='Updated instruction',
                                              correctFeedback='Updated feedback', explanation='Updated explanation',
                                              options=[{'optionId': 'a', 'label': 'Reworded option'}])
        first['tests'][0]['variants'][0]['choiceTask']['question'] = 'Reworded local variant'
        changed['learningObjectives'][1]['segments'][0]['title'] = 'Updated screen heading'
        after = self.catalog_room(changed, {**self.nodes, 'intro': 'Mentor: Exactly. intro.'})
        self.assertEqual(before['compatibilityContract'], after['compatibilityContract'])
        self.assertEqual(before['curriculumVersion'], after['curriculumVersion'])
        self.assertNotEqual(before['contentVersion'], after['contentVersion'])
        self.assertNotEqual(before['legacyCurriculumVersion'], after['legacyCurriculumVersion'])

    def test_runtime_contract_changes_invalidate_compatibility(self):
        def task_id(room):
            room['learningObjectives'][0]['tests'][0]['choiceTask']['taskId'] = 'renamed'

        def points(room):
            room['learningObjectives'][0]['tests'][0]['choiceTask']['pointValue'] = 2

        def coach(room):
            room['learningObjectives'][0]['tests'][0]['choiceTask']['coachYarnNode'] = 'other_coach'

        def objective_id(room):
            room['learningObjectives'][0]['objectiveId'] = 'other_objective'

        def teaching_node(room):
            room['learningObjectives'][0]['teachingNode'] = 'checklist'

        def segment_node(room):
            room['learningObjectives'][1]['segments'][1]['teachingNode'] = 'intro'

        def binding(room):
            segments = room['learningObjectives'][1]['segments']
            segments[1]['testTaskIds'], segments[2]['testTaskIds'] = segments[2]['testTaskIds'], segments[1]['testTaskIds']

        def segment_order(room):
            room['learningObjectives'][1]['segments'].reverse()

        def objective_order(room):
            room['learningObjectives'].reverse()

        def template_order(room):
            room['learningObjectives'][1]['tests'].reverse()

        def added_task(room):
            room['learningObjectives'][0]['tests'].append(GenerationReferencesExportTests.step('new_task'))

        def manual_revision(room):
            room['compatibilityRevision'] = 2

        baseline = self.catalog_room()['curriculumVersion']
        for mutation in (task_id, points, coach, objective_id, teaching_node, segment_node, binding,
                         segment_order, objective_order, template_order, added_task, manual_revision):
            changed = copy.deepcopy(self.source)
            mutation(changed)
            with self.subTest(change=mutation.__name__):
                self.assertNotEqual(baseline, self.catalog_room(changed)['curriculumVersion'])

    def test_unused_step_transition_is_removed_without_touching_lesson_transitions(self):
        baseline = self.catalog_room()
        first = self.source['learningObjectives'][0]
        first['transitionText'] = 'Keep the objective handoff.'
        first['tests'][0]['transitionText'] = 'Discard the unused task field.'
        first['tests'][0]['variants'][0]['transitionText'] = 'Discard the unused variant field.'
        self.source['learningObjectives'][1]['segments'][0]['transitionText'] = 'Keep the segment handoff.'
        original = copy.deepcopy(self.source)
        exported = self.catalog_room()
        self.assertEqual(original, self.source)
        self.assertEqual('Keep the objective handoff.', first['transitionText'])
        self.assertEqual('Keep the segment handoff.',
                         self.source['learningObjectives'][1]['segments'][0]['transitionText'])
        self.assertEqual(baseline['curriculumVersion'], exported['curriculumVersion'])
        self.assertEqual(catalog_binding_signature(baseline), catalog_binding_signature(exported))
        self.assertTrue(all('transitionText' not in task for task in exported['compatibilityContract']['tasks']))
        self.assertTrue(all('transitionText' not in step for step in exported['steps']))
        self.assertNotIn('transitionText', json.dumps(exported['generationReferences']))
        self.assertNotEqual(baseline['contentVersion'], exported['contentVersion'])

    def test_effective_segments_do_not_include_unused_parent_node_or_display_identifiers(self):
        before = compatibility_contract(self.source)
        segmented = self.source['learningObjectives'][1]
        segmented['teachingNode'] = 'unused'
        segmented['segments'][0]['segmentId'] = 'display_only_identifier'
        self.assertEqual(before, compatibility_contract(self.source))

    def test_question_type_can_change_without_changing_question_slot(self):
        before = compatibility_contract(self.source)
        step = self.source['learningObjectives'][0]['tests'][0]
        bindings = {key: step['choiceTask'][key] for key in ('taskId', 'pointValue', 'coachYarnNode')}
        del step['choiceTask']
        step.update(type='sequence', sequenceTask=bindings)
        self.assertEqual(before, compatibility_contract(self.source))

    def test_manual_revision_defaults_to_one_and_rejects_invalid_values(self):
        self.assertEqual(1, compatibility_contract(self.source)['compatibilityRevision'])
        before = self.catalog_room()['curriculumVersion']
        self.source['compatibilityRevision'] = 1
        self.assertEqual(before, self.catalog_room()['curriculumVersion'])
        for revision in (0, -1, 1.5, True, None, '1'):
            self.source['compatibilityRevision'] = revision
            with self.subTest(revision=revision), self.assertRaisesRegex(ValueError, 'positive integer'):
                compatibility_contract(self.source)


class CompatibleVersionAliasTests(unittest.TestCase):
    setUp = CurriculumVersionTests.setUp
    catalog_room = CurriculumVersionTests.catalog_room

    def legacy_room(self):
        room = self.catalog_room()
        room['curriculumVersion'] = room.pop('legacyCurriculumVersion')
        for key in ('compatibilityContract', 'contentVersion', 'compatibleVersions'):
            room.pop(key)
        return room

    def test_matching_legacy_catalog_admits_only_proven_previous_version(self):
        current, previous = self.catalog_room(), self.legacy_room()
        self.assertEqual(catalog_binding_signature(current), catalog_binding_signature(previous))
        self.assertEqual([previous['curriculumVersion']], compatible_versions(current, [previous]))
        self.assertEqual([], compatible_versions(current, [current]))

    def test_prose_changes_carry_aliases_but_contract_changes_drop_them(self):
        previous = self.catalog_room()
        previous['compatibleVersions'] = ['a' * 64]
        self.source['learningObjectives'][0]['title'] = 'Rephrased title'
        self.assertEqual(['a' * 64], compatible_versions(self.catalog_room(), [previous]))
        for field, value in (('objectiveId', 'other'), ('teachingNode', 'future')):
            changed = copy.deepcopy(self.source)
            changed['learningObjectives'][0][field] = value
            self.assertEqual([], compatible_versions(self.catalog_room(changed), [previous]))
        self.source['compatibilityRevision'] = 2
        self.assertEqual([], compatible_versions(self.catalog_room(), [previous]))

    def test_legacy_reference_change_or_missing_proof_cannot_admit_alias(self):
        current, previous = self.catalog_room(), self.legacy_room()
        previous['generationReferences']['first']['teaching'][0]['node'] = 'different_node'
        self.assertEqual([], compatible_versions(current, [previous]))
        previous.pop('generationReferences')
        with self.assertRaisesRegex(ValueError, 'cannot prove compatibility'):
            compatible_versions(current, [previous])

    def test_modern_contract_must_match_even_if_legacy_projection_matches(self):
        current, previous = self.catalog_room(), self.catalog_room()
        previous['compatibleVersions'] = ['a' * 64]
        previous['compatibilityContract']['objectives'][0]['segments'].append(
            {'teachingNode': 'future', 'testTaskIds': []})
        self.assertEqual(catalog_binding_signature(current), catalog_binding_signature(previous))
        self.assertEqual([], compatible_versions(current, [previous]))

    def test_old_empty_task_transition_contract_preserves_versions_and_aliases(self):
        current, previous = self.catalog_room(), self.catalog_room()
        for index, task in enumerate(previous['compatibilityContract']['tasks']):
            task['transitionText'] = '' if index % 2 else None
        previous['curriculumVersion'] = digest(previous['compatibilityContract'])
        previous['compatibleVersions'] = ['a' * 64]
        untouched = copy.deepcopy(previous)
        self.assertNotEqual(current['curriculumVersion'], previous['curriculumVersion'])
        self.assertEqual(sorted(['a' * 64, previous['curriculumVersion']]),
                         compatible_versions(current, [previous]))
        self.assertEqual(untouched, previous)

    def test_empty_transition_normalization_does_not_hide_real_contract_changes(self):
        current = self.catalog_room()

        def task_id(contract):
            contract['tasks'][0]['taskId'] = 'other_task'

        def points(contract):
            contract['tasks'][0]['pointValue'] += 1

        def teaching(contract):
            contract['objectives'][0]['segments'][0]['teachingNode'] = 'other_node'

        def revision(contract):
            contract['compatibilityRevision'] += 1

        def nonempty_transition(contract):
            contract['tasks'][0]['transitionText'] = 'Previously bound text'

        def extra_field(contract):
            contract['tasks'][0]['futureBinding'] = 'must not disappear'

        for mutation in (task_id, points, teaching, revision, nonempty_transition, extra_field):
            previous = self.catalog_room()
            for task in previous['compatibilityContract']['tasks']:
                task['transitionText'] = ''
            mutation(previous['compatibilityContract'])
            previous['curriculumVersion'] = digest(previous['compatibilityContract'])
            with self.subTest(change=mutation.__name__):
                self.assertEqual([], compatible_versions(current, [previous]))

    def test_normalization_changes_only_empty_task_fields_and_never_the_input(self):
        contract = {'transitionText': '', 'tasks': [
            {'transitionText': '', 'taskId': 'empty'}, {'transitionText': None},
            {'transitionText': 'kept'}, {'transitionText': ' '}, {'transitionText': False}],
            'objectives': [{'transitionText': '', 'segments': [{'transitionText': None}]}]}
        untouched = copy.deepcopy(contract)
        normalized = normalize_compatibility_contract(contract)
        self.assertEqual(untouched, contract)
        expected = copy.deepcopy(contract)
        expected['tasks'][0].pop('transitionText')
        expected['tasks'][1].pop('transitionText')
        self.assertEqual(expected, normalized)
        self.assertIsNot(normalized['objectives'], contract['objectives'])

    def test_invalid_aliases_cannot_enter_exported_settings(self):
        previous = self.catalog_room()
        previous['compatibleVersions'] = ['not-a-version']
        with self.assertRaisesRegex(ValueError, 'invalid compatible curriculum version'):
            compatible_versions(self.catalog_room(), [previous])


class ExportSettingsPreservationTests(unittest.TestCase):
    def test_refresh_preserves_network_preferences_and_uses_only_proven_aliases(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            training_dir, backend = root / 'Assets/Resources/Training', root / 'backend'
            training_dir.mkdir(parents=True)
            backend.mkdir()
            room = GenerationReferencesExportTests().room()
            (training_dir / 'training.json').write_text(json.dumps({'rooms': [room]}), encoding='utf-8')
            nodes = {node: f'Mentor: {node}.' for node in ('intro', 'checklist', 'current', 'future')}
            old_catalog = build_catalog({'rooms': [room]}, nodes)
            old_room = old_catalog['rooms'][0]
            old_room['curriculumVersion'] = old_room.pop('legacyCurriculumVersion')
            old_room.pop('compatibilityContract')
            old_room.pop('compatibleVersions')
            (backend / 'quiz_curriculum.json').write_text(json.dumps(old_catalog), encoding='utf-8')
            cloud_catalog = copy.deepcopy(old_catalog)
            cloud_room = cloud_catalog['rooms'][0]
            cloud_room['name'] = 'Earlier display name with the same course scope'
            cloud_room['curriculumVersion'] = digest({key: cloud_room[key]
                                                      for key in ('roomId', 'name', 'steps', 'lessons')})
            cloud_path = root / 'previous-cloud-catalog.json'
            cloud_path.write_text(json.dumps(cloud_catalog), encoding='utf-8')
            settings_path = training_dir / 'RemoteQuizSettings.json'
            settings_path.write_text(json.dumps({
                'enabled': False, 'baseUrl': 'https://example.test', 'timeoutSeconds': 17,
                'futureOption': 'preserved', 'rooms': [{'roomId': 'example', 'customFlag': True,
                                                       'compatibleVersions': ['f' * 64]}]}), encoding='utf-8')
            with patch('export_quiz_curriculum.ROOT', root), patch('export_quiz_curriculum.HERE', backend), \
                    patch('export_quiz_curriculum.read_teaching_nodes', return_value=nodes):
                export(compatible_catalogs=[cloud_path])
            settings = json.loads(settings_path.read_text(encoding='utf-8'))
            self.assertFalse(settings['enabled'])
            self.assertEqual('https://example.test', settings['baseUrl'])
            self.assertEqual(17, settings['timeoutSeconds'])
            self.assertEqual('preserved', settings['futureOption'])
            self.assertTrue(settings['rooms'][0]['customFlag'])
            self.assertEqual(sorted([old_room['curriculumVersion'], cloud_room['curriculumVersion']]),
                             settings['rooms'][0]['compatibleVersions'])
            self.assertNotEqual(old_room['curriculumVersion'], settings['rooms'][0]['curriculumVersion'])

    def test_malformed_existing_settings_abort_before_replacing_either_artifact(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            training_dir, backend = root / 'Assets/Resources/Training', root / 'backend'
            training_dir.mkdir(parents=True)
            backend.mkdir()
            room = GenerationReferencesExportTests().room()
            nodes = {node: f'Mentor: {node}.' for node in ('intro', 'checklist', 'current', 'future')}
            (training_dir / 'training.json').write_text(json.dumps({'rooms': [room]}), encoding='utf-8')
            settings_path = training_dir / 'RemoteQuizSettings.json'
            settings_path.write_text('not valid json', encoding='utf-8')
            catalog_path = backend / 'quiz_curriculum.json'
            before = json.dumps(build_catalog({'rooms': [room]}, nodes)).encode()
            catalog_path.write_bytes(before)
            with patch('export_quiz_curriculum.ROOT', root), patch('export_quiz_curriculum.HERE', backend), \
                    patch('export_quiz_curriculum.read_teaching_nodes', return_value=nodes):
                with self.assertRaises(json.JSONDecodeError):
                    export()
            self.assertEqual('not valid json', settings_path.read_text(encoding='utf-8'))
            self.assertEqual(before, catalog_path.read_bytes())


if __name__ == '__main__':
    unittest.main()
