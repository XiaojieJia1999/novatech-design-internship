# Local onboarding question editor

[中文](../../zh/tools/local-question-editor.md) · **English**

To try a new onboarding question on this machine, open `EditScene` in Unity, fill in its prompt, options and feedback on a question card, then save and play the onboarding quiz. This editor writes a local override. To ship the question and its audio to other players, edit the built-in bank and follow the [offline speech workflow](../systems/audio/offline-speech.md#export-manifests-and-bake-audio-in-unity).

## Functionality and Scope

The card editor in `Assets/Scenes/EditScene.unity` edits onboarding question JSON: prompts, concepts, options, correct answers, individual feedback, and image paths. It operates on local `YarnQuestionList` data. See [Question Library and AI Generation](../backend/question-library.md) for online question-set management in concept training rooms.

## Data Flow and File Locations

1. `LoadJson()` first reads `fileName` (default `questions.json`) under `Application.persistentDataPath`; if absent, it reads `Resources/Questions/questions`. Successful parsing replaces the current card list.
2. Cards use standard TMP inputs. Browsing/clearing images refreshes previews; external images are copied through the card logic to a persistently accessible location.
3. `SaveJson()` calls `GetData()` in Content order, serializes a `YarnQuestionList`, and writes it to the same file.
4. After saving, referenced Resources images are exported to `persistentDataPath/images/`. Existing destination files are skipped. Missing resources produce warnings, not fabricated images. Non-readable textures are converted to PNG through a temporary RenderTexture.

[YarnJsonLoader](../learning/onboarding/question-loading.md) handles runtime loading and adaptive selection. Saving an editor file does not publish a server question set.

## Usage and Verification

In EditScene, inspect Content, card Prefab, and button references, then verify adding, deleting, field edits, image selection/clearing/preview, saving, and reloading. Check both an existing local JSON file and Resources-only defaults, confirming sources and export paths.

Cancelling a Windows file dialog must not write a new path. Separately verify save/cancel in PDF-export interfaces, since PDF export is not part of the question card itself. After inspecting JSON, rerun onboarding and confirm prompts, options, feedback, and images load correctly.

## Component Responsibilities

| Script | Responsibilities and entry points |
|---|---|
| `Assets/Scripts/Tools/QuestionAuthoring/TableRowCardUI.cs` | Inputs/image preview for one question; `SetData` populates it, `GetData` collects edits, and `Init` binds deletion. |
| `Assets/Scripts/Tools/QuestionAuthoring/JsonTableManager.cs` | `AddEmptyRow` adds a card; `LoadJson` loads all questions; `SaveJson` collects cards and saves questions/images. |
| `Assets/Scripts/Platform/FileDialogs/NativeFileDialog.cs` | Native Windows dialogs; `OpenImageFile` selects an image, while `SavePdfFile` / `SaveFile` let reports and other modules choose destinations. Cancellation returns `null`. |

`EditScene` uses an instance of `Assets/Prefab/editor/EditPanelRoot.prefab`. On the root, `JsonTableManager.contentParent` points to `Scroll View/Viewport/Content`, and `rowPrefab` references `TableRowCardUI` on the root of `Assets/Prefab/editor/TableRowCard.prefab`. `addButton`, `saveButton`, and `loadButton` reference `Button_Add`, `Button_Save`, and `Button_Load`. On the EditScene instance, their persistent On Click bindings call `AddEmptyRow`, `SaveJson`, and `LoadJson`, respectively. `Start()` creates the first empty card. New cards are parented to Content and trigger layout recalculation. `TableRowCardUI.Awake()` calls `BuildUI()` to construct the input fields, image preview, and Browse, Clear, and Delete buttons.
