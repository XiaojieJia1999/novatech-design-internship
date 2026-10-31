# NovaTech Design Internship: Game Fact Pack for Thesis Section 5.3

[中文](../../zh/00_%E9%A1%B9%E7%9B%AE%E6%80%BB%E8%A7%88/%E8%AE%BA%E6%96%875.3%E5%86%99%E4%BD%9C%E8%B5%84%E6%96%99_%E4%BA%A4%E4%BA%92%E7%95%8C%E9%9D%A2%E4%B8%8E%E6%8A%80%E6%9C%AF%E5%AE%9E%E7%8E%B0.md) · **English**

This document organizes the game's design and implementation information from three perspectives—Interaction Design, User Interface Design, and Technical Architecture and Implementation—to support thesis writing and engineering checks.

The material comes from the Unity project's scene configuration, C# scripts, Yarn dialogue, JSON teaching content, and module documentation. “Implemented” means that the corresponding implementation exists in the project; it does not establish that the current version has completed full runtime acceptance, server checks, performance testing, or learning-effect evaluation. Research-version attribution and screenshot sources must be confirmed separately for thesis use.

Code and internal documentation support the implementation descriptions here; they are not experimental evidence of learning effectiveness. A local source index appears at the end.

## I. Game Context and Stage Roles

### 1. Game Identity and Task Environment

The game is called **NovaTech Design Internship**. Players act as engineering interns at NovaTech, moving between the company's main hall, concept-learning area, product-design area, and HR department. They receive tasks through NPC conversations, complete an onboarding knowledge check, Industry 4.0 concept learning, and product-design exercises, and finally obtain an internship-completion certificate.

Concept learning covers Mechatronics, IoT (Internet of Things), CPS (Cyber-Physical Systems), and Big Data. Each Lab combines concept explanations with applied activities such as situational judgments and system-structure assembly. Product design uses a single airport baggage-handling case to connect this knowledge with requirement analysis, function modeling, concept comparison, and testing/verification, emphasizing integrated application within a complete engineering project.

### 2. Application Scope of Levels 2–5 and Levels 6–10

Levels 2–5 go beyond remembering and understanding concepts. Players select sensors or technical methods for specific uses, identify module responsibilities, arrange processing sequences, and connect multiple components into a system that satisfies the task. Each Lab's final integrated challenge combines several topics within the domain, such as constructing a complete control loop or data-processing chain.

Levels 6–10 broaden this application around a complete engineering project. Starting from stakeholder concerns, players work through engineering requirements, overall functions and subfunctions, implementation methods and complete concepts, verification plans, and fault diagnosis, considering relationships among mechanical systems, control, communication, and data processing.

| Comparison | Levels 2–5: situational application and integration within a domain | Levels 6–10: integrated application across a whole project |
|---|---|---|
| Application object | A concept domain and a specific application system, such as a temperature-control loop, connected monitoring chain, or analytics platform | A shared airport baggage-handling case, including overall objectives, stakeholders, and engineering requirements from several perspectives |
| Applied activities | Situational selection, relationship matching, process ordering, module selection and connection, and integration of Lab knowledge in the final challenge | Translating requirements, decomposing and connecting functions, evaluating implementation methods, comparing complete concepts, planning tests, and diagnosis |
| Integration scope | Applying relevant knowledge to relatively defined technical problems, including constructing complete reference systems | Combining knowledge from multiple domains with product-design methods to coordinate system functions, constraints, concepts, and verification evidence |

Both stages involve knowledge application. Their main differences concern the scope of the application object, the relationships to coordinate, and the span of design decisions. System integration in Levels 2–5 provides a foundation for the later project. Levels 6–10 retain concept review, mentor explanations, and step-by-step guidance; they are not wholly open-ended, unsupported design activities.

### 3. Ten Learning Levels, Ten Narrative Working Days, and Seven Major Tasks

These three counts refer to different organizational layers:

| Layer | Current organization |
|---|---|
| Learning levels and badges | 1 onboarding level, 4 concept Labs, and 5 product-design levels: 10 sign-off/badge points in total |
| Internship narrative time | Two weeks and 10 working days; advances after a successful first sign-off without requiring a real day's wait |
| Dashboard major tasks | Intro Quiz, Concept Understanding, Project Introduction, Requirement Generation, Function Modeling, Concept Development, and Concept Test: 7 tasks |

Day 1 is the onboarding check. Days 2–5 cover the four concept Labs, whose order players may choose freely. Days 6–10 cover five sequentially unlocked product-design stages. All four concept Labs must be signed off before the product-design story can begin.

Current player-facing text mainly calls the concept-learning spaces **Labs**, while internal scene names still contain Room. This document uses “concept-learning laboratory” or “concept Lab” for these spaces.

### 4. Main NPC Roles

Nick guides the onboarding knowledge check. Concept mentors provide explanations, question guidance, and immediate feedback. Product-design mentors and stakeholders provide case descriptions, stakeholder statements, and expert explanations. Marry reviews stage results and confirms sign-offs. Sofia manages the HR ending and certificates.

These are authored in-game characters and rule-based flows. Marry's “review” is not manual approval by a real teacher, and NPC responses are not freely generated by a large language model at runtime.

Main sources: S01, S02, S03, S05–S11, C02, C03.

## II. 5.3.1 Interaction Design

### 2.1 Entering the Game, Choosing an Identity, and Exploring

At the start of a new game, players select one of five intern Avatars and confirm or edit their display name. This identity carries through to the scene character, dialogue portrait, Dashboard, transcripts, and final certificate. A custom name is personal display information, not online account registration.

