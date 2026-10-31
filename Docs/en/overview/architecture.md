# Architecture and module responsibilities

[中文](../../zh/overview/architecture.md) · **English**

## Scope

This document describes the responsibilities and dependency boundaries of runtime modules, editor tools, and external tools. For feature documentation, see the [project documentation index](../README.md).

Scenes, Prefabs, and ScriptableObjects connect components through serialized references. Code organization must preserve type identity, serialized fields, assembly membership, and `.meta` GUIDs. Directory changes and behavior refactoring should be verified separately.

## Runtime Collaboration

```mermaid
flowchart TD
    Entry[Main menu and scene entry] --> Save[SaveSystem slots and restoration]
    Save --> Core[Core story state and progression]
    Entry --> Rooms[Training stage session coordinators]
    Rooms --> Dialogue[Dialogue / Yarn teaching and interaction]
    Rooms --> Games[Stage minigames and data]
    Games --> Results[Result and session persistence]
    Results --> Review[Marry review and sign-off]
    Review --> Core
    Core --> UI[Dashboard / calendar / next-step guidance]
    Dialogue --> Audio[Audio speech and sound effects]
    Dialogue --> History[Dialogue history and its save slot]
```

Each room coordinator organizes teaching, submission, results, review, and resumption; minigames implement the specific interactions and scoring. Formal results, unfinished sessions, and targeted-review records are persisted separately so that individual practice does not enter formal scores. `GameManager` aggregates story state and refreshes shared interfaces. Review and prerequisites combine current badges with persisted sign-offs in the active slot. The training, persistence, and progression module documents maintain the detailed rules.

## Top-Level Directory Responsibilities

| Directory | Responsibility |
|---|---|
| `Core` | Global game state, the main flow, and progression across scenes. |
| `Player` | Player movement, character appearance selection, and Avatar application. |
| `Audio` | Background music, dialogue TTS, typing sound effects, and audio settings. |
| `Dialogue` | Shared Yarn runtime, dialogue history, and story visibility control. |
| `SaveSystem` | Save data, slot management, startup restoration, and persistence services. |
| `SceneControl` | Scene entry, exit, return navigation, and training-room exit confirmation. |
| `UI` | Dashboard, guidance effects, layout, feedback, export, ending, and administrator interfaces. |
| `Platform` | Platform-specific capabilities; currently includes native Windows file dialogs. |
| `Training` | Onboarding, Concept Learning, Product Design, and shared training code. |
| `Tools` | In-game content-authoring tools that must be included in the runtime assembly; do not confuse this with `Assets/Editor`. |
| `DeveloperTools` | Runtime administrator or development utilities, not necessarily Unity Tests. |
| `Legacy` | Older code retained for compatibility or pending review. Placement here does not mean it can be deleted directly. |

## The Training Directory

```text
Training/
├─ Shared/
│  ├─ HUD/
│  ├─ Prerequisites/
│  ├─ Runtime/
│  └─ UI/
├─ Onboarding/
│  ├─ Results/
│  ├─ Runtime/
│  └─ UI/
├─ ConceptLearning/
│  ├─ Data/
│  ├─ HUD/
│  ├─ MiniGames/
│  ├─ Results/
│  ├─ Session/
│  └─ Teaching/
└─ ProductDesign/
   ├─ Progression/
   ├─ Results/
   ├─ Session/
   ├─ Stages/
   └─ UI/
```

- `Shared` contains only code already reused by multiple training stages, such as attempt counters, shared HUD Views, room pausing, and common prerequisites.
- `Onboarding` covers the introductory knowledge quiz, question images, concept-statistics persistence, and result loading.
- `ConceptLearning` covers the four concept rooms: Mechatronics, IoT, CPS, and Big Data.
- `ProductDesign/Stages` keeps stage scripts separate for Project Introduction, Requirement Generation, Function Modeling, Concept Development, and Concept Test.

## Placement Rules

1. Organize by feature ownership first, rather than creating global miscellaneous directories based on class-name suffixes such as `Controller`, `Manager`, or `Data`.
2. Code belongs in `Shared` only when two or more feature modules actually reuse it.
3. Do not put runtime scripts in subdirectories named `Editor`, `Plugins`, or `Standard Assets`, as this changes Unity compilation semantics.
4. Move Unity scripts through `AssetDatabase.MoveAsset`, or ensure that the `.cs` file and its original `.meta` move together. GUIDs must remain unchanged.
5. Unity generates `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`; do not manually maintain their script Include paths.
6. Before deleting code in `Legacy`, still check scene, Prefab, runtime creation, reflection, and Yarn Command references.

