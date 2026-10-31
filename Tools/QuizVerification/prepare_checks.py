"""Prepare a tiny isolated Unity project to exercise the real Unity serializer and save code."""
import json
import shutil
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
target = root / 'Temp/QuizVerification/UnityChecks'
for directory in ('Assets/Editor', 'Assets/Resources/Training', 'ProjectSettings', 'Packages'):
    (target / directory).mkdir(parents=True, exist_ok=True)
for source in (
    'Data/TrainingData.cs', 'Data/RemoteQuizClient.cs', 'Data/TrainingAtomicFile.cs',
    'Session/ConceptRoomSessionPersistence.cs', 'Results/ConceptRoomResultsPersistence.cs',
):
    shutil.copy2(root / 'Assets/Scripts/Training/ConceptLearning' / source, target / 'Assets/Editor' / Path(source).name)
shutil.copy2(Path(__file__).with_name('RunChecks.cs'), target / 'Assets/Editor/RunChecks.cs')
for name in ('training.json', 'RemoteQuizSettings.json'):
    shutil.copy2(root / 'Assets/Resources/Training' / name, target / 'Assets/Resources/Training' / name)
# Exercise Unity's actual request path without contacting the production backend.
settings_path = target / 'Assets/Resources/Training/RemoteQuizSettings.json'
settings = json.loads(settings_path.read_text(encoding='utf-8-sig'))
settings['baseUrl'] = 'https://127.0.0.1:1'
settings_path.write_text(json.dumps(settings), encoding='utf-8')
shutil.copy2(root / 'Tools/TTSBackendPython/quiz_curriculum.json', target / 'quiz_curriculum.json')
sys.path.insert(0, str(root / 'Tools/TTSBackendPython'))
from quiz_contract import PAYLOADS, bind_content, content, validate_steps
catalog = json.loads((target / 'quiz_curriculum.json').read_text(encoding='utf-8'))
fixtures = []
for room in catalog['rooms']:
    examples = {s['type']: s for s in room['steps']}
    for kind, example in examples.items():
        steps = [bind_content(s, {'type': kind, PAYLOADS[kind]: content(example)}) for s in room['steps']]
        assert not validate_steps(steps, room['steps'])
        fixtures.append({'schemaVersion': 3, 'setId': 'flexible-' + room['roomId'] + '-' + kind,
                         'roomId': room['roomId'], 'curriculumVersion': room['curriculumVersion'],
                         'publishSequence': 10, 'steps': steps})
(target / 'flexible-packs.json').write_text(json.dumps({'rooms': fixtures}), encoding='utf-8')
shutil.copy2(root / 'ProjectSettings/ProjectVersion.txt', target / 'ProjectSettings/ProjectVersion.txt')
(target / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {'com.unity.modules.jsonserialize': '1.0.0', 'com.unity.modules.unitywebrequest': '1.0.0'}}), encoding='utf-8')
print(target)