The main activities use a keyboard and mouse: WASD or arrow keys move the two-dimensional character, while the mouse operates options, buttons, and task workspaces. The project also configures gamepad left-stick movement, but full gamepad support across every interface and learning task was not verified in this review.

Players move into an entrance or NPC interaction area, where triggers initiate dialogue, task instructions, and scene transitions, rather than using a universal E key to open doors or talk. Movement is restricted during dialogue to prevent walking away while speaking. Ordinary lines can advance with Enter or a click on empty space; questions and interactive workspaces use their relevant options or submit buttons.

Entering a space and starting formal training have different conditions. Some areas permit entry first, after which the room's mentor explains missing prerequisites and prevents formal training from starting.

### 2.2 Onboarding Check: Switching Predefined Questions Based on Performance

Nick guides the onboarding stage across the four core concepts. Each concept begins with a short explanation followed by three answer options. A correct answer advances to the next concept; an incorrect answer leads to another predefined question for that concept. Three incorrect answers mark it as needing review before moving on.

The current bank has three candidate questions per concept, 12 in total, but a player does not necessarily answer all 12 in one onboarding check. The count depends on the answer path. This mechanism switches predefined questions and branches according to performance; it does not generate questions with AI in real time.

For example, a mechatronics question asks whether it “focuses only on mechanical structures,” “combines mechanics, electronics, sensors, and control,” or “focuses only on software.” This turns understanding of a term into an explicit choice.

Each concept is worth up to 2.5 points: a correct first or second answer earns 2.5, a correct third answer earns 1.25, and three incorrect answers earn 0, for a total of 10. The onboarding badge requires strictly more than 6.25, unlike the 5-point pass threshold of later levels.

### 2.3 Levels 2–5: Concept Learning and Situational Application

The four concept Labs share a topic-based structure: an opening mentor/intern dialogue, a first-play explanation of scoring, explanations and exercises organized by learning submodule, and a final integrated challenge. Explanations may be divided into segments, with relevant tests inserted after the associated content rather than requiring the entire lesson to finish before any questions.

Applied activities appear throughout submodule exercises and final challenges. Situational questions ask players to make technical choices for a use case; final assembly tasks ask them to organize related components into complete reference structures. Examples from the four Labs include:

- **Mechatronics**: select sensors for operating conditions, then choose a setpoint input, temperature sensor, controller, and heater in the final challenge and connect them into a fryer temperature-control loop, applying the relationship between sensing, decision-making, and actuation.
- **IoT**: select sensors, an edge gateway, a network, the cloud, and a Dashboard; connect an uplink monitoring-data chain, then build a command path back to the machine through the cloud, network, and edge gateway. Device connectivity, data transmission, and remote operation form a bidirectional system.
- **CPS**: connect the physical process, sensors and ADC, microcontroller, and actuators and drivers into a feedback loop, with a clock/timer connected to the controller, applying sensing, computation, actuation, and timing knowledge. Configured variants include conveyor-oven temperature control and water-tank level control.
- **Big Data**: select and connect data sources, HDFS, Spark, a serving database, an analytics/machine-learning model, and Dashboard/Action into a reference batch-analytics chain, linking storage, processing, analysis, and use of results. Configured variants also cover maintenance and quality analytics.

All these tasks require selecting modules, excluding distractors, connecting ports, and submitting. They assess knowledge relationships and the application of knowledge to a situation or system structure. Submissions are checked against predefined relationships; no real equipment or engineering simulation runs.

The four minigame types require different operations:

| Type | Player action | Example in current content | System response |
|---|---|---|---|
| Multiple Choice | Read a question and choose an answer through Yarn options | Select an appropriate sensor or technical method for an application scenario | The mentor gives correctness feedback, then permits another attempt or proceeds according to the remaining attempts |
| Hotspot / Matching | Drag candidate cards from the left column to targets on the right, then submit all matches; Hotspot here is card matching | Encoder → Position, Thermocouple → Temperature, Load Cell → Force, LDR → Light | Checks pairings and displays feedback |
| Sequence | Drag cards or use up/down buttons to reorder them, then submit | Arrange Sense, Decide, Act | Compares the complete order, reports completion, and allows adjustment within remaining attempts |
| Assembly | Select parts from candidate modules and construct a structure through port connections | Build a fryer temperature-control loop with a setpoint, temperature sensor, controller, and heater while excluding unrelated modules | Validates module selection and connections, then returns a score and feedback |

Ordinary multiple-choice questions mainly use dialogue options. Other types use their matching, ordering, or assembly workspaces.

Each of the four current Labs is scored out of 10: ordinary exercises total 7 and the final integrated challenge 3, with at most three attempts per question. Concept multiple-choice questions award full credit on the first correct attempt, half on the second, and 0 even if the third is correct, while still allowing teaching to continue. Matching, ordering, and assembly award full credit on either of the first two correct attempts, half on the third, and 0 after three failures. Scoring differs by question type and stage.

Concept exercises have local alternative versions and can also obtain published question sets compatible with the current course from a configured question service. If a set is incompatible or unavailable, the entire session uses a local set; a resumed session retains its saved set. The question-management service supports authoring and publishing, including AI-assisted question creation. During gameplay, the game does not call a generation model to create questions in real time or freely generate them from personal profiles.

### 2.4 Levels 6–10: Integrated Application in Product Design

