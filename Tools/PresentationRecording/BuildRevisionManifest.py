"""Build the two-part revised presentation without replacing the original edit.

Run after recording G11_transcript and L1_visual_explanation. New captures may be
listed in either the original or revised captures.tsv. Existing recordings keep
the original verified trims; new recordings keep their complete frame range.
"""
from __future__ import annotations

import csv
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ORIGINAL = ROOT / "output/recordings/presentation-20261026"
OUT = ROOT / "output/recordings/presentation-20261027-revised"

# One contiguous game section, followed by one contiguous learning section.
# The text is the complete feature explanation shown above the gameplay.
SHOTS = [
    ("G1_purpose", "Engineering internship", "Apply Industry 4.0 concepts to product development in a game for engineering and design learners.", "学习目的与目标受众"),
    ("G2_story", "Your role at NovaTech", "Work as a junior engineer through two weeks of training and practical product development.", "实习角色与两周故事"),
    ("G3_guide", "Getting started", "The dashboard tutorial introduces the current tasks, learning goals and progress information.", "Dashboard 操作引导"),
    ("G4_navigation", "Navigation", "Move between workplaces using location signs, character movement and animated entry cues.", "办公室移动与场景导航"),
    ("G5_flexible_choice", "Choose your next lab", "Select an unlocked Industry 4.0 lab and enter its learning activities.", "实验室选择与进入"),
    ("G6_reminder", "Task prerequisites", "An unavailable project request explains what must be completed before the task can begin.", "任务先修条件与说明"),
    ("G6b_next_task", "Next-step guidance", "The dashboard keeps the current goal, its purpose and the next action in view.", "Dashboard 下一步提示"),
    ("G7_pause_resume", "Pause and resume", "Pause the timer and current activity, then resume the same task when ready.", "暂停计时并恢复当前活动"),
    ("G11_transcript", "Scores and transcript", "Review the module score, submodule results and topics that need further practice.", "正式成绩单与评分记录"),
    ("G8_badge_review", "Review and badges", "Marry reviews the completed learning record and signs off the earned badge.", "Marry 评审与获得徽章"),
    ("G9_new_day", "A new internship day", "Completing the review advances the calendar and introduces the next working day.", "新一天过渡与日历更新"),
    ("G10_certificate", "HR completion certificate", "Receive the internship completion certificate and export a printable PDF.", "HR 完成证书与 PDF 导出"),
    ("L1_visual_explanation", "Visual explanations", "Compare temperature sensors on the large teaching display, with highlights that follow the explanation.", "大屏温度传感器对比与同步高亮"),
    ("L2_multiple_choice", "Scenario-based questions", "Choose an engineering answer, then read the explanation and points awarded for the response.", "情境选择题与解释反馈"),
    ("L3_matching", "Drag-and-drop matching", "Drag each measured-property card to the correct sensor and submit the mapping.", "拖拽属性卡与传感器配对"),
    ("L4_sequence", "Sequencing", "Arrange the steps of a control process in order and check the reasoning through feedback.", "排列控制过程的顺序"),
    ("L5_assembly", "System assembly", "Connect modules into a temperature-control loop and submit the system for assessment.", "温控系统模块连接与评估"),
    ("L6_feedback_correction", "Feedback and correction", "Read the feedback on an incorrect match, revise the answer and submit it for a new assessment.", "错误反馈、修改与重新提交"),
    ("L7_adaptive_questions", "Responsive question flow", "A wrong answer leads to another question on the same concept; a correct answer moves on.", "同概念补题与正确后换概念"),
    ("L8b_targeted_review", "Targeted practice", "Revisit a selected topic through a focused learning activity.", "定向复习中的实际练习"),
    ("L8a_progress_report", "Learning progress", "Compare full-learning scores with targeted-review results and the updated mastery status.", "子模块原成绩、复习成绩与掌握状态"),
    ("L9_requirements", "From needs to requirements", "Read a stakeholder statement, identify the need and choose a measurable engineering requirement.", "利益相关者需求转化"),
    ("L10_diagnosis", "Evidence-based diagnosis", "Use product-test evidence to choose a diagnosis and evaluate the response.", "根据测试证据作出诊断"),
]


def stamp(frame: int) -> str:
    seconds = frame // 30
    return f"{seconds // 60:02d}:{seconds % 60:02d}"


