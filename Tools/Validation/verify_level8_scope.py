"""Check that the visual upgrade only changes the Level 8 panel and its presentation bindings."""
import json
import re
from pathlib import Path
from verify_level67_scope import parse, panel_ids

ROOT = Path(__file__).resolve().parents[2]
BACKUP = ROOT / 'LocalBackups/Level8VisualUpgrade_20261006'


def verify():
    before = parse(BACKUP / 'FunctionModelingRoom.unity')
    after = parse(ROOT / 'Assets/Scenes/FunctionModelingRoom.unity')
    allowed = panel_ids(before, 'FunctionModelingPanel') | panel_ids(after, 'FunctionModelingPanel')
    # Existing controller and renderer live on FunctionModelingRoot, outside the Canvas.
    for script in ['FunctionModelingMinigameController', 'FunctionModelingDiagramRenderer']:
        meta = (ROOT / 'Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling' / (script + '.cs.meta')).read_text(encoding='utf-8')
        guid = re.search(r'^guid: (\w+)', meta, re.M)[1]
        for blocks in [before, after]:
            allowed.update(key for key, (kind, body) in blocks.items() if kind == 114 and f'guid: {guid},' in body)
    outside = [{'fileId': key, 'classId': after.get(key, before.get(key))[0],
                'excerpt': after.get(key, before.get(key))[1][:160]}
               for key in sorted(set(before) | set(after)) if key not in allowed and before.get(key) != after.get(key)]
    report = {'scene': 'FunctionModelingRoom.unity', 'originalObjects': len(before), 'currentObjects': len(after),
              'authorizedObjects': len(allowed), 'outsideChanges': outside}
    return report


if __name__ == '__main__':
    report = verify()
    (BACKUP / 'scene-scope-validation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(report, indent=2))
    if report['outsideChanges']:
        raise SystemExit(1)