In the case, three check-in counters each have a local conveyor approximately four meters long. Baggage merges onto a shared conveyor before subsequent sorting, security screening, and transport. Tasks address merge collisions, baggage spacing, operating stability, status tracking, data recording, and fault handling.

The five design stages extend attention from specific technical problems within one domain to the complete baggage-handling system. Players consider how a choice meets system requirements and how mechanical transport, feedback control, connected tracking, and data analysis jointly serve project goals. Application includes requirement judgments, functional decomposition, concept tradeoffs, and verification decisions as well as module connection.

For example, preventing merge collisions involves both mechanical structures and control logic; passenger tracking updates involve communication and data processing; and comparing complete concepts requires checking throughput, spacing, and update timeliness together. Players participate through selection, checkboxes, connection, comparison, revision, and diagnosis, as detailed below.

#### Level 6: Project Introduction

Players read an illustrated project brief to understand the current system, objectives, and later development process, then answer five concept-recall questions, some allowing multiple selections, to identify which technical concepts address the engineering problems.

For example, “merging three counter baggage streams without collisions” maps to Mechatronics and CPS; “recurring fault diagnosis and performance analysis” maps to Big Data and IoT. Players must connect problems with concepts rather than simply repeat definitions.

Yarn dialogue connects the stages. Only concept-recall questions are scored; browsing the illustrated material earns no separate points. The five questions divide 10 points equally, with at most three attempts each. Fully correct answers on the first two attempts receive full credit, and on the third receive half. On the last attempt, a multiple-selection answer containing only omissions and no incorrect selections may receive partial credit under the scoring rules.

#### Level 7: Requirement Generation

Six stakeholders in a meeting room present 12 statements. Maya, Elena, Jonas, Ravi, Martin, and Omar represent airport operations, passengers, ground handling, maintenance, airlines, and security respectively. Statements from the same character appear consecutively.

For each statement, players select one of three candidate customer needs and one of three candidate engineering requirements, forming a “raw statement—customer need—engineering requirement” relationship. The system reports the correctness of the two selections separately and explains why engineering requirements must be measurable, verifiable, and avoid prematurely specifying an implementation.

For example, Maya describes uneven releases from the three baggage streams and congestion at the merge during peak periods. Corresponding engineering requirements include handling at least 3,000 bags per hour and maintaining at least 0.8 meters between 99% of adjacent bags. Elena describes passengers not seeing baggage status promptly; the corresponding requirement is that 99% of checkpoint status updates appear within 30 seconds.

This is a judgment among predefined options, not free-text requirements interpreted or reviewed by AI. The 12 statements divide 10 points equally, with at most three attempts each. Selecting both items correctly on either of the first two attempts earns full credit; doing so on the third earns half.

#### Level 8: Function Modeling

Players complete three tasks: choose a technology-neutral overall function, select necessary subfunctions from Physical, Control, and Data candidates, and complete a partially built function diagram.

The correct overall function in the first task is “Handle passenger baggage.” “A modern staff dashboard” is only an interface name, while “Complete automation with conveyors” prematurely specifies the implementation. The second task has 16 candidate subfunctions, 12 of them correct, including Receive baggage, Move baggage, Identify baggage, and Monitor operation.

The third task does not start from a blank canvas. The system supplies 16 locked, correct skeleton connections, and players add eight connections. They click an OUT followed by an IN to create a directed connection. Function blocks and boundary endpoints can be dragged to organize the layout, and player-added lines can be deleted with a right-click. The system assigns Material, Energy, and Signal/Data line styles; players are not currently required to classify flow types manually.

After submission, correct connections turn green and incorrect ones red, with feedback about function responsibilities and flow direction. Evaluation concerns the functional connection relationships, not the ordering of equivalent ports on the same block. A result page remains available for inspection and confirmation before finishing.

The three parts are worth 2, 4, and 4 points. The first two award half credit for a correct third attempt. Completing all connections correctly within three attempts earns 4 points; if still incomplete at the end, partial credit follows the proportion of correct connections.

#### Level 9: Concept Development

Players first identify feasible implementation methods for 12 subfunctions: four Physical, three Control, and five Data. Each subfunction offers four candidate methods; players must select every feasible method and exclude unsuitable ones.

For example, feasible methods for Receive baggage include a “photoelectric-sensor-controlled DC roller bed” and “gravity rollers with an electromagnetically released stop.” A method that runs only on fixed timing without arrival confirmation is unsuitable, because time alone cannot confirm that baggage handover has finished.

The system then displays a Morphological Box containing the two correct alternative methods for each subfunction: 12 rows and 24 feasible methods. Clicking Generate Concepts displays three complete, preauthored concepts: Local Feedback Conveyor, Connected Pneumatic Roller Network, and Balanced Hybrid Feedback System. Players compare them against 12 engineering requirements and the supplied performance evidence, then select one concept.

Comparison checks Fixed conditions first, Minimum thresholds second, and Desired items last. The expert concept is the third, Balanced Hybrid Feedback System. The three concepts leave six, one, and zero requirements unmet respectively.

Implementation-method judgments total 6 points, with at most three attempts per question and half credit for a correct third attempt. After the player submits a final concept, an expert explanation plays before the selected A, B, or C receives 1, 2, or 4 points respectively and the comparison report appears. Browsing concepts itself earns no points.

Although the interface calls the button Generate Concepts, the concepts are fixed teaching content. The Morphological Box also uses the correct configured methods rather than changing dynamically with the player's incorrect selections. The current activity is neither free product design nor generative-AI concept creation.

