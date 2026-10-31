"""Build a separate complete-speech edit with explicit whole-utterance ranges.

The previous delivered final is read-only. Every audible feature needs a new
source plus per-take speech telemetry. Disjoint ranges retain the same feature
header and number; removing a whole utterance never means accelerating Next.
"""
from __future__ import annotations

import argparse
import copy
import json
import math
from pathlib import Path

from BuildFinalManifest import SHOTS

ROOT = Path(__file__).resolve().parents[2]
RECORDINGS = ROOT / "output/recordings"
BASE = RECORDINGS / "presentation-20261027-final"
DEFAULT_OUT = RECORDINGS / "presentation-20261027-speech"
FPS = 30
SPEED = 1.5
MAX_SOURCE_SECONDS = 445
SILENT = {
    "G1_purpose", "G3_guide", "G4_navigation", "G7_pause_resume", "G6b_next_task",
    "L13_transcript_before", "L15_transcript_after", "L9_requirements", "L10_diagnosis", "L11_learning_outcome",
}
TARGETS = dict(zip((s[0] for s in SHOTS),
    (4, 16, 10, 8, 14, 30, 10, 14, 20, 18, 4, 18, 32, 24, 22, 18, 14, 14, 24, 14, 12, 32, 14, 13, 11, 10)))
SELECTIONS = {
    "G2_story": "Retain the complete junior-engineer role line (8.790s) and two-week schedule line (4.441s); remove the intervening goal line as a whole unit.",
    "G12_scoring_guide": "Retain complete score-split and activity-attempt utterances with native HUD close. The third multiple-choice voice line may be omitted whole to meet the budget; its rules remain visible on the original static scoring prefab.",
    "G8_badge_review": "Retain native sign-off, full report introduction, full actual score and full sign-off confirmation. Optional detailed advice is omitted as whole lines.",
    "G9_new_day": "Retain the final sign-off-today line (8.254s), full remaining-concepts line and actual calendar transition. Omit printer/HR side dialogue as whole units.",
    "G10_certificate": "Retain the final three complete lines (3.638s, 4.659s, 3.254s), actual certificate appearance and a readable certificate hold.",
    "L1_pid_temperature": "Retain all three full pid_temperature_example lines (10.322s, 5.854s, 4.965s), native HUD close and all teaching highlights.",
    "L12_lab_complete": "Record real final submission through official completion without interrupting speech; select complete feedback and the final two ESC/Marry handoff lines. Remove middle reflection only between whole utterances.",
    "L14_failed_review": "Retain genuine Signals review answers/feedback and final practice result. Any omitted dialogue must be a whole unit; original official score remains unchanged.",
}


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def stamp(frame):
    seconds = int(frame / FPS)
    return f"{seconds // 60:02d}:{seconds % 60:02d}"


def plan():
    return dict(
        targetSourceSeconds=sum(TARGETS.values()), maximumSourceSeconds=MAX_SOURCE_SECONDS,
        maximumOutputSeconds=MAX_SOURCE_SECONDS / SPEED,
        trimsAreSuggestionsOnly=True,
        speechBoundaryPolicy="At least 0.15s source preroll and 0.20s source tail around each retained natural utterance; validate telemetry before rendering.",
        shots=[dict(id=s[0], title=s[1], targetSourceSeconds=TARGETS[s[0]],
                    newSpeechTakeRequired=s[0] not in SILENT,
                    selection=SELECTIONS.get(s[0], "Preserve the complete feature action and every retained spoken utterance.")) for s in SHOTS],
        decisionSchema={
            "clips": {"G2_story": {
                "path": "absolute/new/source.mp4", "sourceFrameCount": 1800,
                "speechTelemetryPath": "absolute/per-take.jsonl", "speechPolicy": "complete",
                "segments": [{"trimStartFrame": 0, "trimEndFrame": 300}, {"trimStartFrame": 900, "trimEndFrame": 1100}],
            }},
            "note": "Each segment can override path, sourceFrameCount, speechTelemetryPath and speechPolicy. No frame trim is inferred from a duration target.",
        },
    )


