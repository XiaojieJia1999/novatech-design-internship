"""Build the final two-part, 1.5x presentation from the unified-profile takes.

All shots except the static main menu must be new captures. The old delivered
video is only a baseline for rejecting stale footage, never an identity source.
Optional edit-decisions.json maps shot IDs to exact source-frame trims; no trim
is inferred from the target duration because it could cut an interaction short.
Run Composition/prepare_revision_headers.py after this builder.
"""
from __future__ import annotations

import argparse
import csv
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RECORDINGS = ROOT / "output/recordings"
PREVIOUS = RECORDINGS / "presentation-20261027-story"
OUT = RECORDINGS / "presentation-20261027-final"
FPS = 30
SPEED = 1.5
MAX_SOURCE_SECONDS = 420

# ID, title, feature explanation, Chinese label, suggested raw recording seconds.
# Matching is demonstrated within the wrong-answer/feedback/correction sequence,
# so a second matching-only clip is intentionally unnecessary.
SHOTS = [
    ("G1_purpose", "The internship journey", "Explore the workplace, complete training and earn the final internship certificate.", "游戏旅程：进入实习到完成认证", 5),
    ("G2_story", "Your role at NovaTech", "Join a two-week engineering internship connecting Industry 4.0 learning with product development.", "认识初级工程师角色与两周目标", 12),
    ("G3_guide", "Getting started", "Use the dashboard guide to understand your tasks, learning goals, scores and progress.", "通过 Dashboard 了解任务、计分与进度", 14),
    ("G4_navigation", "Finding your way", "Follow workplace signs and entry cues to reach the people and activities you need.", "跟随场景标识找到培训地点", 10),
    ("G5_flexible_choice", "Choosing a concept lab", "After onboarding, choose an unlocked Industry 4.0 lab and meet its mentor.", "选择已解锁的实验室并见导师", 12),
    ("G12_scoring_guide", "Understanding the scoring", "Hide the HUD to read the scoring guide: attempts, lab points, passing and submodule mastery.", "收起 HUD，完整查看分数介绍 Prefab", 24),
    ("G7_pause_resume", "Pausing and clearing the view", "Pause and resume the same task, then hide the HUD to keep the activity fully visible.", "暂停并返回原任务，再收起 HUD 完整展示活动", 12),
    ("G8_badge_review", "Signing off a completed lab", "Marry checks the completed lab and awards its badge; individual topics may still need review.", "Marry 审核关卡结果并颁发徽章", 16),
    ("G9_new_day", "Moving to the next day", "Sign-off closes the working day; the calendar advances and a new internship day begins.", "完成审核后结束当天，进入新一天", 15),
    ("G6_reminder", "Planning the next stage", "Before the project begins, the mentor explains which concept labs still need to be completed.", "查看项目阶段所需的前置培训", 18),
    ("G6b_next_task", "Knowing what to do next", "The dashboard gives a clear next step: finish the remaining labs and return for sign-off.", "在 Dashboard 确认下一步任务", 6),
    ("G10_certificate", "Completing the internship", "Later, after completing the internship, visit HR to receive and print the completion certificate.", "实习后期在 HR 获得可打印的完成证书", 26),
    ("L7_adaptive_questions", "Checking initial understanding", "An incorrect answer prompts another question on the same concept before the learner moves on.", "答错后用同一概念的另一道题继续检查理解", 20),
    ("L1_pid_temperature", "Understanding through a visual example", "Hide the HUD and follow the PID oven example: feedback guides adjustments to heater power.", "收起 HUD，用 PID 温控大屏理解反馈与调节", 24),
    ("L2_multiple_choice", "Trying a scenario question", "Test a concept through an engineering choice, then read the reasoning and points awarded.", "将概念用于情境选择题并查看解释", 12),
    ("L6_feedback_correction", "Matching, feedback and correction", "Drag the sensor matches into place, use the error feedback and submit the corrected answer.", "拖拽匹配，读取错误反馈，再纠正并提交", 18),
    ("L4_sequence", "Organising the process", "Arrange sensing, decisions and actions in a logical order, then check the resulting sequence.", "排序感知、决策与行动，并检查结果", 12),
    ("L5_assembly", "Building a working system", "Connect the components into a temperature-control loop and check whether the system works.", "组装温控回路并接受评估", 13),
    ("L12_lab_complete", "Completing the lab", "Finish the lab and review its overall result before looking more closely at each submodule.", "完成关卡，先查看整体结果", 28),
    ("L13_transcript_before", "Finding submodules that need review", "The transcript shows the original scores and identifies submodules below the mastery threshold.", "正式成绩单显示原成绩与需要复习的子模块", 18),
    ("L14a_review_entry", "Choosing targeted review", "Return to the completed lab and choose Targeted Review to practise a submodule below the mastery threshold.", "重返已完成的实验室，选择针对性复习并定位未掌握子模块", 8),
    ("L14_failed_review", "Reviewing a submodule not yet passed", "Submodules below the mastery threshold can be reviewed; practice leaves the official score unchanged.", "针对未达到掌握标准的子模块复习，正式成绩保持不变", 28),
    ("L15_transcript_after", "Seeing the result after review", "After successful targeted practice, the transcript adds Review Pass beside the original learning result.", "真实复习通过后，成绩单才显示 Review Pass", 16),
    ("L9_requirements", "Applying learning to a project", "Hide the HUD, then turn a stakeholder's need into a measurable engineering requirement.", "收起 HUD，把需求转化为可测量的工程要求", 16),
    ("L10_diagnosis", "Testing an engineering decision", "Use product-test evidence to identify the abnormal symptom and check the diagnostic decision.", "依据产品测试证据判断问题并检查诊断", 14),
    ("L11_learning_outcome", "Completing the learning cycle", "Complete the diagnosis practice and review the engineering conclusion and final practice result.", "完成诊断练习，回顾工程结论与练习结果", 14),
]