#### Level 10: Concept Test

For each of 12 engineering requirements, players select a test purpose, test method, evaluation metric, and pass criterion, choosing one of four candidates in each category. The system assembles these into a verification matrix, highlights unsuitable cells, and allows focused revision.

For the requirement of “at least 3,000 bags per hour, with 99% maintaining at least 0.8 meters of spacing,” for example, an appropriate test must measure both throughput and adjacent-bag spacing. The predefined test evidence then shown is 3,150 bags/hour, with 99.5% meeting the spacing requirement.

After the verification matrix, the game introduces a new peak-operation fault: baggage still moves normally, but some passengers cannot see tracking updates. Through six sequential single-choice diagnostic decisions, players inspect identification event logs, the tracking-database synchronization queue, and message-processing priorities, identify the congestion cause, then select a fix and view retest conclusions. The correct fix raises passenger-update priority and adds an overflow alarm; the supplied retest evidence reports a maximum delay of 22 seconds and no missing events.

The matrix awards up to 4 points according to the proportion of correct cells after the player's revision. Each of the six diagnostic questions allows only one submission, for 6 points in total. Incorrect answers receive expert evidence and continue along the correct teaching path. If the matrix still contains errors, the expert matrix is shown, but corrections supplied by the expert are not credited as player-earned points.

This level always uses expert Concept C. The test results, fault, fix, and retest above are presented through predefined teaching data and options, not by running a baggage-transport simulation or measuring real equipment. The 3,150 bags/hour and 22 seconds are evidence within the teaching case, not game-software performance or real engineering-test results.

#### What Actually Carries Across the Five Levels

The five levels share a narrative context, engineering requirements, and sequential eligibility, but each reads separately maintained teaching content. The next level does not automatically use the player's incorrect or incomplete previous answer as engineering input: function modeling uses standard requirements, concept development uses its own configuration, and concept testing always uses the expert concept.

This is a chain of product-design learning tasks connected by prerequisites around a common case. Integrated application lies in the player's use of multiple knowledge domains and design-stage questions around the same system, rather than automatic transfer of design artifacts from level to level in the software. Progress, scores, review, and unlock state pass across levels, and reports aggregate stage results.

### 2.5 Immediate Feedback, Mentor Review, and Stage Progression

Minigame feedback and stage review serve different purposes. Immediate feedback responds to the current answer or connection with errors, remaining attempts, or expert explanations. Marry's stage review establishes whether the level's result meets sign-off requirements and whether the story can continue.

Completing an unsigned level places its result in an awaiting-review state, and Next Step points to Marry in the current stage. Even when the score is insufficient, the player should view the review before retrying or proceeding to another permitted activity. Completing a task or meeting the score threshold without review does not automatically grant a first badge.

Marry's review location changes with the stage: Room1 for onboarding, the concept-learning hall for concepts, and the project area for product design. Her trigger objects outside the current stage are disabled, so the same character performs the appropriate area's review according to progress.

Levels 2–10 pass at 5/10, including exactly 5. Scores from 5 to below 8.5 are Good, and 8.5 or higher is Excellent. Level 1 follows the separate rule of strictly more than 6.25 described above. After review, failed concept training may be retried, or the player may first complete another unsigned concept Lab. All four concepts must be signed before product-design tasks begin in sequence.

The first successful sign-off awards a badge and advances the narrative date. Days 1–9 use fadeout, return to the main hall, date update, and fade-in to represent the next working day, with entrance and target blinking guiding the next action. After final technical sign-off on Day 10, no new working day begins; guidance instead directs the player out of the project area to HR to speak with Sofia and collect a certificate.

### 2.6 Replay, Pause, Review, and Resumption

Signed-off content can be replayed. A lower replay score does not revoke badges, reduce formal scores, or advance the internship date again. Full replays of signed-off Levels 1–5 do not require another mandatory Marry review. Levels 6–10 offer optional review, also without creating a new mandatory story barrier.

The pause button stops active timing and related animation, audio, and dialogue advancement. ESC during unfinished training opens an exit confirmation, allowing the player to stay. Dialogue History allows reviewing lines and selected answers that have already appeared, while audio settings manage speech and background music separately.

“Continue training” is not a complete snapshot of every mouse action. Leaving the onboarding check midway requires restarting it. Concept Labs resume at completed learning-submodule boundaries. Product-design activities resume at the beginning of the latest stable Step; Level 7 checkpoints each individual statement rather than an entire speaker. Selections or connections within a step that have not reached a checkpoint may need to be repeated. Product-design activities that have finished the minigame but remain in closing dialogue have separate closing-phase restoration.

Main sources: S01–S11, S13–S16, S19, S20, C02, C03.

## III. 5.3.2 User Interface Design

### 3.1 Task Entry and Navigation Information

The main menu displays the NovaTech Design Internship title against an image of a modern engineering-internship hall, design laboratory, conveyor prototype, and achievement display. The title and buttons are independent Unity UI elements, not baked into the background image.

The menu offers Continue, New Game, Load Game, Enter Editor, and Exit. With no save available, Continue and Load Game are gray and disabled. Enter Editor opens the backend question-management webpage in the system browser while the game remains on the main menu; it is not part of an ordinary learning task.

Load Game shows up to four save cards per page, with the player name, internship Day, badges, total score, current task, scene, and save time. Clicking a card loads it; deletion first opens a confirmation dialog, and pagination buttons browse further saves.