def build():
    old = json.loads((ORIGINAL / "manifest.json").read_text(encoding="utf-8-sig"))
    by_id = {clip["id"]: clip for clip in old["clips"]}
    captures = {}
    for table in (ORIGINAL / "captures.tsv", OUT / "captures.tsv"):
        if table.exists():
            with table.open(encoding="utf-8-sig") as handle:
                for row in csv.reader(handle, delimiter="\t"):
                    if len(row) == 3:
                        captures[row[0]] = (row[1], int(row[2]))
    missing = [shot[0] for shot in SHOTS if shot[0] not in by_id and shot[0] not in captures]
    if missing:
        raise SystemExit("New recordings still required: " + ", ".join(missing))
    OUT.mkdir(parents=True, exist_ok=True)
    clips, timeline, cursor = [], [], 0
    feature_numbers = {"GAME FEATURES": 0, "LEARNING FEATURES": 0}
    for shot_id, title, description, chinese in SHOTS:
        category = "GAME FEATURES" if shot_id.startswith("G") else "LEARNING FEATURES"
        feature_numbers[category] += 1
        if shot_id in by_id:
            source = by_id[shot_id]
            clip = {key: source[key] for key in ("path", "sourceFrameCount", "trimStartFrame", "trimEndFrame")}
        else:
            path, seconds = captures[shot_id]
            clip = dict(path=path, sourceFrameCount=seconds * 30, trimStartFrame=0, trimEndFrame=seconds * 30)
        if not Path(clip["path"]).is_file():
            raise SystemExit("Recording does not exist: " + clip["path"])
        clip.update(id=shot_id, title=title, description=description, category=category,
                    sectionNumber=1 if category == "GAME FEATURES" else 2,
                    featureNumber=feature_numbers[category])
        clips.append(clip)
        end = cursor + clip["trimEndFrame"] - clip["trimStartFrame"]
        timeline.append(dict(id=shot_id, category=category, title=title, description=description,
                             chinese=chinese, firstFrame=cursor, endFrame=end))
        cursor = end
    manifest = dict(output="NovaTech_Game_and_Learning_Features.mp4", framesPerUpdate=8,
                    verifyOutput=True, writeSubtitles=False, clips=clips)
    target = OUT / "manifest.json"
    target.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    notes = ["NovaTech | Game Features & Learning Features", "", "All descriptions appear in the top feature panel.", ""]
    readme = ["NovaTech 游戏特点与学习特点展示", f"预计时长：{stamp(cursor)}；1920×1080，30 fps；{len(clips)} 段 Unity 游戏画面。",
              "先展示游戏特点，再展示学习特点。英文功能标题与说明整合在画面顶部；保留游戏原声。",
              "不叠加独立字幕，不输出会自动加载的同名 SRT。原版视频与原片均保留。",
              "这是来自不同独立录屏存档的功能合集，角色可能不同，不代表一个玩家连续通关。", ""]
    previous = None
    for row in timeline:
        if row["category"] != previous:
            previous = row["category"]
            heading = "第一部分：Game Features / 游戏特点" if previous == "GAME FEATURES" else "第二部分：Learning Features / 学习特点"
            readme.extend([heading, ""])
            notes.extend([row["category"], ""])
        times = f"{stamp(row['firstFrame'])} – {stamp(row['endFrame'])}"
        readme.append(f"{times}  {row['chinese']}")
        notes.extend([f"{times}  {row['title']}", row["description"], ""])
    readme.extend(["", "成绩单展示 Mechatronics 模块的真实正式成绩、子模块结果与待复习主题，不代表跨模块的游戏总成绩；学习进度片段另展示针对性复习结果。",
                   "Visual explanations 使用游戏现有 sensor_temperature 大屏教学 Prefab，对比 Thermocouple、RTD 和 Thermistor，并随原有讲解高亮。",
                   "manifest.json 包含最终素材路径、说明文字与精确剪辑帧；composition-report.json 记录编码与验证。"])
    (OUT / "feature-notes.txt").write_text("\n".join(notes) + "\n", encoding="utf-8")
    (OUT / "说明与时间轴.txt").write_text("\n".join(readme) + "\n", encoding="utf-8")
    (OUT / "timeline.json").write_text(json.dumps(timeline, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(manifest=str(target), clips=len(clips), seconds=cursor / 30,
                          gameFeatures=feature_numbers["GAME FEATURES"], learningFeatures=feature_numbers["LEARNING FEATURES"])))


if __name__ == "__main__":
    build()
