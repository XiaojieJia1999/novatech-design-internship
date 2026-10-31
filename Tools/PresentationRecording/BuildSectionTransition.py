"""Add a short editorial bridge without changing any recorded feature clip.

Pillow creates a single opaque title card; the native Unity encoder applies the
gentle fade and writes its 108-frame silent source MP4. Existing headers and all
38 original source selections remain exact references to the accepted edition.
"""
from __future__ import annotations

import argparse
import copy
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / "output/recordings/presentation-20261027-navigation"
OUT = ROOT / "output/recordings/presentation-20261027-transition"
FPS, SPEED, SOURCE_FRAMES = 30, 1.5, 108
BACKGROUND = (44, 52, 66)  # ComposePresentation.InitializeCpuComposition sidebar.
REGULAR = "C:/Windows/Fonts/segoeui.ttf"
SEMIBOLD = "C:/Windows/Fonts/seguisb.ttf"
BOLD = "C:/Windows/Fonts/segoeuib.ttf"


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def save_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def stamp(frame):
    seconds = frame / FPS
    return f"{int(seconds) // 60:02d}:{seconds % 60:06.3f}"


def centered(draw, text, y, face, fill):
    bounds = draw.textbbox((0, 0), text, font=face)
    width = bounds[2] - bounds[0]
    if width > 1650:
        raise ValueError("Transition text exceeds the safe area: " + text)
    draw.text(((1920 - width) / 2 - bounds[0], y - bounds[1]), text, font=face, fill=fill)


def create_artwork(directory):
    card = Image.new("RGB", (1920, 1080), BACKGROUND)
    draw = ImageDraw.Draw(card)
    accent, text, secondary = "#A4B5F2", "#F4F3EF", "#C9D0DC"
    centered(draw, "PART 02", 262, ImageFont.truetype(SEMIBOLD, 28), accent)
    centered(draw, "LEARNING FEATURES", 341, ImageFont.truetype(BOLD, 82), text)
    centered(draw, "From playing to learning", 465, ImageFont.truetype(REGULAR, 47), text)
    draw.line((841, 565, 1079, 565), fill=accent, width=3)
    centered(draw, "Understand  ·  Practise  ·  Review  ·  Apply", 617,
             ImageFont.truetype(REGULAR, 34), secondary)
    card.save(directory / "card.png")
    Image.new("RGB", (1920, 108), BACKGROUND).save(directory / "blank-header.png")
    preview = Image.new("RGB", (1920, 1080), BACKGROUND)
    preview.paste(card.resize((1728, 972), Image.Resampling.BILINEAR), (96, 108))
    preview.save(directory / "composition-preview.png")
    save_json(directory / "artwork-spec.json", {
        "sourceSize": [1920, 1080], "backgroundRgb": list(BACKGROUND),
        "nativeFadeSourceFrames": 12, "sourceFrameCount": SOURCE_FRAMES,
        "playbackSpeed": SPEED, "outputFrames": 72, "outputSeconds": 2.4,
        "method": "Native encoder fades the single opaque card in CPU memory; no per-frame GPU uploads.",
        "captionPolicy": "Blank matching header; the card itself is a section marker, not an extra gameplay subtitle.",
        "text": ["PART 02", "LEARNING FEATURES", "From playing to learning",
                 "Understand · Practise · Review · Apply"],
        "cardSha256": sha(directory / "card.png"),
        "previewSha256": sha(directory / "composition-preview.png"),
    })