Initial identity setup presents five Avatar cards, a name field, and a confirmation button. Cards show portraits and character age/gender information; the input field has a distinct focus outline. This is a modal panel: it blocks character movement and dialogue advancement while open, preventing avatar selection from also triggering underlying activities.

The hall's dynamic calendar and the Dashboard show the current internship date, while Next Step gives a specific target. Blink guidance can continue from the “main-hall entrance” to a “specific target inside the area.” The onboarding tutorial uses a mask, highlights, and explanation cards to guide players through actually opening the Dashboard and then finding settings and dialogue history.

### 3.2 Presenting Dialogue and Teaching Content

Ordinary dialogue contains speaker information, lines, and options on a nearly opaque dark background that separates text from the scene. Character speech supplements subtitles rather than replacing them. The player's Avatar also appears in their own dialogue portrait.

The concept Labs' large teaching display includes a speaker, portrait, and subtitles on the left, alongside image/table content. Next and Hide/Show controls advance or temporarily collapse the teaching display. Hide/Show changes visual presentation; it does not automatically skip the entire learning segment.

Teaching content is more than subtitles beside static images. Some pages reveal diagrams and related explanations progressively, highlight relevant regions, or play topic animations in step with the current line. For example:

- The Mechatronics overview explains Sense, Decide, Act and the relationships among sensors, controllers, and actuators.
- Sensor topics combine example sensor images with selection-parameter tables.
- IoT protocol teaching uses packets moving along a process to explain communication relationships.
- Testing topics show step responses, setpoint ranges, and related metric plots.

Pages configure diagrams and animations for their respective topics rather than sharing identical content. Their effects on cognitive load or learning outcomes were not measured in this review.

### 3.3 Workspace Layout and Feedback

Workspaces are organized around their interaction objects rather than imposing one interface on every task:

- Matching separates candidate cards from targets and submits the completed relationships.
- Ordering offers both movable cards and up/down buttons, retaining two ways to adjust a sequence.
- Assembly separates candidate modules, the workspace, and port connections.
- Function modeling shows function blocks, the system boundary, inputs/outputs, and connections. Locked skeleton lines are blue, player-created lines black, and submitted correct/incorrect lines green/red. Material, Energy, and Signal/Data use different line styles, so connection status and flow type do not rely on the same visual encoding.
- Concept development places engineering requirements in a separate scrollable region alongside candidate-concept information for comparison. Method identification uses multiple selection; final-concept choice uses single selection. Submission highlights the feedback area.
- Concept testing collects the test plan into a verification matrix and marks revision locations directly within it, before presenting test evidence and diagnostic options.

Applicable minigame interfaces show attempts through prompts or red/gray heart icons. Normal Yarn multiple-choice questions provide mentor-dialogue feedback without those same heart icons. Attempt counts are activity-specific feedback, not a permanent global HUD field.

### 3.4 Current Activity, Overall Progress, and Completed Results

The interface distinguishes three information levels:

| Information level | Interface | Main content and purpose |
|---|---|---|
| Current activity | Training HUD | Current-run score, pass requirement, teaching/step progress, active time, correct submissions and submission accuracy, and the current submodule/Step |
| Overall internship | Dashboard and detail panels | Player information, total score, internship date, seven major tasks, goals, Why This Matters, Next Step, competency scores, learning states, and badges |
| Completed outcomes | Concept transcripts, product-design report, internship certificate | Scores, component results, review guidance, review status, and final-completion records for finished stages, available for viewing or export |

The HUD centers on the current activity, not the historical best score. Concept Labs express progress through submodules and teaching content; product design uses each level's Steps. Submission accuracy is correct formal submissions divided by all formal submissions. Before any submission, it shows a placeholder rather than an initial learning ability of 0%. Reading, clicking Next, or merely changing an option is not a formal submission.

The HUD can collapse or expand through the top HIDE HUD / SHOW HUD handle. It does not automatically hide when Yarn or the large teaching display appears. The submodule area initially shows the current item and “completed/total”; a plus button expands the list. DONE, NOW, and NEXT combine text with green, blue, and gray respectively. Long lists support the mouse wheel, dragging, and a scrollbar.

The Dashboard retains seven major tasks. Specific room actions, retries, or “see Marry” go into Next Step rather than turning the main-task title into every individual question. This presents a stable learning stage alongside the immediate action.

Dashboard details further separate competency scores, learning progress, and concept mastery. Competency scores cover ten tasks/abilities, using labels such as Onboarding Readiness, Requirement Analysis, and Verification Thinking. The concept-mastery panel shows submodule states, content needing review, and final integrated challenges for the four concepts. Some detail panels open, move, and close independently, revealing extra information on demand.

Learning states use labels such as Pending, Started, Awaiting Review, and Mastered. Unsigned badges remain translucent and display normally after sign-off. Mastered is a completion/mastery state calculated by system rules, not a real ability level established by independent measurement. Submodule Mastered and passing an entire Lab are also different scoring levels.

### 3.5 Detailed Contents of Transcripts, Reports, and Certificates

Concept transcripts open through the printer in the main-hall library. Players may choose the latest transcript or existing concept records. Content includes the Lab total, Submodule mastery, final integrated question, Marry feedback, completion time, and the NovaTech seal, with scrolling, close, and Save PDF controls. The main score, breakdown, feedback, and completion time use the latest complete learning attempt, with historical best listed separately. Older best-result details must not fill missing latest records.