## Verification

After Unity completes Refresh and regenerates the project files, run:

```powershell
dotnet build .\Assembly-CSharp.csproj --no-restore
dotnet build .\Assembly-CSharp-Editor.csproj --no-restore
```

Also check that:

- No `.cs` files are placed directly in the `Assets/Scripts` root.
- Every script has a corresponding `.meta`, with the same GUID before and after migration.
- Scenes, Prefabs, and ScriptableObjects contain no Missing Script references.
- MainMenu, GameScene, Dialogue1, concept rooms, product-design rooms, the HR ending, and the question-editor scene load correctly.
- Yarn Commands, reflection-based creation, automatic `AddComponent`, saving/loading, and PDF export still work.

## Editor and External Tools

| Location | Purpose and boundaries |
|---|---|
| `Assets/Editor` | Scene authoring, resource exports, build checks, and validation commands for maintainers. Some Setup tools rebuild scenes or call an Upgrade helper. Check the module guide before using them. |
| `Assets/Editor/Tests` | Edit Mode and Play Mode validation. Some tools temporarily switch scenes or test slots, or change preferences; use their cleanup/restoration entry points. |
| `Assets/Tests` | Validation probes. Check conditional compilation and callers; a folder name alone does not determine build behavior. |
| `Tools/Validation` | Specialized checks executed dynamically through Coplay or run offline. Some depend on specific older snapshots and cannot all serve as general regression entry points. |
| `Tools/TTSBackendPython` | `/tts` and the online question-library service, divided into API, question storage/generation, content contracts, diagnostics, and deployment. See the [backend documentation](../backend/speech-service.md). |
| `Tools/PresentationRecording` | Actual recording, demonstration actions, manifest construction, composition, and media inspection, independent of the game build. See the [recording documentation](../tools/presentation-recording.md). |

After cloning, open the checked-in scenes directly. The main menu's Exit button and the dialogue scene's question image reference are saved in their scenes. The local question editor's card reference is saved in its prefab. Edit those objects in the Inspector to change them. [Main menu buttons](../systems/interface/main-menu-buttons.md) · [Local question editor](../tools/local-question-editor.md)

## Maintainability and the Boundaries of Local Cleanup

The current feature directories do not need an overall migration. The following are optional future cleanup directions, not refactors that have already been performed:

| Location | Potential improvement | Contracts to preserve |
|---|---|---|
| `ConceptTeachingPlayer` | Teaching flow, UI binding/generation, and animation are concentrated here. Follow the existing partial-file pattern to improve readability before considering independent helpers. | Yarn commands, teaching state, the priority of scene-native Panels, and fallback behavior. |
| `ConceptDevelopmentMinigameController` | Scoring, feedback text, presentation, and JSON state are concentrated here. Clarify responsibilities first, then proceed in small steps. | Scores, serialized fields, compatibility with older state, and call order. |
| `GameManager` | State aggregation can gradually be distinguished from Dashboard/calendar presentation. | Public entry points, sign-off order, exit guidance, and save-restoration timing. |
| `Assets/Editor` | A tool entry-point index and feature grouping would make tools easier to locate. | `.meta` files, the Editor compilation scope, menu entry points, and hard-coded paths. |
| Backend `app.py` | Stateless speech-text transformations could be extracted if independent maintenance becomes necessary. | Existing interfaces, transformation rules, and cache keys; new runtime files must also be added to the deployment allowlist. |

Splitting files improves readability but does not automatically reduce coupling. Even with partial classes, check field-initialization order and preserve the Unity primary script identity. Validation tools may access private methods through reflection, so renaming also requires caller checks.

Routine cleanup does not include adding namespaces in bulk, introducing `.asmdef` files, changing save DTOs, deleting Legacy/UI fallbacks, or unifying different scoring/routing algorithms. Two apparently similar implementations may enforce different constraints. Before deletion, check scenes, Prefabs, Yarn, reflection, dynamic creation, and restoration resources.

Before code cleanup, establish a rollback baseline and record the current compilation and runtime state. Handle one module at a time, reuse its validation entry points, and check older-save restoration, pause/exit/reset, review/revision, scoring/sign-off, and UI bindings. Keep the original implementation when adequate verification is unavailable. Documentation updates do not themselves require code refactoring.