def validate_source_evidence(out):
    """Read-only check of the adapter against actual native decode evidence."""
    directory = out.resolve() / "transition"
    evidence = load(directory / "source-silence-evidence.json")
    native_path = Path(evidence["nativeValidationPath"]).resolve()
    native = load(native_path)
    source = (directory / "section_transition.mp4").resolve()
    failures = []
    if Path(native["file"]).resolve() != source:
        failures.append("Native validation names another source")
    if native["bytes"] != source.stat().st_size:
        failures.append("Native validation size differs from source")
    if (native["decodedFrames"], native["width"], native["height"]) != (108, 1920, 1080):
        failures.append("Native source format or frame count differs from the plan")
    if native["audioValues"] <= 0 or native["audioPeak"] != 0 or native["audioRms"] != 0:
        failures.append("Native decode did not verify a silent audio track")
    if evidence["sourceSha256"].lower() != sha(source):
        failures.append("Silence adapter source hash differs from actual MP4")
    if evidence.get("status") != "completed" or evidence.get("verificationPassed") is not True:
        failures.append("Silence adapter has no completed native verification")
    clips = evidence.get("clips", [])
    if len(clips) != 1:
        failures.append("Silence adapter must contain exactly the transition source")
    else:
        clip = clips[0]
        if clip["id"] != "T1_learning_transition" or Path(clip["path"]).resolve() != source:
            failures.append("Silence adapter identifies another clip")
        expected = dict(trimStartFrame=0, trimEndFrame=108, decodedFrames=native["decodedFrames"],
                        sourceAudioRms=native["audioRms"], sourceAudioPeak=native["audioPeak"],
                        decodedAudioValues=native["audioValues"])
        for key, value in expected.items():
            if clip.get(key) != value:
                failures.append("Silence adapter differs from native evidence: " + key)
    print(json.dumps(dict(passed=not failures, source=str(source), sourceSha256=sha(source),
                         nativeEvidence=str(native_path), failures=failures), ensure_ascii=False))
    if failures:
        raise SystemExit(1)


