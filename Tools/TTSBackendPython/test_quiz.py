import copy
import json
import os
import tempfile
import threading
import time
import unittest
from types import SimpleNamespace
from pathlib import Path
from unittest.mock import patch

from fastapi import FastAPI
from fastapi.testclient import TestClient
from quiz_api import install_quiz, password_hash
from quiz_core import QuizStore, generate_steps, generation_config, generation_timeout_seconds, task_id, validate_steps
from quiz_contract import CONTENT_SCHEMAS, EXPLANATION, EXPLANATION_MAX_LENGTH, PAYLOADS, bind_content, canonical_steps, check_shape, content, question_schema, utf16_length

CATALOG = Path(__file__).with_name('quiz_curriculum.json')
PASSWORD_HASH = password_hash('local-test-password')


class QuizSchemaTests(unittest.TestCase):
    def test_optional_empty_coach_binding_matches_unity_and_compatibility_contract(self):
        template = canonical_steps(json.loads(CATALOG.read_text(encoding='utf-8'))['rooms'][0]['steps'])[:1]
        payload = PAYLOADS[template[0]['type']]
        template[0][payload].pop('coachYarnNode', None)
        for empty in ('', None):
            changed = copy.deepcopy(template)
            changed[0][payload]['coachYarnNode'] = empty
            self.assertEqual([], validate_steps(changed, template))
            self.assertEqual([], validate_steps(template, changed))
        changed = copy.deepcopy(template)
        changed[0][payload]['coachYarnNode'] = 'DifferentNode'
        self.assertTrue(validate_steps(changed, template))
        self.assertTrue(validate_steps(template, changed))

    def test_removed_step_transition_is_dropped_without_changing_question_or_answer(self):
        steps = canonical_steps(json.loads(CATALOG.read_text(encoding='utf-8'))['rooms'][0]['steps'])
        for value in (None, '', 'Unused legacy question transition.'):
            with self.subTest(value=value):
                legacy = copy.deepcopy(steps)
                for step in legacy:
                    step['transitionText'] = value
                self.assertEqual(steps, canonical_steps(legacy))
                self.assertEqual([], validate_steps(steps, legacy))
                self.assertTrue(validate_steps(legacy, steps), 'Removed step fields are no longer accepted in question JSON.')

    def test_explanation_boundary_counts_utf16_spaces_and_punctuation_without_trimming(self):
        self.assertEqual(150, EXPLANATION_MAX_LENGTH)
        self.assertEqual(EXPLANATION_MAX_LENGTH, EXPLANATION['maxLength'])
        self.assertIn('UTF-16', EXPLANATION['description'])
        for text in ('x' * EXPLANATION_MAX_LENGTH,
                     'x' * (EXPLANATION_MAX_LENGTH - 4) + '. \t!',
                     'x' * (EXPLANATION_MAX_LENGTH - 2) + '\U0001f600'):
            self.assertEqual(EXPLANATION_MAX_LENGTH, utf16_length(text))
            errors = []
            check_shape(text, EXPLANATION, 'Question 1.explanation', errors)
            self.assertEqual([], errors)
            # A trailing space is counted even though it would disappear after trim.
            errors = []
            check_shape(text + ' ', EXPLANATION, 'Question 1.explanation', errors)
            self.assertTrue(any('maximum 150 characters including spaces and punctuation' in error for error in errors))
        errors = []
        check_shape('x' * (EXPLANATION_MAX_LENGTH - 1) + '\U0001f600', EXPLANATION, 'Question 1.explanation', errors)
        self.assertTrue(errors, 'An astral character takes two UTF-16 units, matching Unity and HTML.')

    def test_ai_schema_keeps_every_object_strict(self):
        def inspect(value):
            if isinstance(value, list):
                for child in value:
                    inspect(child)
            elif isinstance(value, dict):
                if value.get('type') == 'object':
                    self.assertEqual(set(value['properties']), set(value['required']))
                    self.assertIs(value['additionalProperties'], False)
                for child in value.values():
                    inspect(child)
        inspect(question_schema(['example_task']))

    def test_explanation_limits_and_factual_language(self):
        for text in ('x' * EXPLANATION_MAX_LENGTH,
                     'Correct ordering supplies measurements before calculating commands.',
                     'Incorrect wiring reverses data flow because inputs need upstream outputs.'):
            errors = []
            check_shape(text, EXPLANATION, 'Question 1.explanation', errors)
            self.assertEqual([], errors)
        for text in ('x' * (EXPLANATION_MAX_LENGTH + 1), ' \t ', 'Correct.',
                     'You matched the sensor correctly.', 'Great job! The controller uses sensor measurements.',
                     '<b>The sensor measures temperature.</b>', 'The sensor\x00measures temperature.'):
            errors = []
            check_shape(text, EXPLANATION, 'Question 1.explanation', errors)
            self.assertTrue(errors, text)