The product-design report opens from the project area's status screen. It presents scores, Step results, and review items for five design stages and distinguishes Working Draft from Final Approved. An approval seal appears after all technical sign-offs. Its main body, breakdown, feedback, and completion time use the latest complete learning attempt, with historical best separately listed; the formal total and sign-off eligibility still retain the best record. Missing latest details are shown as unavailable rather than filled with historical best details. Targeted-review pass records matching the baseline may add REVIEW PASS, without rewriting full-learning scores.

HR provides four optional concept-module certificates and the final internship certificate. After Sofia's reception, players choose explicitly. Module certificates are collected independently according to each module's historical sign-off; the final certificate requires final technical approval. Collected modules can be viewed again or collected later after completing the game. Certificates include the player name and support PDF saving or returning to the list/hall. They are in-game completion records, not accreditation from a real educational institution.

These outcome interfaces display scores while retaining access to review and reflection. Their data comes from stage results and summaries; the current implementation does not include a complete record of every raw action or a full educational-analytics platform.

### 3.6 Auxiliary Controls

The side menu groups Dashboard, Settings, Dialogue History, and exit actions. Settings offers separate BGM/TTS toggles and volume sliders. Dialogue history scrolls through previously shown lines and player choices and follows the current save.

Pausing shows a full-screen PAUSED overlay with only RESUME available. Exiting an unfinished activity offers LEAVE / STAY.

Main sources: S02, S04, S10–S16, S19, S20.

## IV. 5.3.3 Technical Architecture and Implementation

### 4.1 Scenes, Shared State, and Character Control

The game is developed in Unity 6 and C#, with the current project using Unity 6000.3.6f1. Separate scenes host the main menu, company hall, concept-learning area, product-design area, individual training Labs, and HR. Activity interfaces are composed from Unity UI, TextMeshPro, scene objects, Prefabs, and related resources.

The main-hall GameScene also initializes shared objects during loading. GameScene2 hosts the concept-learning area, and GameSceneProject hosts the project area. Each training scene maintains its teaching content and activity control, while shared systems maintain player identity, tasks, scores, badges, cross-scene guidance, audio, and save state. Not all logic exists independently in every Lab.

The character module receives movement through Unity Input System, uses Rigidbody2D for two-dimensional movement and collision, and uses Animator to play animations based on moving/idle state and direction. Left/right facing reuses side animations through mirroring. Dialogue, pause, and avatar selection coordinate input restrictions to prevent conflicts between character actions and UI interaction.

### 4.2 Yarn and Room-Flow Collaboration

The dialogue system uses Yarn Spinner for authored teaching lines, player options, mentor feedback, and task branches. Unity supplies dialogue with the player name, task state, and score state, and responds to commands that trigger teaching displays, guidance, and activities.

Room-flow modules control the full activity order: check admission, choose between new training and resumption, play opening dialogue and any required scoring explanation, advance teaching and tests, record checkpoints, and save results and redirect guidance on completion. Yarn organizes narrative and dialogue, while room flow executes training phases and state. Together they connect explanation with interactive practice.

The four concept Labs use a common flow with different teaching submodules and questions. Because their activities differ, the five product-design levels use dedicated flows while sharing HUD, session, result, and persistence mechanisms. This reuses common learning rules while preserving distinctions among requirement judgments, function diagrams, concept comparisons, and verification matrices.

Subtitles, character speech, and dialogue history receive lines from the same dialogue flow. Teaching pages and highlights can also change with each line, coordinating sound, subtitles, and instructional visuals within that flow.

### 4.3 Teaching Content, Minigames, and Rule-Based Scoring

Structured JSON configures questions, candidates, correct matches, sequences, module connections, feedback, and point values. Concept courses retain built-in data and may use remote published sets that pass course-version and structural validation. Product-design stages use separately maintained dedicated content. Yarn stores dialogue and explanations; images, teaching pages, Prefabs, and animations supply visuals; Unity scripts read, present, and validate player submissions.

Concept Labs use shared choice, matching, ordering, and assembly mechanics for concept understanding, situational selection, and system assembly within a domain. Product design uses dedicated stage interactions for requirements, functions, concepts, and verification across the complete project. Minigames return completion state, scores, and submission statistics to the room flow before it proceeds to further teaching or results.

Teaching content and common execution logic are relatively separate, allowing authors to change questions, scores, feedback, or resources while retaining the main flow. The five product-design stages have independent data and dedicated controls. Some teaching pages, scoring explanations, and UI bindings reside in their respective scenes; not all content is concentrated in one configuration file.

Answer evaluation uses predefined correct relationships and activity-specific scoring rules. OpenAI does not score questions, interpret natural-language requirements, or generate product concepts. Function-modeling connections and concept-test results also follow teaching rules and configured data rather than a general engineering solver.

### 4.4 Scores, Review, Badges, and Save Restoration

The score system receives minigame and room results, saves the latest attempt, and establishes formal eligibility after the first passing Marry review. The Dashboard, task-prerequisite checks, and outcome reports read these states. Three events must be distinguished: completing an activity, viewing its review, and obtaining the first sign-off. They occur at different times.

The system separately stores the latest attempt and formal/best result. A low-scoring full replay of a signed-off level updates the latest attempt without reducing formal scores or revoking sign-off. Targeted review uses separate records and changes neither the latest full-learning attempt nor formal results. A higher score in a signed-off level can update the best record during result saving without another mandatory review. Equal scores may also update formal details and timestamps.

Saves use local JSON and separate slots, chiefly distinguishing:

