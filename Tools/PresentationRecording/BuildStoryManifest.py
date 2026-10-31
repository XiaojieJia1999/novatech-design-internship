"""Build two coherent feature journeys, preserving both previous video editions.

Requires fresh G12_scoring_guide, L1_pid_temperature and L11_learning_outcome
captures. All spoken/visual game content comes from genuine Unity recordings.
Run prepare_revision_headers.py afterwards; this builder only authors the edit.
"""
from __future__ import annotations

import csv
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ORIGINAL = ROOT / "output/recordings/presentation-20261026"
REVISED = ROOT / "output/recordings/presentation-20261027-revised"
OUT = ROOT / "output/recordings/presentation-20261027-story"

# The game sequence respects the calendar visible in the original recordings:
# Day 1 onboarding -> Day 2 concept visit -> Day 3 follow-up -> Day 10 conclusion.
# The learning sequence starts with diagnosis, develops and practises concepts,
# then closes with a real completed application assessment, not an open question.
SHOTS = [
    ("G1_purpose", "The internship journey", "Explore the workplace, complete training and earn the final internship certificate.", "游戏旅程：进入实习到完成认证"),
    ("G2_story", "Your role at NovaTech", "Join a two-week engineering internship that connects Industry 4.0 training with product development.", "认识初级工程师角色与两周目标"),
    ("G3_guide", "Getting started", "Begin with the dashboard guide to understand your tasks, learning goals and progress.", "通过 Dashboard 了解任务与进度"),
    ("G4_navigation", "Finding your way", "Follow workplace signs and entry cues to reach the people and activities you need.", "从办公室找到培训地点"),
    ("G5_flexible_choice", "Choosing a concept lab", "After onboarding, choose an unlocked Industry 4.0 lab and meet its mentor.", "选择已解锁的实验室并见导师"),
    ("G12_scoring_guide", "Understanding the scoring", "Each lab offers 10 points; the guide explains attempts, passing and submodule mastery.", "通过分数介绍 Prefab 了解判分规则"),
    ("G7_pause_resume", "Taking a break", "During an activity, pause the timer and then resume the same task when ready.", "活动中暂停并返回原任务"),
    ("G8_badge_review", "Earning a reviewed result", "After a completed lab, Marry reviews the learning record and signs off the earned badge.", "完成学习后审核成绩并获得徽章"),
    ("G9_new_day", "Moving to the next day", "The review closes the working day; the calendar advances and a new internship day begins.", "结束当天并进入新一天"),
    ("G6_reminder", "Planning the next stage", "Before starting the project, the mentor explains which concept labs still need to be completed.", "询问下一阶段并了解未完成的前置条件"),
    ("G6b_next_task", "Knowing what to do next", "The dashboard turns that guidance into a clear next step: finish the labs and return for review.", "把提醒落实为 Dashboard 下一步任务"),
    ("G11_transcript", "Reviewing the training record", "Later in the internship, print a module transcript to inspect scores, feedback and review results.", "实习后期查看正式成绩单与复习记录"),
    ("G10_certificate", "Completing the internship", "The journey ends at HR with the completion certificate and a printable record of the achievement.", "在 HR 获得可打印的完成证书"),
    ("L7_adaptive_questions", "Checking initial understanding", "Begin with questions: an error prompts another question on the same concept before moving on.", "先用入职问答检查已有理解"),
    ("L1_pid_temperature", "Understanding through a visual example", "Follow the PID oven example: temperature feedback guides the controller as it adjusts heater power.", "用 PID 温控大屏理解反馈与调节"),
    ("L2_multiple_choice", "Trying a scenario question", "Next, test a concept through an engineering choice, then read the reasoning and points awarded.", "将概念用于情境选择题"),
    ("L3_matching", "Connecting concepts to components", "Match measured properties to sensors by dragging the cards into place.", "用拖拽匹配建立概念与组件联系"),
    ("L6_feedback_correction", "Learning from an incorrect answer", "When a match is wrong, use the feedback to revise it and submit the corrected answer.", "发现错误、读取反馈并纠正"),
    ("L4_sequence", "Organising the process", "Build on the component knowledge by placing sensing, decisions and actions in a logical order.", "把组件知识组织成控制过程"),
    ("L5_assembly", "Building a working system", "Connect the modules into a temperature-control loop and check whether the assembled system works.", "组装温控回路并接受评估"),
    ("L8b_targeted_review", "Returning to a topic", "Use targeted practice to revisit a topic that needs attention without changing the official score.", "通过针对性练习复习薄弱内容"),
    ("L8a_progress_report", "Checking progress after practice", "Compare the original learning score with the practice result and updated mastery status.", "比较原成绩、复习结果与掌握状态"),
    ("L9_requirements", "Applying learning to a project", "Turn a stakeholder's need into a measurable engineering requirement for the product.", "把学习应用于产品工程要求"),
    ("L10_diagnosis", "Testing an engineering decision", "Examine product-test evidence, identify the abnormal symptom and check the diagnostic decision.", "依据产品测试证据判断问题"),
    ("L11_learning_outcome", "Completing the learning cycle", "Complete the diagnosis practice and review the engineering conclusion.", "完成诊断练习并回顾工程结论"),
]


def stamp(frame: int) -> str:
    seconds = frame // 30
    return f"{seconds // 60:02d}:{seconds % 60:02d}"


