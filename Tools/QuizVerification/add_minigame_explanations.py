"""Read-only validation of current local mini-game explanations.

The original one-time insertion has finished. --write is deliberately retired:
replaying its old authored text would undo subsequent question-editor changes.
Edit training.json explicitly and export the course after reviewing changes.
"""
import argparse
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'Tools/TTSBackendPython'))
from quiz_contract import EXPLANATION, check_shape, utf16_length


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write', action='store_true', help='Retired; no files will be overwritten.')
    args = parser.parse_args()
    if args.write:
        parser.error('--write is retired. Edit current explanations explicitly; this tool only validates them.')
    data = json.loads((ROOT / 'Assets/Resources/Training/training.json').read_text(encoding='utf-8-sig'))
    explanations = []

    def visit(value, path='training'):
        if isinstance(value, dict):
            if 'explanation' in value:
                errors = []
                check_shape(value['explanation'], EXPLANATION, path + '.explanation', errors)
                if errors:
                    raise ValueError('; '.join(errors))
                explanations.append(value['explanation'])
            for key, child in value.items():
                visit(child, path + '.' + key)
        elif isinstance(value, list):
            for index, child in enumerate(value):
                visit(child, f'{path}[{index}]')

    visit(data)
    print(json.dumps({'task_instances': len(explanations), 'max_explanation_length': max(map(utf16_length, explanations)),
                      'mode': 'read-only; existing questions and authored text preserved'}, indent=2))


if __name__ == '__main__':
    main()