class QuizTests(unittest.TestCase):
    def setUp(self):
        scratch = Path(__file__).with_name('quiz_data')
        scratch.mkdir(exist_ok=True)
        self.temp = tempfile.TemporaryDirectory(dir=scratch)
        self.environment = patch.dict(os.environ, {'QUIZ_ADMIN_PASSWORD_HASH': PASSWORD_HASH, 'QUIZ_SESSION_SECRET': 'x' * 48,
                                                   'QUIZ_COOKIE_SECURE': '1', 'OPENAI_API_KEY': 'test-not-a-real-key',
                                                   'QUIZ_MODEL': 'gpt-6.1-sol', 'QUIZ_REASONING_EFFORT': 'low',
                                                   'QUIZ_GENERATION_TIMEOUT_SECONDS': '600'})
        self.environment.start()
        self.calls = 0
        self.gate = threading.Event()
        self.gate.set()

        def generate(room, guidance):
            self.calls += 1
            self.gate.wait(4)
            if guidance == 'fail':
                raise ConnectionError('do not disclose upstream credentials')
            return copy.deepcopy(room['steps'])

        app = FastAPI()
        self.store = install_quiz(app, self.temp.name, generate)
        self.client = TestClient(app, base_url='https://testserver')
        self.client.__enter__()
        response = self.client.post('/admin/api/login', json={'username': 'admin', 'password': 'local-test-password'})
        self.assertEqual(200, response.status_code)
        self.csrf = {'x-csrf-token': response.json()['csrf']}

    def tearDown(self):
        self.gate.set()
        self.client.__exit__(None, None, None)
        self.environment.stop()
        self.temp.cleanup()

    def create(self, room='mechatronics'):
        response = self.client.post('/admin/api/packs', json={'roomId': room, 'title': 'Review set'}, headers=self.csrf)
        self.assertEqual(200, response.status_code)
        self.assertEqual([], response.json()['validationErrors'])
        return response.json()

    def publish(self, pack):
        response = self.client.post(f'/admin/api/packs/{pack["setId"]}/publish', json={'revision': pack['revision'], 'reviewed': True}, headers=self.csrf)
        self.assertEqual(200, response.status_code, response.text)
        return response.json()

    def next(self, pack, after=0, version=None):
        return self.client.get(f'/quiz/v1/rooms/{pack["roomId"]}/next', params={'after': after, 'schemaVersion': 3, 'curriculumVersion': version or pack['curriculumVersion']})

    def test_all_room_templates_and_contract_mutations(self):
        for room in self.store.rooms.values():
            self.assertEqual([], validate_steps(room['steps'], room['steps']))
            changed = copy.deepcopy(room['steps'])
            changed.pop()
            self.assertTrue(validate_steps(changed, room['steps']))

    def test_catalog_exposes_teaching_order_without_reordering_downloads(self):
        catalog = self.client.get('/admin/api/catalog').json()
        for room in catalog['rooms']:
            template = self.store.room(room['roomId'])
            expected_ids = [task_id(step) for step in template['steps']]
            self.assertEqual(template['teachingTaskIds'], room['teachingTaskIds'])
            self.assertCountEqual(expected_ids, room['teachingTaskIds'])
            self.assertEqual(len(expected_ids), len(set(room['teachingTaskIds'])))
            pack = self.publish(self.create(room['roomId']))
            self.assertEqual(expected_ids, [task_id(step) for step in self.next(pack).json()['steps']])
            self.assertEqual(template['curriculumVersion'], pack['curriculumVersion'])
        mechatronics = next(room for room in catalog['rooms'] if room['roomId'] == 'mechatronics')
        template_ids = [task_id(step) for step in self.store.room('mechatronics')['steps']]
        self.assertEqual([1, 2, 5, 6, 7, 3, 4, 8],
                         [template_ids.index(task_id) + 1 for task_id in mechatronics['teachingTaskIds'][:8]])

    def test_catalog_falls_back_to_contract_order_for_older_curriculum(self):
        for template in self.store.rooms.values():
            template.pop('teachingTaskIds', None)
        catalog = self.client.get('/admin/api/catalog').json()
        for room in catalog['rooms']:
            self.assertEqual([task_id(step) for step in self.store.room(room['roomId'])['steps']], room['teachingTaskIds'])

    def test_browser_numeric_round_trip_keeps_scores_valid(self):
        for room in self.store.rooms.values():
            browser_steps = json.loads(json.dumps(room['steps']), parse_float=lambda n: int(float(n)) if float(n).is_integer() else float(n))
            self.assertEqual([], validate_steps(browser_steps, room['steps']))
            changed = copy.deepcopy(room['steps'])
            for step in changed:
                if 'assemblyTask' in step:
                    step['assemblyTask']['requiredEdges'][0]['toModuleId'] = 'unknown'
            self.assertTrue(validate_steps(changed, room['steps']))

    def test_explanation_contract_is_required_bounded_plain_and_neutral(self):
        room = self.store.room('mechatronics')
        self.assertNotIn('explanation', CONTENT_SCHEMAS['multiple_choice']['properties'])
        for kind in ('sequence', 'hotspot', 'assembly'):
            schema = CONTENT_SCHEMAS[kind]
            self.assertIn('explanation', schema['required'])
            self.assertEqual(EXPLANATION_MAX_LENGTH, schema['properties']['explanation']['maxLength'])
            base = canonical_steps(room['steps'])
            index = next(i for i, step in enumerate(base) if step['type'] == kind)
            for value in (None, '', ' \n ', 42, 'x' * (EXPLANATION_MAX_LENGTH + 1), '<b>The sensor measures temperature.</b>',
                          'Correct. The sensor measures temperature.', 'Well done! The sensor measures temperature.',
                          'You confused the sensor and actuator.', 'Your answer is wrong. The sensor measures temperature.'):
                with self.subTest(kind=kind, value=value):
                    changed = copy.deepcopy(base)
                    changed[index][PAYLOADS[kind]]['explanation'] = value
                    self.assertTrue(any('explanation' in error for error in validate_steps(changed, room['steps'])))
            changed = copy.deepcopy(base)
            del changed[index][PAYLOADS[kind]]['explanation']
            self.assertTrue(any('explanation' in error for error in validate_steps(changed, room['steps'])))
            # Neutral factual uses of "correct" and "wrong" are not player outcome judgments.
            changed[index][PAYLOADS[kind]]['explanation'] = 'Correct sensor signals help the controller avoid the wrong direction.'
            self.assertEqual([], validate_steps(changed, room['steps']))

    def test_ai_explanations_are_validated_and_preserved_for_each_panel_type(self):
        source = self.store.room('iot')
        for kind in ('hotspot', 'sequence', 'assembly'):
            room = copy.deepcopy(source)
            room['steps'] = [next(step for step in room['steps'] if step['type'] == kind)]
            step = room['steps'][0]
            task = task_id(step)
            payload = {task: {'type': kind, PAYLOADS[kind]: content(step)}}
            explanation = payload[task][PAYLOADS[kind]]['explanation']
            with self.subTest(kind=kind), patch('openai.OpenAI') as factory:
                upstream = factory.return_value.__enter__.return_value.responses.create
                upstream.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))
                generated = generate_steps(room, '')
                self.assertEqual(explanation, generated[0][PAYLOADS[kind]]['explanation'])
                self.assertIn('after success and after three unsuccessful attempts', upstream.call_args.kwargs['instructions'])
                self.assertIn('key matching relationship', upstream.call_args.kwargs['instructions'])
                self.assertIn('one or two concise sentences and no more than 150 UTF-16 characters including spaces and punctuation',
                              upstream.call_args.kwargs['instructions'])
                self.assertIn('rewrite concisely instead of truncating', upstream.call_args.kwargs['instructions'])
                self.assertTrue(upstream.call_args.kwargs['text']['format']['strict'])
                for value in ('', 'Correct. This is the answer.', 'You forgot to connect the sensor.', 'x' * (EXPLANATION_MAX_LENGTH + 1)):
                    payload[task][PAYLOADS[kind]]['explanation'] = value
                    upstream.return_value.output_text = json.dumps(payload)
                    with self.assertRaisesRegex(ValueError, 'explanation'):
                        generate_steps(room, '')

    def test_structured_output_conversion_for_every_room(self):
        for room in self.store.rooms.values():
            examples = {s['type']: s for s in room['steps']}
            kinds = list(PAYLOADS)
            payload = {task_id(step): {'type': kinds[i % 4], PAYLOADS[kinds[i % 4]]: content(examples[kinds[i % 4]])}
                       for i, step in enumerate(room['steps'])}
            with patch('openai.OpenAI') as client_factory:
                client = client_factory.return_value.__enter__.return_value
                client.responses.create.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))
                generated = generate_steps(room, 'A new factory scenario')
                self.assertEqual([], validate_steps(generated, room['steps']))
                self.assertTrue(any(a['type'] != b['type'] for a, b in zip(generated, room['steps'])))
                self.assertEqual([task_id(s) for s in room['steps']], [task_id(s) for s in generated])
                arguments = client.responses.create.call_args.kwargs
                self.assertFalse(arguments['store'])
                self.assertEqual('gpt-6.1-sol', arguments['model'])
                self.assertEqual({'effort': 'low'}, arguments['reasoning'])
                self.assertEqual(24000, arguments['max_output_tokens'])
                client_factory.assert_called_with(timeout=600, max_retries=0)
                self.assertTrue(arguments['text']['format']['strict'])
                self.assertEqual(set(payload), set(arguments['text']['format']['schema']['required']))
                client.responses.create.return_value = SimpleNamespace(status='incomplete', output_text='')
                with self.assertRaises(ValueError):
                    generate_steps(room, '')

    def test_quiz_timeout_defaults_and_invalid_values_before_request_or_job(self):
        with patch.dict(os.environ):
            os.environ.pop('QUIZ_GENERATION_TIMEOUT_SECONDS')
            self.assertEqual(600, generation_timeout_seconds())
            for value in ('60', '900', '1800'):
                os.environ['QUIZ_GENERATION_TIMEOUT_SECONDS'] = value
                self.assertEqual(int(value), generation_timeout_seconds())
            for value in ('', 'bad', 'NaN', '600.5', '-1', '59', '1801'):
                with self.subTest(value=value), patch('openai.OpenAI') as factory:
                    os.environ['QUIZ_GENERATION_TIMEOUT_SECONDS'] = value
                    with self.assertRaisesRegex(ValueError, 'QUIZ_GENERATION_TIMEOUT_SECONDS'):
                        generate_steps(self.store.room('cps'), '')
                    factory.assert_not_called()
                    response = self.client.post('/admin/api/generate', json={'roomId': 'cps', 'title': 'Invalid timeout',
                        'requestId': 'invalid-timeout-request-1234'}, headers=self.csrf)
                    self.assertEqual(422, response.status_code)
                    self.assertEqual({}, self.store.state['jobs'])

    def test_generation_captures_timeout_and_tracks_one_request_without_retries(self):
        room = self.store.room('cps')
        payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)} for step in room['steps']}
        trace = {'requestId': 'req_stale'}
        with patch.dict(os.environ, {'QUIZ_GENERATION_TIMEOUT_SECONDS': '900'}), patch('openai.OpenAI') as factory:
            client = factory.return_value.__enter__.return_value
            client.responses.create.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload),
                                                                   _request_id='req_quiz_success_123')
            generated = generate_steps(room, '', timeout_seconds=600, diagnostics=trace)
            factory.assert_called_once_with(timeout=600, max_retries=0)
            client.responses.create.assert_called_once()
            self.assertEqual([], validate_steps(generated, room['steps']))
            self.assertEqual(600, trace['timeoutSeconds'])
            self.assertEqual('req_quiz_success_123', trace['requestId'])
            self.assertRegex(trace['clientRequestId'], r'^quiz-[a-f0-9]{32}$')
            self.assertEqual(trace['clientRequestId'], client.responses.create.call_args.kwargs['extra_headers']['X-Client-Request-Id'])

    def test_incomplete_response_keeps_request_id_for_diagnosis(self):
        trace = {}
        with patch('openai.OpenAI') as factory:
            factory.return_value.__enter__.return_value.responses.create.return_value = SimpleNamespace(
                status='incomplete', output_text='', _request_id='req_quiz_incomplete_123',
                incomplete_details=SimpleNamespace(reason='max_output_tokens'))
            with self.assertRaisesRegex(ValueError, 'incomplete or refused'):
                generate_steps(self.store.room('cps'), '', diagnostics=trace)
        self.assertEqual('req_quiz_incomplete_123', trace['requestId'])
        self.assertEqual('max_output_tokens', trace['incompleteReason'])
        self.assertEqual('incomplete', trace['responseStatus'])

    def test_model_defaults_rollback_and_explicit_reasoning(self):
        with patch.dict(os.environ):
            os.environ.pop('QUIZ_MODEL', None)
            os.environ.pop('QUIZ_REASONING_EFFORT', None)
            self.assertEqual({'model': 'gpt-6.1-sol', 'reasoning': {'effort': 'low'}}, generation_config())
            os.environ['QUIZ_MODEL'] = 'gpt-6-sol'
            self.assertEqual({'model': 'gpt-6-sol', 'reasoning': {'effort': 'none'}}, generation_config())
            os.environ['QUIZ_MODEL'] = 'gpt-6.1-sol'
            os.environ['QUIZ_REASONING_EFFORT'] = 'high'
            self.assertEqual({'model': 'gpt-6.1-sol', 'reasoning': {'effort': 'high'}}, generation_config())
            os.environ['QUIZ_MODEL'] = 'custom-model'
            os.environ.pop('QUIZ_REASONING_EFFORT')
            self.assertEqual({'model': 'custom-model'}, generation_config())

    def test_generation_prompt_uses_teaching_and_all_three_local_sets_for_every_room(self):
        for room in self.store.rooms.values():
            with self.subTest(room=room['roomId']), patch('openai.OpenAI') as factory:
                original = copy.deepcopy(room)
                payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)}
                           for step in room['steps']}
                upstream = factory.return_value.__enter__.return_value.responses.create
                upstream.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))
                generated = generate_steps(room, 'Use a different example within the taught scope.')
                prompt = json.loads(upstream.call_args.kwargs['input'])
                self.assertEqual({'teachingContent', 'tasks', 'adminGuidance'}, set(prompt))
                needed_nodes = {node for reference in room['generationReferences'].values()
                                for node in [item['node'] for item in reference['teaching']] + reference['priorTeachingNodes']}
                self.assertEqual({node: text for node, text in room['generationTeachingNodes'].items() if node in needed_nodes},
                                 prompt['teachingContent'])
                self.assertEqual(set(payload), set(prompt['tasks']))
                self.assertEqual('Use a different example within the taught scope.', prompt['adminGuidance'])
                for task, reference in room['generationReferences'].items():
                    expected = copy.deepcopy(reference)
                    expected['teaching'] = [{'node': item['node'], 'title': item['title']}
                                            for item in reference['teaching']]
                    self.assertEqual(expected, prompt['tasks'][task])
                    self.assertEqual([1, 2, 3], [item['setNumber'] for item in expected['localExamples']])
                    self.assertTrue(expected['teaching'])
                    for item in reference['teaching']:
                        self.assertEqual(item['text'], prompt['teachingContent'][item['node']])
                    for node in expected['priorTeachingNodes']:
                        self.assertTrue(prompt['teachingContent'][node].strip())
                self.assertEqual([], validate_steps(generated, room['steps']))
                self.assertEqual([task_id(step) for step in room['steps']], [task_id(step) for step in generated])
                self.assertEqual(question_schema(payload), upstream.call_args.kwargs['text']['format']['schema'])
                self.assertEqual(original, room)

    def test_generation_requires_complete_teaching_and_local_references_before_api_call(self):
        mutations = [
            ('missing task references', lambda room: room.pop('generationReferences')),
            ('missing task', lambda room: room['generationReferences'].pop(task_id(room['steps'][0]))),
            ('missing teaching content', lambda room: room.pop('generationTeachingNodes')),
            ('empty teaching content', lambda room: room.update(generationTeachingNodes={})),
            ('only two local sets', lambda room: room['generationReferences'][task_id(room['steps'][0])]['localExamples'].pop()),
            ('no task teaching', lambda room: room['generationReferences'][task_id(room['steps'][0])].update(teaching=[])),
        ]
        for name, mutate in mutations:
            with self.subTest(case=name), patch('openai.OpenAI') as factory:
                room = copy.deepcopy(self.store.room('iot'))
                mutate(room)
                with self.assertRaisesRegex(ValueError, 'Teaching references are incomplete'):
                    generate_steps(room, '')
                factory.assert_not_called()

    def test_generated_choice_feedback_preserves_contract_and_other_question_types(self):
        room = copy.deepcopy(self.store.room('iot'))
        room['steps'] = [next(s for s in room['steps'] if s['type'] == kind) for kind in PAYLOADS]
        original_room = copy.deepcopy(room)
        payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)} for step in room['steps']}
        choice = payload[task_id(room['steps'][0])]['choiceTask']
        option_ids = ['remote_buffer', 'fieldbus', 'edge_gateway', 'cloud_store']
        for index, option in enumerate(choice['options']):
            option.update(optionId=option_ids[index], feedback=f'Distractor-specific explanation {index}.')
        choice.update(correctOptionId='edge_gateway', correctFeedback='A local gateway can react without a cloud connection.',
                      wrongFeedback='Consider which device can continue operating offline.')
        choice['options'][2]['feedback'] = 'An unnecessary duplicate explanation on the correct option.'
        original_payload = copy.deepcopy(payload)
        expected = [bind_content(template, payload[task_id(template)]) for template in room['steps']]
        expected[0]['choiceTask']['correctFeedback'] = 'Correct. A local gateway can react without a cloud connection.'
        expected[0]['choiceTask']['options'][2]['feedback'] = 'correct option'
        with patch('openai.OpenAI') as factory:
            client = factory.return_value.__enter__.return_value
            client.responses.create.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))
            self.assertEqual(expected, generate_steps(room, 'An offline factory scenario'))
            arguments = client.responses.create.call_args.kwargs
            self.assertEqual(question_schema(payload), arguments['text']['format']['schema'])
            self.assertIn('correctFeedback must start with exactly "Correct. "', arguments['instructions'])
            self.assertIn('set it to exactly "correct option" (lowercase, no punctuation)', arguments['instructions'])
            self.assertIn('Do not write a separate feedback explanation for the correct option.', arguments['instructions'])
            self.assertIn('Still generate the full question-level correctFeedback explanation.', arguments['instructions'])
            self.assertIn('Do not refer to option letters or positions', arguments['instructions'])
            self.assertIn('Matching correctFeedback is not displayed', arguments['instructions'])
            self.assertNotIn('recentQuestions', json.loads(arguments['input']))
        self.assertEqual(original_payload, payload)
        self.assertEqual(original_room, room)

    def test_generated_choice_feedback_keeps_a_single_correctness_marker(self):
        room = copy.deepcopy(self.store.room('iot'))
        room['steps'] = [next(s for s in room['steps'] if s['type'] == 'multiple_choice')]
        task = task_id(room['steps'][0])
        payload = {task: {'type': 'multiple_choice', 'choiceTask': content(room['steps'][0])}}
        choice = payload[task]['choiceTask']
        correct = next(option for option in choice['options'] if option['optionId'] == choice['correctOptionId'])
        correct['feedback'] = 'correct option'
        explanation = 'The gateway handles local events without waiting for the network.'
        for feedback in ('Correct. ' + explanation, 'correct. ' + explanation, '  Correct.\n' + explanation + '  '):
            with self.subTest(feedback=feedback), patch('openai.OpenAI') as factory:
                choice['correctFeedback'] = feedback
                factory.return_value.__enter__.return_value.responses.create.return_value = SimpleNamespace(
                    status='completed', output_text=json.dumps(payload))
                result = generate_steps(room, '')[0]['choiceTask']
                self.assertEqual('Correct. ' + explanation, result['correctFeedback'])
                self.assertEqual(choice['options'], result['options'])

    def test_new_ai_correct_option_feedback_is_exact_marker_without_changing_wrong_feedback(self):
        room = copy.deepcopy(self.store.room('iot'))
        room['steps'] = [next(step for step in room['steps'] if step['type'] == 'multiple_choice')]
        task = task_id(room['steps'][0])
        payload = {task: {'type': 'multiple_choice', 'choiceTask': content(room['steps'][0])}}
        choice = payload[task]['choiceTask']
        explanation = 'Correct. The gateway evaluates local events without a round trip to the cloud.'
        choice['correctFeedback'] = explanation
        correct = next(option for option in choice['options'] if option['optionId'] == choice['correctOptionId'])
        wrong_before = copy.deepcopy([option for option in choice['options'] if option is not correct])
        for value in ('correct option', 'Correct answer.', 'CORRECT OPTION', '',
                      'The gateway can continue operating while the cloud connection is unavailable.'):
            with self.subTest(generated_feedback=value), patch('openai.OpenAI') as factory:
                correct['feedback'] = value
                factory.return_value.__enter__.return_value.responses.create.return_value = SimpleNamespace(
                    status='completed', output_text=json.dumps(payload))
                result = generate_steps(room, '')[0]['choiceTask']
                self.assertEqual('correct option', next(option['feedback'] for option in result['options']
                                 if option['optionId'] == result['correctOptionId']))
                self.assertEqual(explanation, result['correctFeedback'])
                self.assertEqual(wrong_before, [option for option in result['options']
                                 if option['optionId'] != result['correctOptionId']])
                self.assertEqual(value, correct['feedback'])

    def test_generated_choice_feedback_rejects_invalid_answers_or_empty_explanations(self):
        room = copy.deepcopy(self.store.room('iot'))
        room['steps'] = [next(s for s in room['steps'] if s['type'] == 'multiple_choice')]
        task = task_id(room['steps'][0])
        mutations = [
            ('unknown answer', lambda choice: choice.update(correctOptionId='unknown')),
            ('missing answer', lambda choice: choice.pop('correctOptionId')),
            ('invalid answer type', lambda choice: choice.update(correctOptionId=None)),
            ('missing explanation', lambda choice: choice.pop('correctFeedback')),
            ('empty explanation', lambda choice: choice.update(correctFeedback='  ')),
            ('marker without explanation', lambda choice: choice.update(correctFeedback='Correct.')),
            ('overlong after prefix', lambda choice: choice.update(correctFeedback='x' * 1500)),
            ('invalid option feedback', lambda choice: next(option for option in choice['options']
                if option['optionId'] == choice['correctOptionId']).update(feedback=None)),
        ]
        for name, mutate in mutations:
            with self.subTest(case=name), patch('openai.OpenAI') as factory:
                payload = {task: {'type': 'multiple_choice', 'choiceTask': content(room['steps'][0])}}
                mutate(payload[task]['choiceTask'])
                factory.return_value.__enter__.return_value.responses.create.return_value = SimpleNamespace(
                    status='completed', output_text=json.dumps(payload))
                with self.assertRaisesRegex(ValueError, 'Generated set failed validation'):
                    generate_steps(room, '')

    def test_feedback_policy_does_not_rewrite_saved_or_published_questions(self):
        pack = self.create('iot')
        choice = next(s['choiceTask'] for s in pack['steps'] if s['type'] == 'multiple_choice')
        choice['correctFeedback'] = 'An existing explanation without a correctness prefix.'
        correct = next(option for option in choice['options'] if option['optionId'] == choice['correctOptionId'])
        correct['feedback'] = 'An existing correct-option explanation retained for compatibility.'
        saved = self.client.put('/admin/api/packs/' + pack['setId'],
                                json={'revision': pack['revision'], 'title': pack['title'], 'steps': pack['steps']},
                                headers=self.csrf)
        self.assertEqual(200, saved.status_code)
        published = self.publish(saved.json())
        self.assertEqual(pack['steps'], published['steps'])
        self.assertEqual(pack['steps'], self.next(published).json()['steps'])
        restored = QuizStore(self.temp.name, CATALOG)
        self.assertEqual(pack['steps'], restored.get(pack['setId'])['steps'])

    def test_rollback_uses_previous_model_and_non_reasoning_request(self):
        room = self.store.room('iot')
        payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)} for step in room['steps']}
        with patch.dict(os.environ, {'QUIZ_MODEL': 'gpt-6-sol', 'QUIZ_REASONING_EFFORT': 'none'}), patch('openai.OpenAI') as factory:
            client = factory.return_value.__enter__.return_value
            client.responses.create.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))
            self.assertEqual([], validate_steps(generate_steps(room, ''), room['steps']))
            self.assertEqual('gpt-6-sol', client.responses.create.call_args.kwargs['model'])
            self.assertEqual({'effort': 'none'}, client.responses.create.call_args.kwargs['reasoning'])

    def test_unsupported_61_reasoning_is_rejected_before_api_or_job(self):
        room = self.store.room('iot')
        for effort in ('none', 'minimal', '', 'unsupported'):
            with self.subTest(effort=effort), patch.dict(os.environ, {'QUIZ_REASONING_EFFORT': effort}), patch('openai.OpenAI') as factory:
                with self.assertRaisesRegex(ValueError, 'QUIZ_REASONING_EFFORT'):
                    generate_steps(room, '')
                factory.assert_not_called()
                response = self.client.post('/admin/api/generate', json={'roomId': 'iot', 'title': 'Invalid effort',
                                                                          'requestId': 'invalid-effort-request-1234'}, headers=self.csrf)
                self.assertEqual(422, response.status_code)
                self.assertIn('QUIZ_REASONING_EFFORT', response.json()['detail'])
                self.assertEqual({}, self.store.state['jobs'])
                self.assertEqual(0, self.calls)

    def test_catalog_and_generation_provenance_use_captured_model(self):
        catalog = self.client.get('/admin/api/catalog').json()
        self.assertEqual('gpt-6.1-sol', catalog['model'])
        self.assertEqual('low', catalog['reasoningEffort'])
        self.gate.clear()
        response = self.client.post('/admin/api/generate', json={'roomId': 'iot', 'title': 'Captured configuration',
                                                                 'requestId': 'captured-model-request-1234'}, headers=self.csrf)
        self.assertEqual('gpt-6.1-sol', response.json()['model'])
        self.assertEqual('low', response.json()['reasoningEffort'])
        with patch.dict(os.environ, {'QUIZ_MODEL': 'gpt-6-sol', 'QUIZ_REASONING_EFFORT': 'none'}):
            self.gate.set()
            job = self.wait_job()[0]
            pack = self.client.get('/admin/api/packs/' + job['setId']).json()
            self.assertEqual('ai:gpt-6.1-sol', pack['source'])
            self.assertEqual('gpt-6.1-sol', job['model'])
            self.assertEqual('low', job['reasoningEffort'])

    def test_every_slot_accepts_every_supported_type_and_preserves_bindings(self):
        for room in self.store.rooms.values():
            examples = {s['type']: s for s in room['steps']}
            for kind, example in examples.items():
                steps = [bind_content(template, {'type': kind, PAYLOADS[kind]: content(example)}) for template in room['steps']]
                self.assertEqual([], validate_steps(steps, room['steps']), (room['roomId'], kind))
                changed = copy.deepcopy(steps)
                changed[0][PAYLOADS[kind]]['taskId'] = 'other-task'
                self.assertTrue(validate_steps(changed, room['steps']))
                changed = copy.deepcopy(steps)
                changed[0][PAYLOADS[kind]]['coachYarnNode'] = 'Unexpected_Node'
                self.assertTrue(validate_steps(changed, room['steps']))

    def test_dynamic_content_rejects_broken_references_and_impossible_answers(self):
        room = self.store.room('mechatronics')
        base = canonical_steps(room['steps'])
        def bad(kind, change):
            steps = copy.deepcopy(base)
            change(next(s[PAYLOADS[kind]] for s in steps if s['type'] == kind))
            self.assertTrue(validate_steps(steps, room['steps']))
        bad('multiple_choice', lambda p: p['options'].pop())
        bad('multiple_choice', lambda p: p['options'][1].update(optionId=p['options'][0]['optionId']))
        bad('multiple_choice', lambda p: p.update(question='<b>Unsafe markup</b>'))
        bad('sequence', lambda p: p['cards'][1].update(correctIndex=p['cards'][0]['correctIndex']))
        bad('sequence', lambda p: p['cards'][1].update(cardId=p['cards'][0]['cardId']))
        bad('hotspot', lambda p: p['dataFunctions'][0].update(spritePath='unexpected-resource'))
        bad('hotspot', lambda p: p['systemFunctions'][0].update(correctDataFunctionId='missing'))
        bad('assembly', lambda p: p['requiredEdges'][0].update(fromPortId='missing'))
        bad('assembly', lambda p: p['forbiddenEdges'].append(copy.deepcopy(p['requiredEdges'][0])))
        bad('assembly', lambda p: p['forbiddenEdges'].append({**p['requiredEdges'][0], 'fromPortId': ''}))
        bad('assembly', lambda p: p['modules'][0].update(moduleId=p['modules'][1]['moduleId']))
        bad('assembly', lambda p: [m.update(isRequired=False) for m in p['modules']])
        for malformed in (None, {}, [None] * len(base), [{'type': []}] * len(base)):
            self.assertTrue(validate_steps(malformed, room['steps']))

    def test_changed_type_can_be_edited_published_downloaded_and_reloaded(self):
        pack = self.create()
        original = copy.deepcopy(pack['steps'][0])
        choice = next(s for s in pack['steps'] if s['type'] == 'multiple_choice')
        pack['steps'][0] = bind_content(original, {'type': 'multiple_choice', 'choiceTask': content(choice)})
        url = '/admin/api/packs/' + pack['setId']
        edited = self.client.put(url, json={'revision': pack['revision'], 'title': 'Mixed types', 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertEqual([], edited['validationErrors'])
        published = self.publish(edited)
        downloaded = self.next(published).json()
        self.assertEqual(3, downloaded['schemaVersion'])
        self.assertEqual('multiple_choice', downloaded['steps'][0]['type'])
        self.assertEqual(task_id(original), task_id(downloaded['steps'][0]))
        restored = QuizStore(self.temp.name, CATALOG)
        self.assertEqual(downloaded, restored.next_pack(pack['roomId'], pack['curriculumVersion'], 0))

    def test_schema_three_downloads_exclude_legacy_sets_and_reject_old_clients(self):
        legacy = self.create()
        legacy = self.publish(legacy)
        with self.store.lock:
            self.store.get(legacy['setId'])['schemaVersion'] = 2
            self.store.save()
        modern = self.publish(self.create())
        path = f'/quiz/v1/rooms/{legacy["roomId"]}/next'
        params = {'curriculumVersion': legacy['curriculumVersion']}
        self.assertEqual(modern['setId'], self.client.get(path, params=params).json()['setId'])
        for version in (1, 2, 4):
            self.assertEqual(422, self.client.get(path, params={**params, 'schemaVersion': version}).status_code)
        self.assertEqual(modern['setId'], self.next(modern).json()['setId'])
        self.assertEqual(modern['setId'], self.next(modern, legacy['publishSequence']).json()['setId'])
        self.assertTrue(self.store.errors(self.store.get(legacy['setId'])))
        clone = self.client.post('/admin/api/packs/' + legacy['setId'] + '/clone', headers=self.csrf).json()
        self.assertEqual(3, clone['schemaVersion'])
        self.assertEqual([], clone['validationErrors'])

    def test_explanation_edit_round_trip_and_publication_require_valid_text(self):
        pack = self.create()
        step = next(step for step in pack['steps'] if step['type'] == 'sequence')
        step['sequenceTask']['explanation'] = ''
        url = '/admin/api/packs/' + pack['setId']
        edited = self.client.put(url, json={'revision': pack['revision'], 'title': pack['title'], 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertTrue(any('explanation' in error for error in edited['validationErrors']))
        rejected = self.client.post(url + '/publish', json={'revision': edited['revision'], 'reviewed': True}, headers=self.csrf)
        self.assertEqual(422, rejected.status_code)
        explanation = 'Measurements precede commands because control depends on the measured state.'
        step['sequenceTask']['explanation'] = explanation
        edited = self.client.put(url, json={'revision': edited['revision'], 'title': pack['title'], 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertEqual([], edited['validationErrors'])
        published = self.publish(edited)
        downloaded = self.next(published).json()
        self.assertEqual(3, downloaded['schemaVersion'])
        self.assertEqual(pack['steps'], downloaded['steps'])
        self.assertEqual(1, downloaded['publishSequence'])

    def test_oversized_explanation_draft_is_preserved_with_errors_and_cannot_publish(self):
        pack = self.create()
        step = next(step for step in pack['steps'] if step['type'] == 'sequence')
        text = 'x' * (EXPLANATION_MAX_LENGTH - 1) + '\U0001f600'
        step['sequenceTask']['explanation'] = text
        url = '/admin/api/packs/' + pack['setId']
        saved = self.client.put(url, json={'revision': pack['revision'], 'title': pack['title'], 'steps': pack['steps']}, headers=self.csrf)
        self.assertEqual(200, saved.status_code)
        edited = saved.json()
        self.assertEqual(text, next(s for s in edited['steps'] if s['type'] == 'sequence')['sequenceTask']['explanation'])
        self.assertTrue(any('maximum 150 characters including spaces and punctuation' in error for error in edited['validationErrors']))
        self.assertEqual(422, self.client.post(url + '/publish', json={'revision': edited['revision'], 'reviewed': True}, headers=self.csrf).status_code)
        # Revising to exactly the limit enables publication without changing the text.
        text = 'x' * (EXPLANATION_MAX_LENGTH - 2) + '\U0001f600'
        step['sequenceTask']['explanation'] = text
        edited = self.client.put(url, json={'revision': edited['revision'], 'title': pack['title'], 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertEqual([], edited['validationErrors'])
        downloaded = self.next(self.publish(edited)).json()
        self.assertEqual(text, next(s for s in downloaded['steps'] if s['type'] == 'sequence')['sequenceTask']['explanation'])

    def test_explanation_upgrade_blocks_admin_writes_before_reading_bodies(self):
        pack = self.publish(self.create())
        url = '/admin/api/packs/' + pack['setId']
        before = copy.deepcopy(self.store.state)
        marker_root = Path(self.temp.name)
        marker = marker_root / '.quiz-explanation-upgrade'
        marker.write_text('upgrading', encoding='utf-8')
        with patch('quiz_api.HERE', marker_root):
            writes = (
                ('POST', '/admin/api/packs', {'roomId': 'iot', 'title': 'Blocked create'}),
                ('PUT', url, {'revision': pack['revision'], 'title': 'Blocked edit', 'steps': pack['steps']}),
                ('POST', '/admin/api/generate', {'roomId': 'iot', 'title': 'Blocked generation', 'requestId': 'blocked-generation-1234'}),
                ('DELETE', url, {'revision': pack['revision']}),
                ('POST', url + '/withdraw', {'revision': pack['revision']}),
                ('POST', '/admin/api/login', {'username': 'admin', 'password': 'local-test-password'}),
            )
            for method, path, body in writes:
                with self.subTest(method=method, path=path):
                    response = self.client.request(method, path, json=body, headers=self.csrf)
                    self.assertEqual(503, response.status_code)
                    self.assertEqual('30', response.headers['retry-after'])
            # Oversized/invalid data normally produces 413/422. Maintenance wins before body handling.
            response = self.client.post('/admin/api/packs', content=b'x' * (1024 * 1024 + 1), headers=self.csrf)
            self.assertEqual(503, response.status_code)
            self.assertEqual(200, self.client.get('/admin/api/catalog').status_code)
            self.assertEqual(200, self.client.get(url).status_code)
            self.assertEqual(200, self.next(pack).status_code)
            self.assertEqual(before, self.store.state)
            self.assertEqual(0, self.calls)
            marker.unlink()
            self.create('iot')

    def test_draft_is_private_publish_cursor_and_withdrawal(self):
        pack = self.create()
        self.assertEqual(204, self.next(pack).status_code)
        pack = self.publish(pack)
        public = self.next(pack)
        self.assertEqual(200, public.status_code)
        self.assertNotIn('source', public.json())
        self.assertEqual('*', public.headers['access-control-allow-origin'])
        self.assertEqual(204, self.next(pack, pack['publishSequence']).status_code)
        self.assertEqual(204, self.next(pack, version='obsolete').status_code)
        self.assertEqual(200, self.client.post(f'/admin/api/packs/{pack["setId"]}/withdraw', json={'revision': pack['revision']}, headers=self.csrf).status_code)
        self.assertEqual(204, self.next(pack).status_code)
        self.assertEqual(0, self.calls)

    def test_publication_order_is_not_draft_creation_order(self):
        first, second = self.create(), self.create()
        second = self.publish(second)
        first = self.publish(first)
        self.assertEqual(second['setId'], self.next(first).json()['setId'])
        self.assertEqual(first['setId'], self.next(first, second['publishSequence']).json()['setId'])

    def test_verified_room_alias_download_preserves_published_set_and_cursor(self):
        pack = self.publish(self.create())
        alias = 'a' * 64
        self.store.room(pack['roomId'])['compatibleVersions'] = [alias]
        before = copy.deepcopy(self.store.state)
        downloaded = self.next(pack, version=alias)
        self.assertEqual(200, downloaded.status_code)
        self.assertEqual(alias, downloaded.json()['curriculumVersion'])
        self.assertEqual(pack['setId'], downloaded.json()['setId'])
        self.assertEqual(pack['steps'], downloaded.json()['steps'])
        self.assertEqual(pack['publishSequence'], downloaded.json()['publishSequence'])
        self.assertEqual(before, self.store.state)
        self.assertEqual(204, self.next(pack, after=pack['publishSequence'], version=alias).status_code)
        self.assertEqual(0, self.calls)

    def test_compatibility_aliases_are_explicit_room_scoped_and_not_content_hashes(self):
        pack = self.publish(self.create())
        other = self.publish(self.create('iot'))
        alias, content_version = 'a' * 64, 'b' * 64
        self.store.room(pack['roomId'])['compatibleVersions'] = [alias]
        self.store.room(pack['roomId'])['contentVersion'] = content_version
        self.assertEqual(204, self.next(other, version=alias).status_code)
        self.assertEqual(204, self.next(pack, version=content_version).status_code)
        self.assertEqual(204, self.next(pack, version='c' * 64).status_code)
        # Reject malformed alias configuration rather than treating a string as a list.
        self.store.room(pack['roomId'])['compatibleVersions'] = alias
        self.assertEqual(204, self.next(pack, version=alias).status_code)

    def test_content_refresh_keeps_publication_but_new_contract_blocks_old_packs(self):
        pack = self.publish(self.create())
        room = self.store.room(pack['roomId'])
        room['contentVersion'] = 'new-content'
        self.assertEqual(200, self.next(pack).status_code)
        room['curriculumVersion'] = 'd' * 64
        room['compatibleVersions'] = []
        self.assertEqual(204, self.next(pack).status_code)
        self.assertEqual(204, self.next(pack, version=room['curriculumVersion']).status_code)
        self.assertEqual('published', self.store.get(pack['setId'])['status'])

    def test_edit_conflicts_published_immutable_clone_editable(self):
        pack = self.create()
        body = {'revision': pack['revision'], 'title': 'Changed', 'steps': pack['steps']}
        url = f'/admin/api/packs/{pack["setId"]}'
        edited = self.client.put(url, json=body, headers=self.csrf).json()
        self.assertEqual(409, self.client.put(url, json=body, headers=self.csrf).status_code)
        published = self.publish(edited)
        body['revision'] = published['revision']
        self.assertEqual(409, self.client.put(url, json=body, headers=self.csrf).status_code)
        clone = self.client.post(url + '/clone', json={}, headers=self.csrf).json()
        self.assertEqual('draft', clone['status'])
        self.assertNotEqual(clone['setId'], pack['setId'])

    def test_invalid_draft_can_be_saved_but_not_published(self):
        pack = self.create()
        choice = next(s['choiceTask'] for s in pack['steps'] if 'choiceTask' in s)
        choice['correctOptionId'] = 'unknown'
        url = f'/admin/api/packs/{pack["setId"]}'
        edited = self.client.put(url, json={'revision': 1, 'title': pack['title'], 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertTrue(edited['validationErrors'])
        self.assertEqual(422, self.client.post(url + '/publish', json={'revision': edited['revision'], 'reviewed': True}, headers=self.csrf).status_code)

    def test_review_auth_csrf_and_cross_origin(self):
        pack = self.create()
        self.assertEqual(422, self.client.post(f'/admin/api/packs/{pack["setId"]}/publish', json={'revision': 1}, headers=self.csrf).status_code)
        self.assertEqual(403, self.client.post('/admin/api/packs', json={'roomId': 'iot', 'title': 'x'}).status_code)
        self.assertEqual(403, self.client.post('/admin/api/packs', json={'roomId': 'iot', 'title': 'x'}, headers={**self.csrf, 'origin': 'https://other.example'}).status_code)
        self.client.cookies.clear()
        self.assertEqual(401, self.client.get('/admin/api/packs').status_code)
        self.assertEqual(200, self.client.get('/admin/questions').status_code)

    def test_body_size_limit(self):
        self.assertEqual(413, self.client.post('/admin/api/packs', content=b'x' * (1024 * 1024 + 1), headers=self.csrf).status_code)

    def test_generation_is_manual_idempotent_and_one_at_a_time(self):
        self.gate.clear()
        body = {'roomId': 'iot', 'title': 'AI draft', 'requestId': 'test-request-123456'}
        first = self.client.post('/admin/api/generate', json=body, headers=self.csrf)
        self.assertEqual(202, first.status_code)
        self.assertEqual(202, self.client.post('/admin/api/generate', json=body, headers=self.csrf).status_code)
        body['requestId'] = 'test-request-654321'
        self.assertEqual(409, self.client.post('/admin/api/generate', json=body, headers=self.csrf).status_code)
        self.gate.set()
        jobs = self.wait_job()
        self.assertEqual('completed', jobs[0]['status'])
        self.assertEqual(1, self.calls)
        pack = self.client.get('/admin/api/packs/' + jobs[0]['setId']).json()
        self.assertEqual('draft', pack['status'])
        self.assertEqual(204, self.next(pack).status_code)

    def test_generation_prompt_is_independent_of_published_and_draft_ai_history(self):
        app = FastAPI()
        store = install_quiz(app, Path(self.temp.name) / 'real-generator')
        room = store.room('iot')
        payload = {task_id(step): {'type': step['type'], PAYLOADS[step['type']]: content(step)}
                   for step in room['steps']}
        history_markers = ['HISTORICAL_PUBLISHED_AI_QUESTION', 'HISTORICAL_DRAFT_AI_QUESTION']
        with TestClient(app, base_url='https://testserver') as client, patch('openai.OpenAI') as factory:
            response = client.post('/admin/api/login', json={'username': 'admin', 'password': 'local-test-password'})
            self.assertEqual(200, response.status_code)
            csrf = {'x-csrf-token': response.json()['csrf']}
            upstream = factory.return_value.__enter__.return_value.responses.create
            upstream.return_value = SimpleNamespace(status='completed', output_text=json.dumps(payload))

            def generate(request_id):
                response = client.post('/admin/api/generate', json={'roomId': 'iot', 'title': 'Stable teaching references',
                    'guidance': 'Use an offline factory scenario.', 'requestId': request_id}, headers=csrf)
                self.assertEqual(202, response.status_code, response.text)
                for _ in range(100):
                    jobs = client.get('/admin/api/jobs').json()
                    job = next(job for job in jobs if job['jobId'] == request_id)
                    if job['status'] != 'running':
                        self.assertEqual('completed', job['status'], job)
                        return json.loads(upstream.call_args.kwargs['input'])
                    time.sleep(.01)
                self.fail('Generation did not finish')

            without_history = generate('no-history-generation-1234')
            with store.lock:
                for index, marker in enumerate(history_markers):
                    steps = copy.deepcopy(room['steps'])
                    next(step['choiceTask'] for step in steps if step['type'] == 'multiple_choice')['question'] = marker
                    pack = store.create('iot', marker, steps, 'ai:gpt-6.1-sol')
                    if index == 0:
                        store.mutate(pack['setId'], pack['revision'], 'publish')
            with_history = generate('with-history-generation-1234')
            self.assertEqual(2, upstream.call_count)
            self.assertEqual(without_history, with_history)
            self.assertNotIn('recentQuestions', with_history)
            for marker in history_markers:
                self.assertNotIn(marker, json.dumps(with_history))

    def wait_job(self):
        for _ in range(100):
            jobs = self.client.get('/admin/api/jobs').json()
            if jobs and jobs[0]['status'] != 'running':
                return jobs
            time.sleep(.01)
        self.fail('Generation did not finish')

    def test_ai_failure_is_safe_and_does_not_break_published_sets(self):
        pack = self.publish(self.create())
        response = self.client.post('/admin/api/generate', json={'roomId': 'iot', 'title': 'Failed', 'guidance': 'fail', 'requestId': 'failed-request-1234'}, headers=self.csrf)
        self.assertEqual(202, response.status_code)
        job = self.wait_job()[0]
        self.assertEqual('failed', job['status'])
        self.assertNotIn('credentials', job['error'])
        self.assertEqual(200, self.next(pack).status_code)

    def test_restart_keeps_library_and_does_not_retry_jobs(self):
        pack = self.publish(self.create())
        with self.store.lock:
            self.store.state['jobs']['interrupted'] = {'status': 'running'}
            self.store.save()
        restored = QuizStore(self.temp.name, CATALOG)
        self.assertEqual(pack['setId'], restored.next_pack(pack['roomId'], pack['curriculumVersion'], 0)['setId'])
        self.assertEqual('failed', restored.state['jobs']['interrupted']['status'])
        self.assertEqual(0, self.calls)

    def test_delete_draft_and_withdrawn_sets(self):
        for status in ('draft', 'withdrawn'):
            with self.subTest(status=status):
                pack = self.create()
                if status == 'withdrawn':
                    pack = self.publish(pack)
                    pack = self.client.post(f'/admin/api/packs/{pack["setId"]}/withdraw',
                                            json={'revision': pack['revision']}, headers=self.csrf).json()
                url = '/admin/api/packs/' + pack['setId']
                response = self.client.request('DELETE', url, json={'revision': pack['revision']}, headers=self.csrf)
                self.assertEqual(200, response.status_code)
                self.assertTrue(response.json()['ok'])
                self.assertEqual(404, self.client.get(url).status_code)
                self.assertEqual(404, self.client.get(url + '/export').status_code)
                self.assertEqual(404, self.client.post(url + '/clone', headers=self.csrf).status_code)
                self.assertNotIn(pack['setId'], [p['setId'] for p in self.client.get('/admin/api/packs').json()])
                self.assertEqual(404, self.client.request('DELETE', url, json={'revision': pack['revision']}, headers=self.csrf).status_code)

    def test_delete_published_set_preserves_cursors_and_saved_round_payload(self):
        pack = self.publish(self.create())
        saved_round = self.next(pack).json()
        self.assertEqual(200, self.client.request('DELETE', '/admin/api/packs/' + pack['setId'],
                                                json={'revision': pack['revision']}, headers=self.csrf).status_code)
        self.assertEqual(204, self.next(pack).status_code)
        restored = QuizStore(self.temp.name, CATALOG)
        self.assertNotIn(pack['setId'], restored.state['packs'])
        self.assertEqual(pack['publishSequence'], restored.state['sequences'][pack['roomId']])
        later = self.publish(self.create())
        self.assertGreater(later['publishSequence'], saved_round['publishSequence'])
        self.assertEqual(later['setId'], self.next(later, saved_round['publishSequence']).json()['setId'])
        self.assertEqual(pack['steps'], saved_round['steps'])

    def test_delete_requires_auth_csrf_same_origin_and_current_revision(self):
        pack = self.create()
        url = '/admin/api/packs/' + pack['setId']
        body = {'revision': pack['revision']}
        self.assertEqual(403, self.client.request('DELETE', url, json=body).status_code)
        self.assertEqual(403, self.client.request('DELETE', url, json=body, headers={**self.csrf, 'origin': 'https://other.example'}).status_code)
        edited = self.client.put(url, json={**body, 'title': 'Updated set', 'steps': pack['steps']}, headers=self.csrf).json()
        self.assertEqual(409, self.client.request('DELETE', url, json=body, headers=self.csrf).status_code)
        self.client.cookies.clear()
        self.assertEqual(401, self.client.request('DELETE', url, json={'revision': edited['revision']}, headers=self.csrf).status_code)
        self.assertEqual('Updated set', self.store.get(pack['setId'])['title'])

    def test_delete_generated_set_keeps_request_idempotency_without_broken_link(self):
        body = {'roomId': 'iot', 'title': 'Disposable draft', 'requestId': 'delete-test-request-1234'}
        self.client.post('/admin/api/generate', json=body, headers=self.csrf)
        job = self.wait_job()[0]
        pack = self.client.get('/admin/api/packs/' + job['setId']).json()
        self.assertEqual(200, self.client.request('DELETE', '/admin/api/packs/' + pack['setId'],
                                                json={'revision': pack['revision']}, headers=self.csrf).status_code)
        retry = self.client.post('/admin/api/generate', json=body, headers=self.csrf)
        self.assertEqual(202, retry.status_code)
        self.assertEqual('completed', retry.json()['status'])
        self.assertTrue(retry.json()['setDeleted'])
        self.assertNotIn('setId', self.client.get('/admin/api/jobs').json()[0])
        self.assertEqual(1, self.calls)
        self.assertEqual([], self.client.get('/admin/api/packs').json())

    def test_delete_disk_failure_restores_pack_jobs_and_counters(self):
        pack = self.publish(self.create())
        with self.store.lock:
            self.store.state['jobs']['retained-request'] = {'status': 'completed', 'setId': pack['setId']}
            self.store.save()
        original = copy.deepcopy(self.store.state)
        with patch.object(self.store, 'save', side_effect=OSError('disk full')):
            with self.assertRaises(OSError):
                self.store.delete(pack['setId'], pack['revision'])
        self.assertEqual(original, self.store.state)
        self.assertEqual(original, QuizStore(self.temp.name, CATALOG).state)
        self.assertEqual(200, self.next(pack).status_code)

    def test_atomic_publish_failure_does_not_expose_pack(self):
        pack = self.create()
        with patch.object(self.store, 'save', side_effect=OSError('disk full')):
            with self.assertRaises(OSError):
                self.store.mutate(pack['setId'], 1, 'publish')
        self.assertIsNone(self.store.next_pack(pack['roomId'], pack['curriculumVersion'], 0))
        self.assertEqual('draft', self.store.get(pack['setId'])['status'])


if __name__ == '__main__':
    unittest.main()