def stamp(frame: int) -> str:
    seconds = frame / FPS
    whole = int(seconds)
    return f"{whole // 60:02d}:{whole % 60:02d}"


def collect_captures() -> dict:
    captures = {}
    for folder in ("presentation-20261026", "presentation-20261027-revised", "presentation-20261027-story", "presentation-20261027-final"):
        table = RECORDINGS / folder / "captures.tsv"
        if not table.exists():
            continue
        with table.open(encoding="utf-8-sig") as handle:
            for row in csv.reader(handle, delimiter="\t"):
                if len(row) != 3:
                    continue
                candidate = dict(path=row[1], sourceFrameCount=int(row[2]) * FPS)
                if row[0] not in captures or Path(candidate["path"]).name >= Path(captures[row[0]]["path"]).name:
                    captures[row[0]] = candidate
    return captures


def build(plan_only: bool = False):
    old = json.loads((PREVIOUS / "manifest.json").read_text(encoding="utf-8-sig"))
    old_clips = {clip["id"]: clip for clip in old["clips"]}
    captures = collect_captures()
    decision_file = OUT / "edit-decisions.json"
    decisions = json.loads(decision_file.read_text(encoding="utf-8-sig")) if decision_file.exists() else {}
    if "clips" in decisions:
        decisions = decisions["clips"]
    clips, timeline, missing, cursor, source_cursor = [], [], [], 0, 0
    counts = {"GAME FEATURES": 0, "LEARNING FEATURES": 0}
    plan = []
    for shot_id, title, description, chinese, suggested_seconds in SHOTS:
        category = "GAME FEATURES" if shot_id.startswith("G") else "LEARNING FEATURES"
        decision = decisions.get(shot_id, {})
        source = captures.get(shot_id)
        if shot_id == "G1_purpose":
            source = dict(path=old_clips[shot_id]["path"], sourceFrameCount=old_clips[shot_id]["sourceFrameCount"])
        if decision.get("path"):
            source = dict(path=decision["path"], sourceFrameCount=int(decision["sourceFrameCount"]))
        previous = old_clips.get(shot_id)
        is_fresh = source is not None and (previous is None or Path(source["path"]).name > Path(previous["path"]).name)
        available = source is not None and (shot_id == "G1_purpose" or is_fresh)
        plan.append(dict(id=shot_id, targetSourceSeconds=suggested_seconds, title=title,
                         description=description, freshRequired=shot_id != "G1_purpose", available=available))
        if not available:
            missing.append(shot_id)
            continue
        if not Path(source["path"]).is_file():
            raise SystemExit("Recording does not exist: " + source["path"])
        start = int(decision.get("trimStartFrame", 0))
        end = int(decision.get("trimEndFrame", 5 * FPS if shot_id == "G1_purpose" else source["sourceFrameCount"]))
        if not 0 <= start < end <= source["sourceFrameCount"]:
            raise SystemExit(f"Invalid source-frame trim for {shot_id}: {start}..{end}/{source['sourceFrameCount']}")
        source_frames = end - start
        output_frames = math.ceil(source_frames / SPEED)
        counts[category] += 1
        clip = dict(source, id=shot_id, trimStartFrame=start, trimEndFrame=end, title=title,
                    description=description, category=category,
                    sectionNumber=1 if category == "GAME FEATURES" else 2,
                    featureNumber=counts[category], musicGain=1.0)
        clips.append(clip)
        timeline.append(dict(id=shot_id, category=category, title=title, description=description,
                             chinese=chinese, firstFrame=cursor, endFrame=cursor + output_frames,
                             sourceFirstFrame=source_cursor, sourceEndFrame=source_cursor + source_frames,
                             sourceTrimStartFrame=start, sourceTrimEndFrame=end, playbackSpeed=SPEED))
        cursor += output_frames
        source_cursor += source_frames
    if plan_only:
        print(json.dumps(dict(targetSourceSeconds=sum(s[4] for s in SHOTS), targetOutputSeconds=sum(s[4] for s in SHOTS) / SPEED,
                              missingFreshCaptures=missing, shots=plan), ensure_ascii=False, indent=2))
        return
    if missing:
        raise SystemExit("Unified-profile fresh recordings still required: " + ", ".join(missing))
    if source_cursor > MAX_SOURCE_SECONDS * FPS or cursor >= 300 * FPS:
        raise SystemExit(f"Edit is too long: {source_cursor / FPS:.3f}s source / {cursor / FPS:.3f}s output. Set explicit frame trims in edit-decisions.json; never truncate the ending silently.")
    music_file = OUT / "music-settings.json"
    music = json.loads((music_file if music_file.exists() else PREVIOUS / "music-settings.json").read_text(encoding="utf-8-sig"))
    manifest = dict(output="NovaTech_Final_Presentation_1.5x.mp4", framesPerUpdate=8,
                    verifyOutput=True, writeSubtitles=False)
    manifest.update(music.get("manifest", {}))
    manifest.update(playbackSpeed=SPEED, sourceAudioGain=0.30, sourceAudioFadeSeconds=0.06,
                    backgroundMusicGain=0.10, clips=clips)
    if not Path(manifest["backgroundMusicPath"]).is_file():
        raise SystemExit("Prepared background music is missing: " + manifest["backgroundMusicPath"])
    OUT.mkdir(parents=True, exist_ok=True)
    target = OUT / "manifest.json"
    target.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (OUT / "timeline.json").write_text(json.dumps(timeline, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    notes = ["NovaTech | Game Features, then Learning Features", "", "All explanations appear in the top feature panel.",
             "Playback speed is already 1.5x in the exported video; play the file at normal speed.", ""]
    readme = ["NovaTech 最终演示视频", f"预计成片时长：{stamp(cursor)}（{cursor / FPS:.3f} 秒）；素材使用 {source_cursor / FPS:.3f} 秒。",
              "1920×1080，30 fps；已按 1.5 倍速导出。播放文件时保持播放器 1.0 倍速即可。",
              "先 Game Features，后 Learning Features；全部功能说明位于顶部，不添加 SGDA 标注或独立字幕。",
              "人物统一为 Alex / InternEngineer_01；镜头来自为本次演示新建的不同进度录屏槽。它是功能剪辑，包含时间跳转。",
              "学习部分的关卡完成、首次成绩单、定向复习与复习后成绩单来自同一次真实关卡记录的先后状态。",
              "首次成绩单的补拍使用复习前已归档的真实状态副本；完成复习后的原录屏槽及真实 Review Pass 均保留。",
              "正式分数、徽章与 Review Pass 均由原有游戏流程生成；Review Pass 不提前出现在首次成绩单。",
              "游戏故事：入职 → 操作指南与导航 → 自选实验室 → 计分与暂停 → 审核及新一天 → 后续任务 → 实习后期 HR 证书。",
              "学习故事：检查理解 → PID 讲解 → 多题型与反馈 → 完成关卡 → 成绩单薄弱项 → 对未通过子模块复习 → 更新成绩单 → 工程应用与结论。", ""]
    previous_category = None
    for row in timeline:
        if row["category"] != previous_category:
            previous_category = row["category"]
            heading = "第一部分：Game Features / 游戏旅程" if previous_category == "GAME FEATURES" else "第二部分：Learning Features / 学习过程"
            readme.extend([heading, ""])
            notes.extend([row["category"], ""])
        times = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}"
        readme.append(f"{times}  {row['chinese']}")
        notes.extend([f"{times}  {row['title']}", row["description"], ""])
    readme.extend(["", "分数介绍保留 concept_room_scoring；大屏讲解保留 pid_temperature_example。",
                   "计分、PID、需求转换与复习的录屏包含原生 HUD 收起操作，主要内容展示期间保持完整可见。",
                   "原录音降至 30%，片段边缘淡入淡出；项目原有 Cosy Memories 作为连续背景音乐，讲话时自动降低音乐音量。",
                   "1.5 倍速压缩原录音时保留人声音高，背景音乐仍按原节奏播放。",
                   "manifest.json 保存素材、源帧裁剪与混音设置；timeline.json 的主时间轴为实际 1.5 倍速输出帧。",
                   "最终媒体是否完整通过验收，应以 composition-report.json 与视觉检查记录为准。"])
    (OUT / "feature-notes.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    (OUT / "说明与时间轴.txt").write_text("\n".join(readme) + "\n", encoding="utf-8")
    print(json.dumps(dict(manifest=str(target), clips=len(clips), sourceSeconds=source_cursor / FPS,
                          outputSeconds=cursor / FPS, playbackSpeed=SPEED,
                          gameFeatures=counts["GAME FEATURES"], learningFeatures=counts["LEARNING FEATURES"])))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--plan", action="store_true", help="List targets and missing fresh recordings without writing the final edit.")
    build(parser.parse_args().plan)