def build(out, decision_path):
    baseline = load(BASE / "manifest.json")
    old = {c["id"]: c for c in baseline["clips"]}
    decisions = load(decision_path) if decision_path.exists() else {}
    decisions = decisions.get("clips", decisions)
    unknown = set(decisions) - set(old)
    if unknown:
        raise SystemExit("Unknown feature decisions: " + ", ".join(sorted(unknown)))
    missing = [s[0] for s in SHOTS if s[0] not in SILENT and s[0] not in decisions]
    if missing:
        raise SystemExit("Complete-speech take decisions still required: " + ", ".join(missing))
    counts = {"GAME FEATURES": 0, "LEARNING FEATURES": 0}
    clips, timeline, source_total, output_total = [], [], 0, 0
    for shot_id, title, description, chinese, _ in SHOTS:
        base = copy.deepcopy(old[shot_id])
        for key in ("captionPath", "sgda"):
            base.pop(key, None)
        decision = decisions.get(shot_id, {})
        category = base["category"]
        counts[category] += 1
        defaults = {k: v for k, v in decision.items() if k != "segments"}
        ranges = decision.get("segments", [{}])
        if not ranges:
            raise SystemExit("A feature cannot be removed: " + shot_id)
        for number, segment in enumerate(ranges, 1):
            clip = copy.deepcopy(base)
            clip.update(defaults)
            clip.update(segment)
            clip["id"] = shot_id if len(ranges) == 1 else f"{shot_id}__part{number:02d}"
            clip["featureId"] = shot_id
            clip["featureNumber"] = counts[category]
            clip["title"] = decision.get("title", title)
            clip["description"] = decision.get("description", description)
            clip["musicGain"] = 1.0
            path = Path(clip["path"])
            if not path.is_file():
                raise SystemExit("Source recording missing: " + str(path))
            if shot_id not in SILENT and path.resolve() == Path(base["path"]).resolve():
                raise SystemExit("Old truncated audible take must not be reused: " + shot_id)
            start = int(clip.get("trimStartFrame", 0))
            end = int(clip.get("trimEndFrame", 0)) or int(clip["sourceFrameCount"])
            if not 0 <= start < end <= int(clip["sourceFrameCount"]):
                raise SystemExit(f"Invalid source range for {clip['id']}: {start}..{end}")
            if "path" in defaults or "path" in segment:
                if "sourceFrameCount" not in defaults and "sourceFrameCount" not in segment:
                    raise SystemExit("New source must declare its verified frame count: " + clip["id"])
                if "trimEndFrame" not in defaults and "trimEndFrame" not in segment:
                    raise SystemExit("New source must declare an explicit end frame: " + clip["id"])
            clip.update(trimStartFrame=start, trimEndFrame=end)
            policy = clip.get("speechPolicy", "none" if shot_id in SILENT else "complete")
            clip["speechPolicy"] = policy
            if policy == "complete":
                telemetry = clip.get("speechTelemetryPath")
                if not telemetry or not Path(telemetry).is_file():
                    raise SystemExit("Per-take speech telemetry is required: " + clip["id"])
                clip.pop("speechEvidencePath", None)
            elif policy == "none":
                if not clip.get("speechTelemetryPath"):
                    if path.resolve() != Path(base["path"]).resolve() or shot_id not in SILENT:
                        raise SystemExit("New silent material needs its own telemetry evidence: " + clip["id"])
                    clip["speechEvidencePath"] = str(BASE / "composition-report.json")
                    # Prior evidence covers only its actual retained source range.
                    if start < base["trimStartFrame"] or end > base["trimEndFrame"]:
                        raise SystemExit("Silent range extends beyond verified evidence: " + clip["id"])
            else:
                raise SystemExit("Unknown speech policy: " + str(policy))
            frames = end - start
            output_frames = math.ceil(frames / SPEED)
            clips.append(clip)
            timeline.append(dict(id=clip["id"], featureId=shot_id, category=category,
                                 title=clip["title"], description=clip["description"], chinese=chinese,
                                 firstFrame=output_total, endFrame=output_total + output_frames,
                                 sourceTrimStartFrame=start, sourceTrimEndFrame=end,
                                 sourcePath=str(path), playbackSpeed=SPEED))
            source_total += frames
            output_total += output_frames
    if source_total > MAX_SOURCE_SECONDS * FPS or output_total >= 300 * FPS:
        raise SystemExit(f"Edit exceeds budget: {source_total/FPS:.3f}s source / {output_total/FPS:.3f}s output. Select complete-utterance ranges; do not cut audio to meet a target.")
    manifest = {k: v for k, v in baseline.items() if k != "clips"}
    manifest.update(output="NovaTech_Presentation_Complete_Speech_1.5x.mp4", clips=clips,
                    playbackSpeed=SPEED, writeSubtitles=False, sourceAudioGain=.30,
                    sourceAudioFadeSeconds=.06, backgroundMusicGain=.10)
    out.mkdir(parents=True, exist_ok=True)
    for name, data in (("manifest.json", manifest), ("timeline.json", timeline), ("edit-plan.json", plan())):
        (out / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    readme = ["NovaTech 完整语句演示版", f"素材选用 {source_total/FPS:.3f} 秒；成片 {output_total/FPS:.3f} 秒（{stamp(output_total)}）。",
              "已按 1.5 倍速导出；播放器保持 1.0 倍速。先 Game Features，后 Learning Features。",
              "保留的每段人声必须完整读完；省略内容仅在完整语句之间剪辑，不使用快速 Next 截断讲话。",
              "同一功能可能由多个完整片段组成，顶部功能说明保持一致。HUD 收起、原生计分介绍和 PID 温控大屏保留。",
              "原声维持 30%，连续背景音乐维持 10%；语速处理保留音高。",
              "素材来自统一 Alex 身份的真实阶段存档；学习关卡、成绩单、复习和 Review Pass 按真实先后状态呈现。",
              "上一版 final 目录保留。此目录的语句完整性是否通过，以独立 speech-completeness QA 和最终成片验证为准。", ""]
    # Public notes list features once; detailed source edits stay in timeline.json.
    feature_rows = []
    for row in timeline:
        if feature_rows and feature_rows[-1]["featureId"] == row["featureId"]:
            feature_rows[-1]["endFrame"] = row["endFrame"]
        else:
            feature_rows.append(copy.deepcopy(row))
    notes = []
    for row in feature_rows:
        line = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}  {row['chinese']}"
        readme.append(line)
        notes.extend([f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}  {row['title']}", row["description"], ""])
    (out / "说明与时间轴.txt").write_text("\n".join(readme) + "\n", encoding="utf-8")
    (out / "feature-notes.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    print(json.dumps(dict(manifest=str(out / "manifest.json"), features=len(SHOTS), segments=len(clips),
                          sourceSeconds=source_total/FPS, outputSeconds=output_total/FPS,
                          requiresSpeechValidationBeforeRender=True)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    parser.add_argument("--decisions", type=Path)
    parser.add_argument("--plan", action="store_true")
    args = parser.parse_args()
    if args.plan:
        print(json.dumps(plan(), ensure_ascii=False, indent=2))
    else:
        build(args.out.resolve(), (args.decisions or args.out / "edit-decisions.json").resolve())
