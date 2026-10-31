"""Transfer Unity-authored, validated panel objects without serializing unrelated room components.

This one-time migration requires unchanged original scenes and the saved initial
baseline. All layout/component data comes from the isolated Unity editor, not a
hand-written replacement hierarchy.
"""
import argparse
import json
import re
from pathlib import Path

from verify_level67_scope import BACKUP, ROOT, panel_ids, parse, verify

parser = argparse.ArgumentParser()
parser.add_argument("scene_directory", type=Path)
parser.add_argument("--apply", action="store_true")
args = parser.parse_args()
prepared = []

def documents(path):
    text = path.read_text(encoding="utf-8-sig")
    matches = list(re.finditer(r"^--- !u!\d+ &(-?\d+).*?\n.*?(?=^--- !u!|\Z)", text, re.M | re.S))
    return text[:matches[0].start()], [(int(match[1]), match[0]) for match in matches]

for filename, panel in [("ProjectIntroductionRoom.unity", "ProjectIntroductionPanel"), ("ConferenceRoom.unity", "RequirementGenerationPanel")]:
    original = ROOT / "Assets/Scenes" / filename
    baseline = BACKUP / filename
    source = args.scene_directory / filename
    if original.read_bytes() != baseline.read_bytes():
        raise RuntimeError(f"Scene changed since backup; inspect before applying: {original}")
    old_blocks, new_blocks = parse(baseline), parse(source)
    owned = panel_ids(old_blocks, panel) | panel_ids(new_blocks, panel)
    prefix, old_docs = documents(original)
    _, new_docs = documents(source)
    originals = dict(old_docs)
    for key in set(new_blocks) - set(old_blocks):
        if key not in owned:
            raise RuntimeError(f"Unrelated new scene object {key} in {filename}")
    if any(key not in new_blocks and key not in owned for key in old_blocks):
        raise RuntimeError(f"Unrelated scene objects removed in {filename}")
    merged = prefix + "".join(body if key in owned else originals[key] for key, body in new_docs)
    prepared.append((original, merged))

if args.apply:
    for path, content in prepared:
        path.write_bytes(content.encode("utf-8"))
    report = verify(ROOT / "Assets/Scenes")
    (BACKUP / "scene-scope-validation.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    if any(item["outsideChanges"] for item in report):
        raise RuntimeError("Unexpected objects outside the panel changed.")
    print(json.dumps(report, indent=2))
else:
    print("Dry run passed for both panels. Use --apply to write their Unity-authored scene objects.")