- Global progress: current scene, player identity and position, story tasks, scores, and badges.
- In-progress activities: the current concept-learning submodule or product-design Step and associated session state.
- Completed results: latest/formal scores, component summaries, review, and sign-off records.
- Dialogue history: previously shown lines and player choices.

These files reside in Unity's local persistent-data directory. The server provides TTS and question management/published-set retrieval; player progress remains local. There is no implementation evidence for cloud saves, cross-device synchronization, or an online learning-account database.

Loading first selects a save slot and initializes shared managers through the main hall, then loads the target scene and restores global progress, player position, and results. Room flow waits for restoration before checking eligibility and starting dialogue. This sequence prevents false prerequisite failures while scores and badges have not yet been restored.

Checkpoint restoration also differs from live state. Concept Labs save phase checkpoints after complete learning submodules. Product design resumes at stable Step beginnings. It records live timing and submission state and writes periodically or when the application pauses, loses focus, or exits. Nevertheless, restoration may roll back selections, connections, scores, and submission statistics within the current Step that have not become a checkpoint; cumulative time is retained. A separate finishing state after minigame completion allows loading to resume closing dialogue rather than restarting the whole minigame.

This mechanism saves and restores teaching phases; it does not guarantee exact restoration of the last click. The onboarding check has no mid-run restoration mechanism at the same granularity.

Shared pause control coordinates time, dialogue advancement, audio, character animation, and teaching visuals. Active learning time does not increase while paused. Pause and persistence are related but distinct features; the concept Lab pause button does not create a new checkpoint.

### 4.5 Cloud TTS and Audio Support

The game supports cloud speech and Kokoro offline speech. In cloud mode, Unity requests speech from an Azure-hosted Python backend using Yarn lines and character information. The backend calls OpenAI Speech API and returns WAV audio. It uses FastAPI, with deployment configuration maintained in the relevant tool documentation. Offline mode uses Kokoro resources and caches in supported local environments. Characters have individual voice profiles; the player's voice is tied to the Avatar, with display name and voice identity handled separately.

The cloud code defaults to gpt-4o-mini-tts, which the server configuration may override. A code default does not establish the server's current model configuration.

The Unity client preloads lines likely to play next, and both client and backend cache generated audio. Identical content can reuse cached audio, and duplicate in-flight requests are coalesced. These measures aim to reduce repeated generation and waiting; specific latency or cost improvements were not measured in this review.

When cloud connectivity is absent, requests time out, or the service fails, speech can switch offline. With TTS disabled or unable to play, subtitles and dialogue can still continue, with typing feedback according to audio configuration. Background music fades between scenes and is lowered or stopped when entering designated training areas. Settings controls BGM and TTS toggles and volumes separately and saves local preferences.

Technical names must remain distinct. “Realtime TTS” is this project's module name; its backend actually calls OpenAI Speech API, not OpenAI Realtime API. Deployment on Azure does not imply Azure Speech Service. Current implementation evidence supports a Python TTS service on Azure, not hosting all game logic or a score database there.

Main sources: S02, S05–S09, S13, S16–S20, C01–C06.

## V. Content Scale and Additional Scoring Details

The following table describes the current local configuration. It is neither the number of questions actually completed by each participant nor user-study data.

| Concept Lab | Ordinary learning submodules | Final integrated challenges | Base test positions | Base question-type distribution |
|---|---:|---:|---:|---|
| Mechatronics | 7 | 1 | 18 | 14 choice, 2 matching, 1 ordering, 1 assembly |
| IoT | 8 | 1 | 17 | 10 choice, 3 matching, 3 ordering, 1 assembly |
| CPS | 13 | 1 | 22 | 13 choice, 6 matching, 2 ordering, 1 assembly |
| Big Data | 11 | 1 | 22 | 16 choice, 3 matching, 2 ordering, 1 assembly |
| Total | 39 | 4 | 79 | 53 choice, 14 matching, 8 ordering, 4 assembly |

“Base test positions” counts flow positions in the current training.json, including each Lab's final test, without expanding replay variants into separate positions. Submodules, test positions, answer attempts, and whole-session replays are different units.

The ordinary-submodule Mastered label has its own rule. For a submodule with a quiz and valid results, an accumulated score of at least 50% of that submodule's maximum is Mastered; below 50% is Needs Review. Final integrated questions appear separately and do not enter the ordinary-submodule mastery count. Submodules without ordinary quizzes are marked complete/mastered under system rules. This label is not an independent knowledge measure and belongs to a different scoring level from passing the entire Lab at “at least 5/10.”

## VI. Implementation Scope and Evidence Boundaries

- The current game is single-player with local progress and rule-driven NPCs. A development dependency in the package manifest does not establish multiplayer learning or an AI mentor.
- The ten narrative working days advance through sign-offs; ten real working days are not required. The Dashboard has only seven major tasks.
- The onboarding bank contains 12 candidate questions, not a fixed 12 questions in every check.
- Levels 2–5 already include situational application and system integration within a domain. Levels 6–10 emphasize integrated application across a complete engineering project. Both include explanations and applied activities.
- Concept Labs can be chosen in any order, but unresolved first-review results restrict starting new formal activities.
- First completion, first review, and first passing sign-off must be distinguished. Reviewing signed-off content does not recreate the same mandatory story review.
- The four concept minigame types do not share identical retry deductions. Concept Test diagnostic questions permit one submission each.
- Hotspot means card matching. Function Modeling completes a partially built diagram rather than drawing freely from a blank canvas.
- Product design mainly uses predefined options and structured actions. There is no implementation for freely entering engineering requirements and having a model automatically review them.
- Generate Concepts displays fixed concepts. Later stages do not dynamically inherit player-created design artifacts.
- Concept Test uses a fixed expert concept and predefined evidence, not a physics simulation. Case throughput and latency cannot be treated as game-performance test data.
- Cloud TTS calls OpenAI Speech API, with a separate Kokoro offline path. The server also supports question management and published-set retrieval. There is no implementation evidence for cloud saves or Azure Speech Service.
- Documented client capacity, rate-limit configuration, or cache objectives do not establish measured concurrency, latency, or stability.
- Pause, live HUD, periodic disk writes, and recoverable checkpoints are different concepts; exact recovery of arbitrary operations is not guaranteed.
- Game scores, submission accuracy, and Mastered states cannot replace pre/post-tests, usability scales, or evidence of learning effects.
- This material contains no participant counts, experiment durations, evaluation results, or pilot-change history, and does not establish the current project's correspondence with the research version.