def build(out):
    out = out.resolve()
    protected = [ROOT / "output/recordings" / name for name in (
        "presentation-20261027-final", "presentation-20261027-speech",
        "presentation-20261027-guide", "presentation-20261027-navigation")]
    if any(out == item.resolve() or item.resolve() in out.parents for item in protected):
        raise SystemExit("Previous delivered editions are read-only.")
    baseline_hash = sha(BASE / "manifest.json")
    original = load(BASE / "manifest.json")
    if not load(BASE / "speech-completeness-qa.json")["passed"]:
        raise SystemExit("The baseline speech audit must pass.")
    if load(BASE / "visual-qa-summary.json")["status"] != "passed":
        raise SystemExit("The baseline visual audit must pass.")
    if len(original["clips"]) != 38:
        raise SystemExit("Expected the accepted 38-segment navigation edition.")
    directory = out / "transition"
    directory.mkdir(parents=True, exist_ok=True)
    create_artwork(directory)
    clips = copy.deepcopy(original["clips"])
    after = next(i for i, clip in enumerate(clips) if clip["id"] == "G10_certificate__part03")
    if clips[after + 1]["id"] != "G12_scoring_guide":
        raise SystemExit("The authored Game/Learning boundary has changed.")
    transition = dict(
        id="T1_learning_transition", featureId="T1_learning_transition",
        path=str(directory / "section_transition.mp4"),
        sourceFrameCount=SOURCE_FRAMES, trimStartFrame=0, trimEndFrame=SOURCE_FRAMES,
        title="From playing to learning",
        description="Understand · Practise · Review · Apply",
        category="SECTION TRANSITION", sectionNumber=2, sectionTransition=True,
        musicGain=1.0, speechPolicy="none",
        speechEvidencePath=str(directory / "source-silence-evidence.json"),
        captionPath=str(directory / "blank-header.png"),
        editorialNote="A 2.4-second editorial section card. No gameplay or voice is replaced; the background music continues.",
    )
    clips.insert(after + 1, transition)
    original_rows = {row["id"]: row for row in load(BASE / "timeline.json")}
    timeline, cursor = [], 0
    for clip in clips:
        start, end = clip["trimStartFrame"], clip["trimEndFrame"]
        count = math.ceil((end - start) / SPEED)
        if clip.get("sectionTransition"):
            row = dict(id=clip["id"], featureId=clip["featureId"], category=clip["category"],
                       title=clip["title"], description=clip["description"],
                       chinese="章节过渡：从游戏体验进入学习过程", sectionTransition=True,
                       sourceTrimStartFrame=0, sourceTrimEndFrame=SOURCE_FRAMES,
                       sourcePath=clip["path"], playbackSpeed=SPEED)
        else:
            row = copy.deepcopy(original_rows[clip["id"]])
        row.update(firstFrame=cursor, endFrame=cursor + count)
        timeline.append(row)
        cursor += count
    if cursor != 8917 or cursor >= 300 * FPS:
        raise SystemExit(f"Unexpected transition edition duration: {cursor} frames.")
    retained = [clip for clip in clips if not clip.get("sectionTransition")]
    if retained != original["clips"]:
        raise AssertionError("An existing clip dictionary was changed.")
    manifest = copy.deepcopy(original)
    manifest.update(output="NovaTech_Presentation_With_Section_Transition_1.5x.mp4", clips=clips)
    if (manifest["playbackSpeed"], manifest["sourceAudioGain"], manifest["backgroundMusicGain"]) != (1.5, .3, .1):
        raise SystemExit("Existing playback and audio settings must be preserved.")
    plan = dict(
        baselineManifest=str(BASE / "manifest.json"), baselineManifestSha256=baseline_hash,
        addedSegment="T1_learning_transition", originalSegmentsPreserved=38,
        originalClipDictionariesUnchanged=True, features=26, segments=39,
        gameFeatures=11, learningFeatures=15, editorialSectionCards=1,
        transitionStartFrame=2874, transitionEndFrame=2946,
        transitionStartsAtSeconds=95.8, transitionSeconds=2.4,
        firstLearningFeatureStartsAtSeconds=98.2,
        outputFrames=cursor, outputSeconds=cursor / FPS,
        sourceCardFrames=SOURCE_FRAMES, speechValidationRequiredBeforeRender=True,
        nativeSourceRequiredBeforeRender=True,
        preservedRequirements=["40 complete utterances", "correct authored Guide", "flashing navigation",
                               "scoring first in Learning", "transcript-review-result order", "same background music and voice levels"],
    )
    save_json(out / "manifest.json", manifest)
    save_json(out / "timeline.json", timeline)
    save_json(out / "revision-plan.json", plan)
    notes = ["NovaTech 两部分过渡版", "",
             "预计成片 4:57.233，已内置 1.5 倍速，播放器保持 1×。",
             "在 HR 证书结束与学习部分计分说明之间，增加 2.4 秒章节卡。",
             "过渡卡：PART 02 / LEARNING FEATURES / From playing to learning。",
             "学习路径：Understand · Practise · Review · Apply。",
             "卡片轻柔淡入淡出，背景音乐连续；不增加旁白。",
             "原有 38 段素材、剪辑范围、顶部说明与语音证据全部保留。",
             "画面属于演示视频的章节标识，不是游戏内新增界面。",
             "本说明为制作计划，最终验收以本目录的原生合成与视听检查为准。", ""]
    feature_notes, grouped = [], []
    for row in timeline:
        if grouped and grouped[-1]["featureId"] == row["featureId"]:
            grouped[-1]["endFrame"] = row["endFrame"]
        else:
            grouped.append(copy.deepcopy(row))
    previous = None
    for row in grouped:
        if row["category"] != previous:
            previous = row["category"]
            notes.extend([previous, ""])
            feature_notes.extend([previous, ""])
        period = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}"
        notes.append(period + "  " + row["chinese"])
        feature_notes.extend([period + "  " + row["title"], row["description"], ""])
    (out / "说明与时间轴.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    (out / "feature-notes.txt").write_text("\n".join(feature_notes) + "\n", encoding="utf-8")
    (directory / "README.txt").write_text(
        "Title-card assets for native Unity encoding\n\n"
        "Input: card.png (1920x1080 RGB, opaque).\n"
        "Encode: section_transition.mp4, 108 frames at 30 fps, silent 48 kHz stereo.\n"
        "Apply a gentle CPU fade over RGB 44,52,66 during the first/last 12 source frames.\n"
        "The main 1.5x compositor selects 72 output frames (2.4 seconds).\n"
        "Header: blank-header.png, 1920x108, same background.\n"
        "composition-preview.png shows the opaque card at the actual final placement.\n"
        "Native silence evidence must be written to source-silence-evidence.json before the speech audit.\n"
        "The adapter must copy the actual full native decode fields; it is not gameplay telemetry.\n"
        "Check the adapter read-only with BuildSectionTransition.py --validate-source-evidence.\n"
        "Do not regenerate existing feature headers or change their clip dictionaries.\n",
        encoding="utf-8")
    if sha(BASE / "manifest.json") != baseline_hash:
        raise AssertionError("The delivered baseline was modified.")
    print(json.dumps(plan, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=OUT)
    parser.add_argument("--validate-source-evidence", action="store_true")
    arguments = parser.parse_args()
    if arguments.validate_source_evidence:
        validate_source_evidence(arguments.out)
    else:
        build(arguments.out)
