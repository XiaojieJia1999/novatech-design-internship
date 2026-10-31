# Project Documentation

[中文](../zh/README.md) · **English**

This English edition contains complete translations of all 50 current module documents. The Chinese edition is retained separately. Historical archives remain in Chinese; existing English tool guides are linked in their original locations.

This project places concept learning and product-design tasks within a two-week NovaTech internship. Documents are organized by feature module and describe current implementation, resource configuration, and verification. Historical development records are not current rules.

## Suggested Reading Order

1. [Story and Learning Flow](00-project-overview/story-and-learning-flow.md): task order, free room selection, Marry review, and internship dates.
2. [Script Architecture](00-project-overview/script-architecture.md): runtime modules, Editor tools, and dependency boundaries.
3. [Save and Load](12-configuration-and-data/save-and-load.md): multiple slots, official scores, latest attempts, checkpoints, and review records.
4. Use the module entries below to find scenes, scripts, Yarn, data, and Inspector configuration.

## Learning and Project Flow

| Module | Main documents |
|---|---|
| Onboarding quiz | [Adaptive Questions](00-project-overview/adaptive-question-flow.md), [Yarn Data Bridge](10-dialogue/yarn-json-loader.md), [Result Statistics](00-project-overview/concept-statistics.md) |
| Concept learning | [Module Index](05-concept-learning/README.md), [Room Implementation](05-concept-learning/concept-learning-implementation.md), [Review and Feedback](05-concept-learning/results-feedback-and-transcripts.md) |
| Product design | [Shared Architecture and Extension](product-design/product-design-architecture.md), [Persistence](product-design/product-design-persistence.md) |
| Project introduction | [Project Introduction](product-design/01-project-introduction/implementation.md) |
| Requirement generation | [Requirement Generation](product-design/02-requirement-generation/implementation.md) |
| Function modeling | [Function Modeling](product-design/03-function-modeling/implementation.md) |
| Concept development | [Concept Development](product-design/04-concept-development/implementation.md) |
| Concept test | [Concept Test Scene](product-design/05-concept-test/implementation.md), [Data and Dialogue Boundaries](product-design/05-concept-test/data-and-dialogue-boundaries.md) |
| HR and certificates | [NPC and Certification Architecture](00-project-overview/hr-and-npc-architecture.md), [Sign-Off Eligibility Fallback](00-project-overview/hr-badge-fallback.md) |

Level 1–10 remains in some directories, scripts, and badge numbers. Player interfaces mainly use task names. The four Level 2–5 concept rooms can be chosen freely; directory numbering does not prescribe fixed weekdays.

## Shared Systems

| System | Main documents |
|---|---|
| Progress/navigation | [Badges and Scores](12-configuration-and-data/badges-and-scores.md), [End of Day and Dates](11-ui-and-interaction/end-of-day-transition.md), [Scene Gates and Exits](12-configuration-and-data/scene-control.md), [Blink Guidance](11-ui-and-interaction/object-blink-guidance.md) |
| Dialogue | [Advance Input](10-dialogue/dialogue-advance-input.md), [History](10-dialogue/dialogue-history.md), [UI Placement and Lifecycle](10-dialogue/yarn-dialogue-ui.md) |
| Audio | [Settings](13-audio-and-tts/audio-settings.md), [Dialogue TTS](10-dialogue/dialogue-tts.md), [Typing Sound Compatibility](10-dialogue/typing-sound-compatibility.md), [Kokoro Offline Speech](13-audio-and-tts/kokoro-offline-speech.md), [Cloud Cache](13-audio-and-tts/cloud-speech-cache.md) |
| Player | [Avatar and Name](11-ui-and-interaction/avatar-selection.md), [Directional Animation and Colliders](11-ui-and-interaction/avatar-directional-animation.md) |
| Menus/viewport | [Side Menu, Dashboard, and Admin](11-ui-and-interaction/side-menu-and-dashboard.md), [Fixed Aspect Ratio](11-ui-and-interaction/fixed-aspect-letterbox.md), [Windows Displays](12-configuration-and-data/windows-startup-display.md) |
| Main menu | [Branding and Background](12-configuration-and-data/main-menu-branding.md), [Button Styling](12-configuration-and-data/main-menu-buttons.md) |

## Scene Art and Content Tools

| Scope | Main documents |
|---|---|
| Three halls | [Main Office](11-ui-and-interaction/main-office-layout.md), [Concept-Learning Hall](05-concept-learning/concept-learning-hall.md), [Product-Design Hall](product-design/product-design-hall.md) |
| Ambient dialogue | [Office Small Talk](11-ui-and-interaction/office-small-talk.md) |
| Question banks | [Local Card Editor](11-ui-and-interaction/question-editor-cards.md), [Online Management and AI Generation](91-tools/question-library-and-ai-generation.md) |
| Services/Editor connection | [Python Backend](91-tools/python-backend.md), [Coplay Troubleshooting](91-tools/coplay-connection-troubleshooting.md) |
| Presentation production | [Unity Recording and Composition](91-tools/unity-presentation-recording.md) |

## Documentation Responsibilities and Maintenance

- Keep game rules in their owning feature document and link from other modules. Shared-storage documentation covers files, restoration order, and isolation; UI documents own layout.
- Existing scene/Prefab Inspector values are editable content. Documented defaults must not automatically overwrite manual adjustments. Read the scope of Setup, Upgrade, and Fix tools before use.
- Locate key entries by type/method name rather than copying entire code files or maintaining fragile function line-number tables. Current project files are authoritative for paths.
- Verification sections describe checks and their limits. Historical passes do not establish current validity; run reports remain in tool output locations.
- [Existing historical archives](../zh/05_Level2-5%E8%AE%AD%E7%BB%83%E6%88%BF%E9%97%B4/99_%E5%8E%86%E5%8F%B2%E5%8F%98%E6%9B%B4%E8%AE%B0%E5%BD%95) are for tracing history only. `LocalBackups`, `DesignReferences`, build outputs, and third-party package documents are not current functional specifications.
- [Thesis Writing Material](00-project-overview/thesis-section-5.3-interface-and-implementation.md) and [UI Design Review](00-project-overview/thesis-section-5.3.2-ui-design-review.md) support research writing. Implementation facts should agree with module documents; feature demonstrations are not validation of learning effectiveness.