## VII. Local Implementation Source Index

The following links point to local project files for implementation checking. They are local technical sources, not academic literature on educational theory or learning effectiveness.

### Design and Feature Documentation

- S01: [Story flow: tasks, the ten-day internship, Marry, unlocking, and replay](story-and-learning-flow.md)
- S02: [HR ending and NPC architecture](hr-and-npc-architecture.md). See S01 and S03 for date transitions.
- S03: [End-of-day fadeout and date transitions](../11-ui-and-interaction/end-of-day-transition.md)
- S04: [Player Avatar selection](../11-ui-and-interaction/avatar-selection.md)
- S05: [Onboarding question branches](adaptive-question-flow.md)
- S06: [Level 2–5 training rooms, teaching, and HUD](../05-concept-learning/concept-learning-implementation.md)
- S07: [Project Introduction](../product-design/01-project-introduction/implementation.md)
- S08: [Requirement Generation](../product-design/02-requirement-generation/implementation.md)
- S09: [Function Modeling](../product-design/03-function-modeling/implementation.md)
- S10: [Concept Development](../product-design/04-concept-development/implementation.md)
- S11: [Concept Test data and dialogue boundaries](../product-design/05-concept-test/data-and-dialogue-boundaries.md)
- S12: [Badges, scores, and Dashboard](../12-configuration-and-data/badges-and-scores.md)
- S13: [Level 6–10 persistence, restoration, review, and project report](../product-design/product-design-persistence.md)
- S14: [Concept-learning result feedback and transcripts](../05-concept-learning/results-feedback-and-transcripts.md)
- S15: [Yarn dialogue UI style](../10-dialogue/yarn-dialogue-ui.md); [main-menu branding](../12-configuration-and-data/main-menu-branding.md); [main-menu buttons](../12-configuration-and-data/main-menu-buttons.md)
- S16: [Local save and load](../12-configuration-and-data/save-and-load.md)
- S17: [Dialogue TTS](../10-dialogue/dialogue-tts.md)
- S18: [Python TTS backend and Azure deployment](../91-tools/python-backend.md)
- S19: [Dialogue history](../10-dialogue/dialogue-history.md); [dialogue advancement](../10-dialogue/dialogue-advance-input.md)
- S20: [Side menu](../11-ui-and-interaction/side-menu-and-dashboard.md); [directional animation](../11-ui-and-interaction/avatar-directional-animation.md)

### Key Code and Content Configuration

- C01, platform and input: [Unity version](../../../ProjectSettings/ProjectVersion.txt), [dependency configuration](../../../Packages/manifest.json), [character control](../../../Assets/Scripts/Player/PlayerController2D.cs), [input mappings](../../../Assets/Settings/InputSystem_Actions.inputactions).
- C02, concept teaching: [onboarding questions](../../../Assets/Resources/Questions/questions.json), [onboarding runtime logic](../../../Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs), [concept-task configuration](../../../Assets/Resources/Training/training.json), [concept-room flow](../../../Assets/Scripts/Training/ConceptLearning/Session/RoomSessionCoordinator.cs).
- C03, product case: [project introduction](../../../Assets/Resources/ProductDesign/project_introduction.json), [requirement generation](../../../Assets/Resources/ProductDesign/requirement_generation.json), [function modeling](../../../Assets/Resources/ProductDesign/function_modeling.json), [concept development](../../../Assets/Resources/ProductDesign/concept_development.json), [concept testing](../../../Assets/Resources/ProductDesign/concept_test.json).
- C04, results and restoration: [concept results](../../../Assets/Scripts/Training/ConceptLearning/Results/ConceptRoomResultsPersistence.cs), [product-design results](../../../Assets/Scripts/Training/ProductDesign/Results/ProductDesignResultsPersistence.cs), [product-design sessions](../../../Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionRuntime.cs), [load coordination](../../../Assets/Scripts/SaveSystem/GameSaveService.cs), [save slots](../../../Assets/Scripts/SaveSystem/SaveSlotManager.cs).
- C05, speech: [Unity TTS requests, caching, and preloading](../../../Assets/Scripts/Audio/DialogueTtsController.cs), [Python backend and Speech API calls](../../../Tools/TTSBackendPython/app.py).
- C06, audio and pause: [background-music switching](../../../Assets/Scripts/Audio/BackgroundMusicSceneController.cs), [audio settings](../../../Assets/Scripts/Audio/GameAudioSettingsPanel.cs), [shared pause control](../../../Assets/Scripts/Training/Shared/Runtime/ConceptRoomPauseController.cs).
