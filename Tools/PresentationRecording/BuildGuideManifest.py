"""Build the guide correction without modifying the delivered speech edition.

The scoring explanation opens Learning Features. Only G3 accepts a new source;
all other media ranges and speech evidence remain those of the verified edit.
Run prepare_revision_headers.py and the speech audit before native composition.
"""
from __future__ import annotations

import argparse
import copy
import hashlib
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / "output/recordings/presentation-20261027-speech"
OUT = ROOT / "output/recordings/presentation-20261027-guide"
FPS, SPEED = 30, 1.5
sys.path.insert(0, str(Path(__file__).resolve().parent / "Composition"))
from inspect_mp4 import inspect


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def stamp(frame):
    whole = int(frame / FPS)
    return f"{whole // 60:02d}:{whole % 60:02d}"


def build(out, decision_path):
    out = out.resolve()
    if out == BASE.resolve() or BASE.resolve() in out.parents:
        raise SystemExit("The delivered speech edition must remain read-only.")
    original_hash = sha(BASE / "manifest.json")
    original = load(BASE / "manifest.json")
    if not load(BASE / "speech-completeness-qa.json")["passed"]:
        raise SystemExit("The baseline speech audit must pass.")
    if load(BASE / "visual-qa-summary.json")["status"] != "passed":
        raise SystemExit("The baseline visual audit must pass.")
    decision = load(decision_path)
    decision = decision.get("clips", decision).get("G3_guide", decision)
    required = ("path", "sourceFrameCount", "trimStartFrame", "trimEndFrame", "speechPolicy", "speechTelemetryPath")
    if any(key not in decision for key in required):
        raise SystemExit("Fresh guide decision requires: " + ", ".join(required))
    guide_source = Path(decision["path"]).resolve()
    telemetry = Path(decision["speechTelemetryPath"]).resolve()
    if not guide_source.is_file() or not telemetry.is_file():
        raise SystemExit("Fresh guide media and speech telemetry must both exist.")
    if decision["speechPolicy"] not in ("none", "complete"):
        raise SystemExit("Guide speech policy must be none or complete.")
    old_guide = next(c for c in original["clips"] if c["featureId"] == "G3_guide")
    if guide_source == Path(old_guide["path"]).resolve():
        raise SystemExit("The previous guide with the incorrect highlight cannot be reused.")
    metadata = inspect(guide_source)
    actual_frames = next(t["samples"] for t in metadata["tracks"] if t["handler"] == "vide")
    if int(decision["sourceFrameCount"]) != actual_frames:
        raise SystemExit("Fresh guide sourceFrameCount differs from the MP4 track.")

    original_clips = copy.deepcopy(original["clips"])
    scoring = [c for c in original_clips if c["featureId"] == "G12_scoring_guide"]
    game = [c for c in original_clips if c["category"] == "GAME FEATURES" and c not in scoring]
    learning = [c for c in original_clips if c["category"] == "LEARNING FEATURES"]
    if len(scoring) != 1:
        raise SystemExit("Expected exactly one verified scoring segment.")
    scoring[0].update(category="LEARNING FEATURES", sectionNumber=2)
    clips = game + scoring + learning
    baseline_rows = {r["featureId"]: r for r in load(BASE / "timeline.json")}
    categories = {"GAME FEATURES": 0, "LEARNING FEATURES": 0}
    previous = None
    timeline, cursor, source_frames = [], 0, 0
    for clip in clips:
        feature = clip["featureId"]
        if feature == "G3_guide":
            clip.update({key: decision[key] for key in required})
            clip["path"] = str(guide_source)
            clip["speechTelemetryPath"] = str(telemetry)
            clip.pop("speechEvidencePath", None)
            for key in ("title", "description", "editorialNote"):
                if key in decision:
                    clip[key] = decision[key]
        clip.pop("captionPath", None)
        clip.pop("sgda", None)
        category = clip["category"]
        if feature != previous:
            categories[category] += 1
        previous = feature
        clip["featureNumber"] = categories[category]
        clip["sectionNumber"] = 1 if category == "GAME FEATURES" else 2
        start, end, count = (int(clip[k]) for k in ("trimStartFrame", "trimEndFrame", "sourceFrameCount"))
        if not 0 <= start < end <= count:
            raise SystemExit("Invalid selected frame range: " + clip["id"])
        output_frames = math.ceil((end - start) / SPEED)
        timeline.append(dict(id=clip["id"], featureId=feature, category=category,
                             title=clip["title"], description=clip["description"],
                             chinese=decision.get("chinese", baseline_rows[feature]["chinese"]) if feature == "G3_guide" else baseline_rows[feature]["chinese"],
                             firstFrame=cursor, endFrame=cursor + output_frames,
                             sourceTrimStartFrame=start, sourceTrimEndFrame=end,
                             sourcePath=clip["path"], playbackSpeed=SPEED))
        cursor += output_frames
        source_frames += end - start
    if cursor >= 300 * FPS:
        raise SystemExit(f"The revised edit is {cursor/FPS:.3f}s. Shorten only quiet guide holds; do not truncate speech.")
    if len(clips) != 38 or sum(categories.values()) != 26:
        raise SystemExit("The revision must preserve all 26 features and 38 segments.")
    manifest = copy.deepcopy(original)
    manifest.update(output="NovaTech_Presentation_Updated_Guide_1.5x.mp4", clips=clips)
    if manifest["playbackSpeed"] != SPEED or manifest["sourceAudioGain"] != .30 or manifest["backgroundMusicGain"] != .10:
        raise SystemExit("The verified speed and audio settings must remain unchanged.")
    chapter = next(r["firstFrame"] for r in timeline if r["category"] == "LEARNING FEATURES")
    plan = dict(baselineManifest=str(BASE / "manifest.json"), baselineManifestSha256=original_hash,
                replacedFeature="G3_guide", movedFeature="G12_scoring_guide",
                scoringPlacement="First feature in Learning Features, before the initial-understanding question.",
                sourceSeconds=source_frames/FPS, outputFrames=cursor, outputSeconds=cursor/FPS,
                learningStartsAtSeconds=chapter/FPS, gameFeatures=11, learningFeatures=15,
                segments=len(clips), speechValidationRequiredBeforeRender=True,
                guideSourceMetadata=metadata)
    out.mkdir(parents=True, exist_ok=True)
    for name, data in (("manifest.json", manifest), ("timeline.json", timeline), ("revision-plan.json", plan)):
        (out / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    feature_rows = []
    for row in timeline:
        if feature_rows and feature_rows[-1]["featureId"] == row["featureId"]:
            feature_rows[-1]["endFrame"] = row["endFrame"]
        else:
            feature_rows.append(copy.deepcopy(row))
    readme = ["NovaTech 引导修订版", f"成片 {cursor/FPS:.3f} 秒（{stamp(cursor)}）；已内置 1.5 倍速，播放器保持 1.0 倍速。",
              "先 Game Features，后 Learning Features；计分说明已移至学习部分开头。",
              "开头操作指南使用重新录制的正确高亮画面。其余片段保留上一版通过检查的完整语句剪辑。",
              "原声维持 30%，背景音乐维持 10%；顶部功能说明保留，不添加 SGDA 标注或独立字幕。",
              "人物仍为 Alex；关卡成绩单、针对性复习与 Review Pass 保留真实先后顺序。",
              "上一版 presentation-20261027-speech 保留。最终验收见本目录的成片、语音和画面检查记录。", ""]
    notes = []
    previous = None
    for row in feature_rows:
        if row["category"] != previous:
            previous = row["category"]
            readme.extend([previous, ""])
            notes.extend([previous, ""])
        period = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}"
        readme.append(period + "  " + row["chinese"])
        notes.extend([period + "  " + row["title"], row["description"], ""])
    (out / "说明与时间轴.txt").write_text("\n".join(readme) + "\n", encoding="utf-8")
    (out / "feature-notes.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    assert sha(BASE / "manifest.json") == original_hash, "Baseline manifest was modified"
    print(json.dumps({k: v for k, v in plan.items() if k != "guideSourceMetadata"}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=OUT)
    parser.add_argument("--decisions", type=Path)
    args = parser.parse_args()
    build(args.out, args.decisions or args.out / "edit-decisions.json")
