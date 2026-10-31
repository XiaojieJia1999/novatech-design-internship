"""Compare serialized objects outside the two authorized panel subtrees against the saved baseline."""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKUP = ROOT / "LocalBackups/Level67VisualUpgrade_20261006"
SCENES = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "Assets/Scenes"


def parse(path):
    text = path.read_text(encoding="utf-8-sig")
    blocks = {}
    for match in re.finditer(r"^--- !u!(\d+) &(-?\d+).*?\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S):
        blocks[int(match[2])] = (int(match[1]), match[3].rstrip())
    return blocks


def panel_ids(blocks, panel_name):
    objects = {key for key, (kind, body) in blocks.items() if kind == 1 and f"  m_Name: {panel_name}\n" in body + "\n"}
    if len(objects) != 1:
        raise ValueError(f"Expected one {panel_name}: {objects}")
    selected = set(objects)
    changed = True
    while changed:
        changed = False
        for key, (kind, body) in blocks.items():
            if key in selected:
                continue
            owner = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)
            father = re.search(r"m_Father: \{fileID: (-?\d+)\}", body) if kind in (4, 224) else None
            if (owner and int(owner[1]) in selected) or (father and int(father[1]) in selected):
                selected.add(key)
                if owner:
                    selected.add(int(owner[1]))
                changed = True
    return selected


def verify(scenes=SCENES):
    reports = []
    for filename, panel in [("ProjectIntroductionRoom.unity", "ProjectIntroductionPanel"), ("ConferenceRoom.unity", "RequirementGenerationPanel")]:
        before = parse(BACKUP / filename)
        after = parse(scenes / filename)
        allowed = panel_ids(before, panel) | panel_ids(after, panel)
        outside_changes = []
        for key in sorted(set(before) | set(after)):
            if key not in allowed and before.get(key) != after.get(key):
                block = after.get(key, before.get(key))
                outside_changes.append({"fileId": key, "classId": block[0], "excerpt": block[1][:180]})
        reports.append({"scene": filename, "originalObjects": len(before), "currentObjects": len(after),
                        "authorizedPanelObjects": len(allowed), "outsideChanges": outside_changes})
    return reports


if __name__ == "__main__":
    reports = verify()
    print(json.dumps(reports, ensure_ascii=False, indent=2))
    if any(report["outsideChanges"] for report in reports):
        raise SystemExit(1)
