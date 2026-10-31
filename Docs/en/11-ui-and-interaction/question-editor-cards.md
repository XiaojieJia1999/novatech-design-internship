# Question Editor Cards

[中文](../../zh/11_%E9%80%9A%E7%94%A8UI%E4%B8%8E%E4%BA%A4%E4%BA%92/TableRowCard%E6%94%B9%E9%80%A0%E8%AE%B0%E5%BD%95.md) · **English**

## Functionality and Scope

The card editor in `Assets/Scenes/EditScene.unity` edits onboarding question JSON: prompts, concepts, options, correct answers, individual feedback, and image paths. It operates on local `YarnQuestionList` data. See [Question Library and AI Generation](../91-tools/question-library-and-ai-generation.md) for online question-set management in concept training rooms.

## Component Responsibilities

| Script | Responsibilities and entry points |
|---|---|
| `Assets/Scripts/Tools/QuestionAuthoring/TableRowCardUI.cs` | Inputs/image preview for one question; `SetData` populates it, `GetData` collects edits, and `Init` binds deletion. |
| `Assets/Scripts/Tools/QuestionAuthoring/JsonTableManager.cs` | `AddEmptyRow` adds a card; `LoadJson` loads all questions; `SaveJson` collects cards and saves questions/images. |
| `Assets/Scripts/Platform/FileDialogs/NativeFileDialog.cs` | Native Windows dialogs; `OpenImageFile` selects an image, while `SavePdfFile` / `SaveFile` let reports and other modules choose destinations. Cancellation returns `null`. |

`JsonTableManager` binds `contentParent`, `rowPrefab`, and add/save/load buttons in the Inspector. Buttons use existing Persistent Listeners; `Start()` does not register duplicate callbacks and only creates one empty card. Generated cards join Content and trigger layout recalculation.

## Data Flow and File Locations

1. `LoadJson()` first reads `fileName` (default `questions.json`) under `Application.persistentDataPath`; if absent, it reads `Resources/Questions/questions`. Successful parsing replaces the current card list.
2. Cards use standard TMP inputs. Browsing/clearing images refreshes previews; external images are copied through the card logic to a persistently accessible location.
3. `SaveJson()` calls `GetData()` in Content order, serializes a `YarnQuestionList`, and writes it to the same file.
4. After saving, referenced Resources images are exported to `persistentDataPath/images/`. Existing destination files are skipped. Missing resources produce warnings, not fabricated images. Non-readable textures are converted to PNG through a temporary RenderTexture.

[YarnJsonLoader](../10-dialogue/yarn-json-loader.md) handles runtime loading and adaptive selection. Saving an editor file does not publish a server question set.

## Usage and Verification

In EditScene, inspect Content, card Prefab, and button references, then verify adding, deleting, field edits, image selection/clearing/preview, saving, and reloading. Check both an existing local JSON file and Resources-only defaults, confirming sources and export paths.

Cancelling a Windows file dialog must not write a new path. Separately verify save/cancel in PDF-export interfaces, since PDF export is not part of the question card itself. After inspecting JSON, rerun onboarding and confirm prompts, options, feedback, and images load correctly.
