"""Replace only the navigation excerpt in the verified guide edition.

All dialogue edits, the corrected guide and the learning-first scoring segment
remain unchanged. New navigation media needs its own verified quiet-take evidence.
"""
from __future__ import annotations

import argparse
import copy
import json
import math
from pathlib import Path

from BuildGuideManifest import ROOT, FPS, SPEED, inspect, load, sha, stamp

BASE = ROOT / "output/recordings/presentation-20261027-guide"
OUT = ROOT / "output/recordings/presentation-20261027-navigation"
DESCRIPTION = "Follow flashing entrance markers to find your next task."
MAX_NAVIGATION_SOURCE_FRAMES = 405  # 13.5 seconds; output remains below 5 minutes.


def build(out, decision_path):
    out = out.resolve()
    prior_names = ("presentation-20261027-final", "presentation-20261027-speech", "presentation-20261027-guide")
    for name in prior_names:
        prior = (ROOT / "output/recordings" / name).resolve()
        if out == prior or prior in out.parents:
            raise SystemExit("Prior delivered editions must remain read-only.")
    baseline_hash = sha(BASE / "manifest.json")
    original = load(BASE / "manifest.json")
    if not load(BASE / "speech-completeness-qa.json")["passed"] or load(BASE / "visual-qa-summary.json")["status"] != "passed":
        raise SystemExit("The delivered guide edition must have passed speech and visual QA.")
    decisions = load(decision_path)
    decision = decisions.get("clips", decisions).get("G4_navigation", decisions)
    required = ("path", "sourceFrameCount", "trimStartFrame", "trimEndFrame", "speechPolicy")
    if any(key not in decision for key in required):
        raise SystemExit("Fresh navigation decision requires: " + ", ".join(required))
    source = Path(decision["path"]).resolve()
    evidence_keys = [key for key in ("speechTelemetryPath", "speechEvidencePath") if decision.get(key)]
    if len(evidence_keys) != 1:
        raise SystemExit("Navigation requires one quiet-speech telemetry or native zero-audio evidence path.")
    evidence_key = evidence_keys[0]
    evidence = Path(decision[evidence_key]).resolve()
    if not source.is_file() or not evidence.is_file() or decision["speechPolicy"] != "none":
        raise SystemExit("Navigation requires fresh media and evidence verifying no spoken lines.")
    old_clip = next(c for c in original["clips"] if c["id"] == "G4_navigation")
    if source == Path(old_clip["path"]).resolve():
        raise SystemExit("The new navigation capture must replace the prior take.")
    metadata = inspect(source)
    actual_frames = next(t["samples"] for t in metadata["tracks"] if t["handler"] == "vide")
    if int(decision["sourceFrameCount"]) != actual_frames:
        raise SystemExit("Navigation sourceFrameCount differs from the MP4 video track.")
    start, end = int(decision["trimStartFrame"]), int(decision["trimEndFrame"])
    if not 0 <= start < end <= actual_frames or end - start > MAX_NAVIGATION_SOURCE_FRAMES:
        raise SystemExit("Navigation needs a valid explicit range no longer than 13.5 source seconds.")

    clips = copy.deepcopy(original["clips"])
    old_rows = {r["id"]: r for r in load(BASE / "timeline.json")}
    timeline, cursor, source_frames = [], 0, 0
    for clip in clips:
        if clip["id"] == "G4_navigation":
            clip.update({key: decision[key] for key in required})
            clip.update(path=str(source), description=DESCRIPTION)
            clip.pop("speechTelemetryPath", None)
            clip.pop("speechEvidencePath", None)
            clip[evidence_key] = str(evidence)
            if "editorialNote" in decision:
                clip["editorialNote"] = decision["editorialNote"]
        clip.pop("captionPath", None)
        clip.pop("sgda", None)
        row = copy.deepcopy(old_rows[clip["id"]])
        first, last = int(clip["trimStartFrame"]), int(clip["trimEndFrame"])
        frames = math.ceil((last - first) / SPEED)
        row.update(description=clip["description"], firstFrame=cursor, endFrame=cursor + frames,
                   sourceTrimStartFrame=first, sourceTrimEndFrame=last, sourcePath=clip["path"])
        if clip["id"] == "G4_navigation":
            row["chinese"] = "跟随闪烁的入口标记寻找下一项任务"
        timeline.append(row)
        cursor += frames
        source_frames += last - first
    if cursor >= 300 * FPS:
        raise SystemExit(f"Navigation revision exceeds five minutes: {cursor/FPS:.3f}s.")
    if len(clips) != 38 or len({c["featureId"] for c in clips}) != 26:
        raise SystemExit("The revision must preserve 38 segments and 26 features.")
    learning = [c for c in clips if c["category"] == "LEARNING FEATURES"]
    if learning[0]["featureId"] != "G12_scoring_guide":
        raise SystemExit("The scoring explanation must remain first in Learning Features.")
    manifest = copy.deepcopy(original)
    manifest.update(output="NovaTech_Presentation_Updated_Navigation_1.5x.mp4", clips=clips)
    if (manifest["playbackSpeed"], manifest["sourceAudioGain"], manifest["backgroundMusicGain"]) != (1.5, .30, .10):
        raise SystemExit("Verified playback and audio settings must remain unchanged.")
    chapter = next(r["firstFrame"] for r in timeline if r["category"] == "LEARNING FEATURES")
    plan = dict(baselineManifest=str(BASE / "manifest.json"), baselineManifestSha256=baseline_hash,
                replacedFeature="G4_navigation", unchangedSegments=37, features=26, segments=38,
                sourceSeconds=source_frames/FPS, outputFrames=cursor, outputSeconds=cursor/FPS,
                learningStartsAtSeconds=chapter/FPS, gameFeatures=11, learningFeatures=15,
                navigationSourceMetadata=metadata, speechValidationRequiredBeforeRender=True)
    out.mkdir(parents=True, exist_ok=True)
    for name, data in (("manifest.json", manifest), ("timeline.json", timeline), ("revision-plan.json", plan)):
        (out / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    feature_rows = []
    for row in timeline:
        if feature_rows and feature_rows[-1]["featureId"] == row["featureId"]:
            feature_rows[-1]["endFrame"] = row["endFrame"]
        else:
            feature_rows.append(copy.deepcopy(row))
    readme = ["NovaTech 导航修订版", f"成片 {cursor/FPS:.3f} 秒（{stamp(cursor)}）；已内置 1.5 倍速，播放器保持 1.0 倍速。",
              "导航片段展示闪烁的入口标记，说明其如何帮助寻找下一项任务。",
              "其余片段沿用上一版通过检查的完整语句剪辑；操作指南的正确高亮保持不变。",
              "先 Game Features，后 Learning Features；计分说明仍位于学习部分开头。",
              "原声维持 30%，背景音乐维持 10%；所有说明位于顶部，不添加 SGDA 标注或独立字幕。",
              "人物仍为 Alex；成绩单、针对性复习与 Review Pass 保留真实先后顺序。",
              "所有先前版本保留。最终验收见本目录的成片、语音和画面检查记录。", ""]
    notes, previous = [], None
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
    assert sha(BASE / "manifest.json") == baseline_hash, "The delivered baseline was modified"
    print(json.dumps({k: v for k, v in plan.items() if k != "navigationSourceMetadata"}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=OUT)
    parser.add_argument("--decisions", type=Path)
    args = parser.parse_args()
    build(args.out, args.decisions or args.out / "edit-decisions.json")
