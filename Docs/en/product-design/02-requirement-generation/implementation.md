# Requirement Generation Room

[中文](../../../zh/%E4%BA%A7%E5%93%81%E8%AE%BE%E8%AE%A1%E5%85%B3%E5%8D%A1/02_RequirementGenerationRoom/RequirementGeneration%E5%9C%BA%E6%99%AF%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Features

The Requirement Generation room trains players to turn a stakeholder statement into a customer need, then into a measurable, verifiable, technology-neutral engineering requirement. Project-specific stakeholder name, role, statement, priority, Level 2-5 tags, need, requirement, and feedback are read from `Assets/Resources/ProductDesign/requirement_generation.json`. Yarn retains only opening, prerequisite, generic stakeholder-statement, and closing guidance, without hard-coding project facts such as airports or baggage transport. Correct requirements specify outcomes, metrics, boundary conditions, and verification evidence, without naming components, protocols, algorithms, data platforms, or physical implementations.

## Scene

Assets/Scenes/ConferenceRoom.unity. The scene already binds the meeting-room background, six stakeholders, RequirementGenerationPanel, Yarn Dialogue System, and runtime coordinator.

## Scripts

- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationOptionCard.cs
- Assets/Scripts/Training/ProductDesign/UI/ProductDesignIllustrationView.cs
- Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs
- Assets/Editor/SetupProductDesignSession.cs
- Assets/Editor/UpgradeRequirementGenerationWorkspace.cs
- Assets/Editor/Tests/RequirementGenerationWorkspaceValidation.cs

## Component responsibilities

| Script | Overall function |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs | Coordinate Yarn dialogue, JSON loading, stakeholder-variable injection, and minigame flow in the Requirement Generation room. |
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationMinigameController.cs | Control selection from stakeholder statement to need and requirement, feedback, scoring, and progression. |
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs | Define data structures corresponding to the Requirement Generation JSON. |
| Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs | Reuse concept-room red/gray attempt hearts and wrong-answer sound. |
| Assets\Editor\SetupProductDesignSession.cs | Create and bind AttemptsText and AttemptsHeartDisplay in the scene, saving the three-attempt, 10-point-total, and option-shuffle configuration. |

## Runtime flow

Entering ConferenceRoom first checks requiredPreviousBadgeNumber, which requires the Project Introduction badge by default. If it is missing, ProductDesignPrerequisiteGuard writes a missing-prerequisite message to Next Step, plays ProductDesign_Requirement_PrerequisiteMissing, and stops the room, without changing InternshipTaskPanel. After the check passes, opening dialogue plays. Mentor first reminds the player that they learned Mechatronics, IoT, CPS, and Big Data over the preceding days and can now apply that knowledge to stakeholder situations. The opening then explains the acceptance meaning of Fixed Requirement, Minimum Requirement, and Desired Demand, emphasizing that the final requirement must remain measurable and technology-neutral. The first initial session plays `ProductDesign_Requirement_ScoringExplanation` after the opening, and the first stakeholder statement cannot appear until the explanation finishes. GameManager.SetDashboardTaskById("requirement_generation") then keeps the Task Panel on Requirement Generation. Before each statement, ProductDesignSessionCoordinator reads stakeholderName, role, and statement from requirement_generation.json, writes Yarn variables `$requirementStakeholderName`, `$requirementStakeholderRole`, `$requirementStakeholderIntro`, and `$requirementStakeholderStatement`, then plays generic Yarn node ProductDesign_Requirement_StakeholderStatement. Statements by the same stakeholder are adjacent; only their first statement includes a self-introduction, while later statements continue directly. Minigame progress and HUD both use `Statement x/12`. The next statement by the same person shows `Next Statement`; changing people shows `Next Speaker`. Players select one need and one requirement for each statement, then receive immediate feedback and points on submission. After all statements, closing dialogue plays, results are saved, and the player is directed back to Marry in GameSceneProject for feedback. The Task Panel advances to Function Modeling only once the result meets the badge threshold and Marry successfully signs it off.

## Scoring explanation and first-time trigger

`ProductDesign_Requirement_ScoringExplanation` explains that 12 stakeholder statements share 10 points equally, each worth `10 / 12`. Each allows three attempts: a correct first or second attempt earns full credit, a correct third attempt earns half, and failure to complete within three earns 0. Fixed, Minimum, and Desired priority do not change question weights in this Lab.

`ConferenceRoom` directly saves this level's scoring Canvas / Host and fixed content. `ProductDesignSessionCoordinator.scoringExplanationHost` explicitly binds that scene Host; text and layout can be adjusted independently here. See [First-time scoring explanation and session rules](../product-design-persistence.md#first-time-scoring-explanation-linear-formal-flow) for one-time playback conditions, Mentor/You synchronization, Next and Hide/Show behavior, the `>= 5/10` whole-level pass rule, and the `>= 50%` per-item mastery rule.

## Teaching dialogue in targeted review

`requirement_conversion` is one review unit containing all 12 stakeholder statements. `ProductDesignSessionCoordinator.RunTargetedReviewContent` first plays the Inspector-bound `ProductDesign_Requirement_Open`. For each statement it then hides the panel, prepares the current question, injects the role and statement from JSON, plays that statement's Yarn, and shows options. A person's second statement does not repeat their self-introduction. Review continues to use the scene's `playStakeholderStatementsBeforePanel` switch and JSON `speakerYarnNode`; statement dialogue is currently enabled in the scene.

`RequirementGenerationMinigameController.AwaitTargetedReviewDialogue` is a runtime property saved neither to the scene nor to saves. Only that callback enables it for its lifetime, allowing `StatementTransitionRequested` to be handled by the coordinator during review as well. When dialogue ends, choices appear directly without an extra statement preview requiring Continue. Reviews using the controller directly without a dialogue coordinator, and existing validation, retain the original text preview. The callback's `finally` unsubscribes events and clears the wait flag; `EndTargetedReview` also clears it. Shared `ProductDesignReviewDialogueScope` manages dialogue cancellation. Switching units waits for old Yarn, speech, and presenters to finish so old statements cannot interfere with new practice.

Review does not call the formal flow's `CommitCheckpoint`, first-time scoring explanation, or level-ending Marry submission flow. Verify that all 12 statements play once, each of the six stakeholders introduces themselves once, and the option panel remains hidden during dialogue so repeated clicks cannot skip questions. Switching/re-entering midway restarts from the first statement; formal scores and session files must remain unchanged.

## Verification points

Opening Yarn must explicitly mention the player's earlier Mechatronics, IoT, CPS, and Big Data learning and correctly explain Fixed Requirement, Minimum Requirement, and Desired Demand in order. Opening and closing Yarn discuss only the Requirement Generation process and contain no case-specific airport, baggage, or conveyor facts. A fresh session plays scoring explanation once after Opening, and the first stakeholder statement waits until it finishes. The scene must contain only one directly saved scoring Canvas / Host, with no scoring Prefab, `ConceptTeachingSystem`, or runtime clone. Next advances directly, Hide/Show does not advance dialogue, and mentor/You portraits and text switch line by line. Completion state must not be written before the full node ends. Once viewed completely, continuing or replaying must not show it again; leaving midway should cause replay. Stakeholder statements use the generic Yarn node, with names, roles, and lines from requirement_generation.json. Maya, Elena, Jonas, Ravi, Martin, and Omar each have two adjacent statements; verify one introduction per person. Also verify panel buttons, option generation, correct/incorrect feedback, score writes, and scene-return guidance. Without the Project Introduction badge, the minigame must not start, and Dashboard Next Step must ask the player to complete Project Introduction without changing Task Panel to Locked. Failure or pending Marry feedback keeps Task Panel on Requirement Generation.

## Level 2-5 tags and priority classification

`industry40Tags` uses a strictly controlled vocabulary allowing only `Mechatronics`, `IoT`, `CPS`, and `Big Data`. `priority` permits only these three complete strings:

- `Fixed Requirement`: its absence makes the solution unacceptable; exceeding it adds no extra value.
- `Minimum Requirement`: an explicit threshold must be met, with performance continuing to improve beyond the threshold.
- `Desired Demand`: achieving it benefits solution comparison, but its absence does not eliminate a solution.

Before starting the minigame, runtime validates that every statement has at least one legal tag and one of those priorities. Each `correctRequirementIds` reference must also resolve to a nonempty requirement option, and correct requirement text must be at most 160 characters. Each statement has exactly three requirement options and one correct answer. The system ranks the correct answer's text length within its question and requires counts across shortest, middle, and longest ranks to differ by no more than 1 for the whole set. Equal lengths between a correct answer and a distractor are also rejected. Out-of-range values, missing references, excess length, or unbalanced length ranks log an error and stop startup to prevent classification and option-content drift.

The current 12 statements are distributed as follows:

| Stakeholder | Statement ID | Tags | Priority |
|---|---|---|---|
| Maya / Airport Operations Manager | `ops_peak_throughput` | Mechatronics, CPS | Minimum Requirement |
| Maya / Airport Operations Manager | `ops_bottleneck_analysis` | IoT, Big Data | Desired Demand |
| Elena / Passenger Representative | `passenger_tracking_transparency` | IoT | Minimum Requirement |
| Elena / Passenger Representative | `passenger_delay_guidance` | IoT | Desired Demand |
| Jonas / Baggage Handler | `handler_ergonomics` | Mechatronics | Minimum Requirement |
| Jonas / Baggage Handler | `handler_jam_interlock` | Mechatronics, CPS | Fixed Requirement |
| Ravi / Maintenance Engineer | `maintenance_fault_location` | IoT, CPS | Minimum Requirement |
| Ravi / Maintenance Engineer | `maintenance_failure_prediction` | IoT, Big Data | Desired Demand |
| Martin / Airline Representative | `airline_misrouting` | IoT, CPS | Minimum Requirement |
| Martin / Airline Representative | `airline_route_data_gate` | IoT, CPS | Fixed Requirement |
| Omar / Security Officer | `security_traceability` | IoT, Big Data | Fixed Requirement |
| Omar / Security Officer | `security_isolation_time` | Mechatronics, IoT, CPS | Minimum Requirement |

Coverage totals are 3 Fixed Requirements, 6 Minimum Requirements, and 3 Desired Demands; tags cover Mechatronics 4 times, IoT 9, CPS 6, and Big Data 3. Security custody traceability and isolation time are separate statements because the former is a nonnegotiable Fixed Requirement and the latter is a faster-is-better Minimum Requirement; they cannot share a priority.

To reduce reading load, all 36 requirement options in the 12 sets use shorter, more direct English sentences. Correct options retain only the object, condition, key threshold, and outcome that must be verified, without specifying components, protocols, algorithms, or implementation. Correct requirements currently contain 103-129 characters, and all options contain 68-143. To prevent guessing by length, the 12 correct requirements retain a balanced rank distribution of `Shortest = 4`, `Middle = 4`, `Longest = 4`; shortening sentences does not make correct options consistently longest. The same 12 correct texts are synchronized to `function_modeling.json.requirements`, ensuring Level 8 receives consistent, understandable requirement outputs.

## Scene bindings

Fixed UI in ConferenceRoom already exists as scene objects. Runtime only clones option templates, updates text, and handles submissions; it does not depend on Editor tool execution.

## Integrated illustrated panel (Level 7)

`RequirementWorkspace` combines formerly scattered fixed text and options into native scene UI. The header retains project title, `Statement x/12`, and attempt hearts. The scrolling body shows role identity, priority / concept tags, a problem-scene image and one complete statement, side-by-side Customer need / Engineering requirement three-option cards, and post-submission feedback. One primary action button stays fixed at the bottom. During selection it shows Submit; after resolution, existing logic shows Next Statement, Next Speaker, or Finish. Native layout controls the heart container's actual icon sizes, and the title bar reserves width for the configured three hearts and spacing. Option-card radio circles are dark for visibility on both light and selected backgrounds. Existing room, Yarn system, scoring explanation, and Marry ending-flow bindings are retained.

Image references come from optional `imageResourcePath` and `imageTitle` on each `StakeholderStatementData`. The current 12 statements each map to `Assets/Resources/ProductDesign/RequirementGenerationVisuals/<statementId>.png`, with extension-free Resources paths. Replacing a project requires replacing JSON text and resources together; code has no role- or scene-specific branches. Existing `avatarSpritePath` remains compatible, while role identity uses a clear name-and-position area. Images describe only the problem observed by the stakeholder and must not reveal correct options, uniquely correct thresholds, or specific implementation solutions. If an image is missing, its space and Enlarge collapse together while the statement remains readable.

Artwork maintenance sources are in `DesignReferences/Level67Visuals/manifest.json`. Its 12 `level = 7` records maintain diagram type, labels, and resource path by `statementId`. Editable SVGs are `DesignReferences/Level67Visuals/svg/<statementId>.svg`. The 12 runtime PNGs are uniformly 1280 × 720 and imported as Sprites. Current `.meta` files retain `Multiple` mode with one full-image slice, verified loadable by `Resources.Load<Sprite>`. Keep `.meta` when replacing PNGs at the same path and dimensions. If dimensions change, adjust full-image slice bounds too. New replacements should use `Sprite (2D and UI)` / `Single` to avoid splitting one diagram into pieces. `level7-contact-sheet.png` provides a quick view of the set's meaning and layout.

The offline generator is `Tools/Level67Visuals/render-visuals.cjs`, requiring Node.js and `sharp`. Running `node Tools/Level67Visuals/render-visuals.cjs` regenerates Level 6/7 SVGs, PNGs, and contact sheets from the manifest. Edit labels in the manifest first. SVGs also support manual vector edits, but rerunning the generator overwrites exported SVGs, so lasting layout edits must be reflected in the generator. `node Tools/Level67Visuals/validate-assets.cjs` checks paths, PNG dimensions, SVG coverage, and question/scoring-data integrity against the visual-migration baseline in `LocalBackups/Level67VisualUpgrade_20261006`, then writes `DesignReferences/Level67Visuals/asset-validation.json`. After replacing project content, update the corresponding baseline rather than bypassing question-content difference checks.

`Enlarge` occupies a separate button position on the statement title row without covering image labels or explanations. It opens a separate image overlay containing only the image name, image, and Close, without repeating body text, options, or feedback. `ProductDesignIllustrationView` loads and enlarges images; `RequirementGenerationWorkspaceView` only switches views and scroll position, holding no scoring state. Existing controllers and coordinators continue managing answers, random order, half credit on the third attempt, ID-based selections in sessions, and all 12 formal/review Yarn dialogues. Retry feedback does not reveal unselected correct answers early; revelation after all three attempts remains unchanged.

This level adds no `metric` or `verificationMethod` column. Those historical data fields remain, but the Level 7 panel handles only statements, customer needs, and engineering requirements, retaining measurable conditions already in requirement text. Level 10 test design still uses its own content data.

`RequirementGenerationOptionCard` implements Unity `ILayoutElement`. After the parent layout determines actual column width, it measures natural text heights for all six active options in both columns, including card padding and minimum height, then uses the largest as this page's shared card height so all three rows align across columns. Every layout pass recalculates from current text and actual width. Cards can shrink after a question change, shorter text, or a wider window; hidden templates and disabled options from the previous question do not participate. Defaults are 32 for body text and bold 38 for titles; equal heights are not achieved by shrinking text. One `ScrollRect` contains the complete body, the bottom button remains fixed, and submission scrolls to feedback. Body padding, column gap, image height, option font size, and card padding are scene-adjustable without runtime-code changes. `UpgradeRequirementGenerationWorkspace.UpgradeOpenScene()` migrates only the panel of the already open ConferenceRoom and neither opens nor saves scenes. Repeated runs preserve migrated Inspector adjustments. `RepairExistingOpenScene()` performs local visual repairs on an installed workspace, changing only the attempt-icon container, radio contrast, and enlargement-button position without rebuilding panel or room. `SetupProductDesignSession` retains nested references in migrated panels and installs the same workspace after new binding, avoiding restoration of the old flat layout.

The validation entry point is `Tools/Training/Validate Level 7 Illustrated Workspace`. In a disposable preview scene it visits all 12 questions, checking every JSON image reference, three-choice layout, enlargement without changing answer state, missing-image collapse, incorrect attempts, third-attempt half credit, answered-checkpoint restoration, and the 12-question total. It generates first-question, feedback, and 720p long-statement previews for inspection without writing formal saves. Review dialogue still uses existing `ProductReviewDialogueValidation` / `ProductTargetedReviewValidation` flows. Editor image checks do not replace a complete actual Yarn interaction walkthrough in Play Mode.

## Attempts, scoring, and option order for each statement

`requirement_generation.json` currently contains 12 stakeholder statements, with the whole minigame fixed at 10 points. Equal weighting across 12 statements gives each a standard value of `10 / 12`. Correct answers on attempt 1 or 2 earn full credit, about 0.83 points; attempt 3 earns half, about 0.42. Three failures earn 0 for that statement and reveal the correct options. Accumulation and persistence use float, while panel feedback shows two decimal places. If all 12 questions are correct within the first two attempts, the final score is clamped to exactly 10. Priority currently supports requirement classification and later design judgment; it does not alter knowledge-training points per question in this room.

Each statement independently allows 3 submissions. Moving to the next resets attempt state, including flows with scene `skipStatementPreview` enabled that enter options directly. On entering a statement, customer-need and engineering-requirement options are separately Fisher-Yates shuffled in copied lists. The original `requirement_generation.json` data is not modified, and correctness is still determined by `needId` and `requirementId`. With `shuffleOptions` enabled, a result identical to JSON's original order is shuffled again so the displayed order actually changes, avoiding the ordering bias of a fixed swap. Different statements or playthroughs can still randomly produce the same nonoriginal permutation; this is normal.

`ConferenceRoom/Canvas/RequirementGenerationPanel/RequirementWorkspace/Header/AttemptsText` is the scene-editable attempt-UI anchor bound to `AttemptsHeartDisplay`. The panel's upper right shows 3 hearts: remaining attempts are red, and attempts consumed by wrong answers turn gray. A correct answer does not consume another heart, so a correct third attempt keeps the last red heart. Hearts use `Assets/Resources/Training/UI/attempt_heart.png`, and wrong answers play `Assets/Resources/Training/Audio/heart_break_glass.ogg`. `heartSize`, `heartSpacing`, red/gray colors, Sprite, sound, and volume are adjustable in the Inspector.

To rebuild or rebind this configuration, run Unity menu `Tools/Product Design/Setup Requirement Generation Attempts UI`. It saves `maxTotalScore = 10`, `thirdAttemptScoreMultiplier = 0.5`, `maxAttemptsPerStatement = 3`, and `shuffleOptions = true`. Verify each statement: entry shows 3 red hearts; the first and second wrong answers leave 2 and 1; a third wrong answer makes all gray and reveals answers; two wrong answers followed by a correct third add about 0.42 points. The next statement restores 3 red hearts and reshuffles both option groups. All 12 answered for full credit yield 10/10.

## Selection UI aligned with Level2 styling

Each stakeholder statement in Requirement Generation requires selecting 1 customer need and 1 engineering requirement. `RequirementGenerationMinigameController` first shuffles both groups separately, then `ProductDesignMiniGameUi` prefixes cloned `NeedOption_*` and `RequirementOption_*` with radio dots `●`, retaining single-selection logic: only one option in each column can be selected.

The minigame root panel, `SubmitButton`, and `NextButton` use the Level2 concept-room minigame's opaque dark-panel and blue-action-button styles. Normal TMP text and button text are raised to a projection-readable minimum. Correct requirement text is capped at 160 characters in data. In the new panel, `RequirementGenerationOptionCard` measures text against actual column width; options default to size 32 and share the maximum height required by the current page's six options, growing or shrinking together. Longer content scrolls in the body rather than shrinking text to 18. `textSize`, horizontal/vertical padding, and minimum card height can be adjusted on scene option templates in the Inspector. In ConferenceRoom, verify that the longest Fixed Requirement and Minimum Requirement stay inside their cards, the two columns' three rows align, need and requirement both use single-selection radios, correct/incorrect colors remain valid after submission, and Start Meeting, Choose Options, Submit, Next Statement, Next Speaker, Finish, and other buttons have consistent colors and readable sizes.
