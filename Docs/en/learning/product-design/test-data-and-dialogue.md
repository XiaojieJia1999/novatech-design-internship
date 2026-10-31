# Concept test data, evidence, and dialogue

[中文](../../../zh/learning/product-design/test-data-and-dialogue.md) · **English**

After revising the verification matrix, the player compares each requirement with the available test evidence. A measured value and pass criterion support a direct comparison. If the evidence is insufficient, the result remains **Inconclusive**. The diagnosis then reveals clues one decision at a time. [Concept testing walkthrough](concept-test.md)

## Where the case evidence comes from

Project-specific requirements, test options, test results, failure introduction, diagnostic steps, and final engineering conclusions are read from `Assets/Resources/ProductDesign/concept_test.json`. This file is self-contained at runtime, but its 12 canonical requirement IDs, order, names, priorities, and targets must match the current Level 7-9 requirement set. Current `contentVersion` is 2, and the selected solution is Level 9's expert `Concept C: Balanced Hybrid Feedback System`.

Each of the 12 requirements has Objective, Method, Metric, Pass Criteria, and test evidence. Phase 3's 6 diagnosis steps form an independent integrated failure chain and need not match the requirement count. Project content is not assembled dynamically from other rooms' JSON, avoiding mixed versions from changed upstream resources during a saved session. Controller validates version, canonical IDs, order, and references for internal consistency.

Yarn opening, four transitions, and closing explain only the Concept Test, verification matrix, diagnosis, and final-report process, without hard-coding case facts such as airports, baggage transport, counters, or merging. Transitions summarize the completed activity and introduce the next. C# retains generic flow, scoring, and UI-state logic. Specific player-visible failure descriptions still come from `failureIntroTitle`, `failureIntroText`, and `finalConclusion`, avoiding conflicts between generic Yarn and JSON case facts.

In ConceptTestRoom, verify opening, transition, and closing Yarn contain no case-specific baggage, conveyor, airport, counter, or merging terms. After changing the failure introduction or final conclusion in `concept_test.json`, Phase 3 intro and Final Summary must follow JSON. All four transitions describe process meaning without repeating specific requirements, numeric test results, or root causes. Also statically compare all 12 IDs/order across Level 7-10 and confirm old Level 10 content-version checkpoints are rejected rather than partially mapped to new questions.

## Illustrated resources and structured case results

Level 10 uses `contentVersion = 2`. The fields below control display, not answer judgment or score calculation. All 12 requirements have situation images; 6 diagnosis steps have evidence images switched by submission state, plus failure-introduction and summary images, totaling 20 replaceable PNGs. Assets are in `Assets/Resources/ProductDesign/ConceptTestVisuals/`; JSON stores extension-free Resources paths.

| Data owner | Display fields | Purpose |
| --- | --- | --- |
| Requirement | `illustrationResourcePath`, `illustrationTitle`, `illustrationDescription` | Situation image, panel title, and readable description when the image is missing |
| Requirement | `resultMetrics[]` | Each result card's `label`, `targetText`, `observedText`, `scopeText` |
| Planning option | `shortLabel` | Hand-authored matrix-cell summary; details still use complete `label` |
| Diagnosis step | `beforeSubmitVisualResourcePath/Title/Description` | Situation or existing evidence permitted before this submission |
| Diagnosis step | `afterSubmitVisualResourcePath/Title/Description` | New evidence revealed only after this submission |
| Task | `failureIntroVisualResourcePath/Title/Description` | Failure-introduction visual |
| Task | `summaryVisualResourcePath/Title/Description` | Post-diagnosis summary visual |

`resultMetrics` structurally presents existing case-test results; it is not an actual equipment-test executor. Current 18 result cards directly use facts already in original `testResult`, without inventing sensor curves, sample distributions, confusion matrices, or bottleneck rankings. Runtime should generally not reverse-parse numbers from an English `testResult` paragraph. Replacement projects should supply new card fields, descriptions, and images together. Native Unity text shows targets, observations, and statistical scope; numbers are not baked into situation images.

Preserve these statistical meanings: R1 checks both throughput and spacing coverage. R3's 17 seconds applies to 99% of confirmed events, not maximum delay for every event. R8 separates warning lead time, recall, and false-alarm rate. R11 injected-record detection does not establish absolute tamper-proofing. R12's 22 seconds is the 95th percentile of physical isolation time. D6's 22 seconds instead means maximum passenger-status update delay after repair; these are different metrics.

Player-facing `scopeText` contains only concise conditions, coverage, and statistical definitions, such as “99% coverage of confirmed events” or “95th percentile of physical isolation time.” Source limitations stay in documentation: the original case provides neither location-specific R2 rankings nor raw R8 sample counts, so detailed rankings or a confusion matrix cannot be fabricated from it. These maintenance notes do not appear on result cards.

## Diagnosis-evidence display boundaries

Before-answer images must match evidence already public at that step and cannot reveal the current question's investigation result early. Current bindings are:

| Step | Before submission | After submission |
| --- | --- | --- |
| D1 | New peak operation: baggage moves normally, but some statuses are missing | Confirm the anomaly is tracking visibility |
| D2 | Symptoms revealed by D1 | S-14 produces valid identity events, but some arrive late |
| D3 | Valid event records from D2 | Narrow investigation to after acquisition and before publication |
| D4 | Investigation scope from D3 | Synchronization queue accumulates under peak load |
| D5 | Queue buildup from D4 | Confirm equal priority for two event types causes waiting |
| D6 | Root cause from D5 | Priority handling, overflow alerts, and post-repair retest evidence |

Reusing the previously revealed image before submission is intentional, preventing another hint image from leaking the current answer. Event cards in queues express only sequence and qualitative buildup, not additional measured queue lengths, event counts, or time curves. Failure introduction, pre-answer, and summary images do not replace required Yarn teaching or transitions.

## Diagram maintenance and validation

Editable sources are centralized in `Tools/Level10Visuals/`. `manifest.json` stores labels, descriptions, resource references, and result-card facts; `svg/` holds 20 vector sources; `render-visuals.cjs` outputs 1280×720 PNGs and two inspection contact sheets. Generation is offline asset production, not game runtime. Illustrations use concrete equipment, baggage, records, interfaces, and event packets; project facts and image labels do not belong in controller code.

Offline workflow: after changing `manifest.json` or the SVG generator, run `node Tools/Level10Visuals/render-visuals.cjs`, then `node Tools/Level10Visuals/bind-data.cjs` and `node Tools/Level10Visuals/validate-assets.cjs`. Rendering/validation need a locally available Node `sharp` module; `NODE_PATH` can point to configured workspace dependencies. After direct SVG edits, do not rerun the generator and overwrite them. Export the edited SVG directly to its PNG or update the generator too.

`assessment-baseline.sha256` and static validation confirm that visual changes did not accidentally modify existing prompts, options, answers, feedback, version, or order; they are not runtime restrictions on a new project's content. After formally replacing the project and reviewing new teaching content, this maintenance baseline can be updated. `asset-validation.json` records coverage, Sprite import format, statistical qualifiers, and pre/post-submission evidence-order checks. Contact sheets support checking whitespace, text obstruction, and whether diagrams show only content visible at the current stage.

See [Scene implementation](concept-test.md) for controller coordination, scoring, content-version compatibility, and workspace configuration.
