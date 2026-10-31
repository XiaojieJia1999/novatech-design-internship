import csv, json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'output/recordings/presentation-20261026'
SHOTS = [
 ('G1_purpose','Learning through an engineering internship','Purpose; Framing','For engineering and design learners: apply Industry 4.0 concepts to product development.'),
 ('G2_story','Your role at NovaTech','Fiction & Narrative; Purpose','A junior engineer internship connects two weeks of training with practical product development.'),
 ('G3_guide','Guidance for new players','Framing; Content & Information','The dashboard tutorial introduces tasks, learning goals and progress information.'),
 ('G4_navigation','Explore the workplace','Mechanics; Aesthetics & Graphics','Movement, location signs and animated entry cues guide players between areas.'),
 ('G5_flexible_choice','Choose your next concept lab','Mechanics; Framing','Select among unlocked Industry 4.0 labs and enter the next learning activity.'),
 ('G6_reminder','Prerequisites and next-step reminders','Mechanics; Content & Information','An unavailable project request explains the prerequisite and points to the next task.'),
 ('G6b_next_task','Keep the next task in view','Framing; Content & Information','The dashboard shows the current goal, its purpose and the next action after the request.'),
 ('L1_teaching','Learn with a mentor and visual explanations','Content & Information; Aesthetics & Graphics','Dialogue, diagrams and highlights explain how sensing, decisions and actions work together.'),
 ('L2_multiple_choice','Scenario-based multiple-choice questions','Mechanics; Content & Information','Choose an engineering answer and receive an explanation with points for the response.'),
 ('L3_matching','Match sensors to the properties they measure','Mechanics; Content & Information','Drag a measured-property card to the matching sensor, then submit the mapping.'),
 ('L4_sequence','Build a logical sequence','Mechanics; Content & Information','Reorder the steps of a control process and check the reasoning through feedback.'),
 ('L5_assembly','Build a temperature-control loop','Mechanics; Purpose','Connect modules into a temperature-control loop and submit the system for assessment.'),
 ('G7_pause_resume','Pause and resume an activity','Mechanics; Framing','Pause the current task and resume the same activity when ready.'),
 ('L6_feedback_correction','Use feedback to correct an answer','Mechanics; Content & Information','An incorrect match receives feedback; revising it produces a new assessment.'),
 ('L7_adaptive_questions','Questions respond to the learner','Mechanics; Content & Information','An incorrect answer leads to another question on the same concept; a correct answer moves on.'),
 ('L8b_targeted_review','Revisit a topic through targeted practice','Mechanics; Framing','Practise a selected topic through a focused learning activity.'),
 ('L8a_progress_report','Review learning progress','Content & Information; Mechanics','Compare full-learning scores with targeted-review results and updated mastery status.'),
 ('L9_requirements','Turn stakeholder needs into requirements','Purpose; Content & Information','Read a stakeholder statement, identify the need and select a measurable requirement.'),
 ('L10_diagnosis','Diagnose a design using test evidence','Purpose; Mechanics','Use the product-test evidence to choose a diagnosis and evaluate the response.'),
 ('G8_badge_review','Receive a reviewed result and a badge','Mechanics; Fiction & Narrative','Marry reviews the completed learning record and signs off the earned badge.'),
 ('G9_new_day','Continue on the next internship day','Fiction & Narrative; Mechanics','Completing the review advances the calendar and introduces the next working day.'),
 ('G10_certificate','Celebrate and export the internship result','Mechanics; Fiction & Narrative','The HR certificate records completion and can be exported as a printable PDF.'),
]
captures = {}
with (OUT/'captures.tsv').open(encoding='utf-8-sig') as f:
    for row in csv.reader(f,delimiter='\t'):
        if len(row) == 3: captures[row[0]] = (row[1], int(row[2]))
missing = [s[0] for s in SHOTS if s[0] not in captures]
if missing: raise SystemExit('Still required: '+', '.join(missing))
clips=[]
for shot in SHOTS:
    id,title,sgda,description=shot
    path,seconds=captures[id]
    end=seconds*30
    if id=='L5_assembly': end=13*30
    if id=='G8_badge_review': end=15*30
    if id=='G6_reminder': end=12*30
    start=3*30 if id=='G9_new_day' else 0
    clips.append(dict(id=id,path=path,title=title,sgda=sgda,description=description,
        category='GAME FEATURES' if id.startswith('G') else 'LEARNING FEATURES',
        sourceFrameCount=seconds*30,trimStartFrame=start,trimEndFrame=end))
manifest=dict(output='NovaTech_SGDA_Presentation.mp4',framesPerUpdate=8,verifyOutput=True,clips=clips)
(OUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(clips=len(clips),seconds=sum(c['trimEndFrame']-c['trimStartFrame'] for c in clips)/30)))