def build():
    old = json.loads((REVISED / "manifest.json").read_text(encoding="utf-8-sig"))
    by_id = {clip["id"]: clip for clip in old["clips"]}
    captures = {}
    for table in (ORIGINAL / "captures.tsv", REVISED / "captures.tsv", OUT / "captures.tsv"):
        if table.exists():
            with table.open(encoding="utf-8-sig") as handle:
                for row in csv.reader(handle, delimiter="\t"):
                    if len(row) == 3:
                        # Recorder names contain sortable UTC timestamps. A copy
                        # of an older captures.tsv must not override a later take.
                        current = captures.get(row[0])
                        if current is None or Path(row[1]).name >= Path(current[0]).name:
                            captures[row[0]] = (row[1], int(row[2]))
    missing = [s[0] for s in SHOTS if s[0] not in by_id and s[0] not in captures]
    if missing:
        raise SystemExit("New recordings still required: " + ", ".join(missing))
    music_path = OUT / "music-settings.json"
    if not music_path.exists():
        raise SystemExit("Background music settings still required: " + str(music_path))
    music = json.loads(music_path.read_text(encoding="utf-8-sig"))
    OUT.mkdir(parents=True, exist_ok=True)
    clips, timeline, cursor = [], [], 0
    feature_numbers = {"GAME FEATURES": 0, "LEARNING FEATURES": 0}
    for shot_id, title, description, chinese in SHOTS:
        category = "GAME FEATURES" if shot_id.startswith("G") else "LEARNING FEATURES"
        feature_numbers[category] += 1
        if shot_id in by_id:
            source = by_id[shot_id]
            clip = {key: source[key] for key in ("path", "sourceFrameCount", "trimStartFrame", "trimEndFrame")}
            # Let the actual prerequisite explanation finish before the dashboard.
            if shot_id == "G6_reminder":
                clip["trimEndFrame"] = clip["sourceFrameCount"]
        else:
            path, seconds = captures[shot_id]
            clip = dict(path=path, sourceFrameCount=seconds * 30, trimStartFrame=0, trimEndFrame=seconds * 30)
        if not Path(clip["path"]).is_file():
            raise SystemExit("Recording does not exist: " + clip["path"])
        clip.update(id=shot_id, title=title, description=description, category=category,
                    sectionNumber=1 if category == "GAME FEATURES" else 2,
                    featureNumber=feature_numbers[category],
                    musicGain=float(music.get("clipMusicGain", {}).get(shot_id, 1.0)))
        clips.append(clip)
        end = cursor + clip["trimEndFrame"] - clip["trimStartFrame"]
        timeline.append(dict(id=shot_id, category=category, title=title, description=description,
                             chinese=chinese, firstFrame=cursor, endFrame=end))
        cursor = end
    manifest = dict(output="NovaTech_Game_and_Learning_Story.mp4", framesPerUpdate=8,
                    verifyOutput=True, writeSubtitles=False)
    manifest.update(music.get("manifest", {}))
    manifest["clips"] = clips
    target = OUT / "manifest.json"
    target.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    notes = ["NovaTech | Two feature journeys", "", "All explanations appear in the top feature panel.", ""]
    readme = ["NovaTech 游戏与学习两条展示故事", f"预计时长：{stamp(cursor)}；1920×1080，30 fps；{len(clips)} 段 Unity 游戏画面。",
              "先展示游戏旅程，再展示学习过程。所有英文说明整合在画面顶部；不添加独立字幕或 SGDA 标注。",
              "游戏故事：进入实习 → 熟悉操作 → 选择实验室 → 理解计分 → 完成审核 → 新的一天 → 后续任务 → 成绩单 → 证书。",
              "学习故事：检查理解 → PID 示例 → 应用和练习 → 反馈纠正 → 系统组装 → 定向复习 → 工程应用 → 完成诊断和回顾结果。",
              "这仍是不同独立录屏存档中的功能示例，不代表同一个角色连续完成所有步骤。画面中的原有角色、分数和天数未被改写。",
              "Game 中的 10/10 审核与实习后期 8/10 成绩单来自不同示例；用 Later in the internship 明示时间跳转，不将两者描述为同一次成绩变化。", ""]
    previous = None
    for row in timeline:
        if row["category"] != previous:
            previous = row["category"]
            heading = "第一部分：Game Features / 游戏旅程" if previous == "GAME FEATURES" else "第二部分：Learning Features / 学习过程"
            readme.extend([heading, ""])
            notes.extend([row["category"], ""])
        times = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}"
        readme.append(f"{times}  {row['chinese']}")
        notes.extend([f"{times}  {row['title']}", row["description"], ""])
    readme.extend(["", "分数介绍使用 concept_room_scoring 原生 Prefab，说明总分、尝试次数、通过与掌握规则。",
                   "大屏示例使用 pid_temperature_example 原生 Prefab，原先 sensor_temperature 片段不再使用。",
                   "保留游戏对白与音效，两部分连续使用项目原有 Cosy Memories 音乐，按 music-settings.json 混合并在讲话时降低音乐音量。",
                   "诊断展示从第一步跳到最终评估结果，中间步骤在镜头外真实完成；它是功能演示，不代表完整逐题实录。",
                   "manifest.json 保存精确素材、裁剪与混音设置；composition-report.json 保存最终验证结果。"])
    (OUT / "feature-notes.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    (OUT / "说明与时间轴.txt").write_text("\n".join(readme) + "\n", encoding="utf-8")
    (OUT / "timeline.json").write_text(json.dumps(timeline, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(manifest=str(target), clips=len(clips), seconds=cursor / 30,
                          gameFeatures=feature_numbers["GAME FEATURES"], learningFeatures=feature_numbers["LEARNING FEATURES"])))


if __name__ == "__main__":
    build()
