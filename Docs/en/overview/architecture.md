# Architecture and module responsibilities

[中文](../../zh/overview/architecture.md) · **English**

## Trace one of Nick's questions

During onboarding, Nick can ask **“What is IoT?”**. The player chooses an answer and hears his feedback. A wrong answer leads to more practice on that concept while attempts remain. A correct answer moves the player to another unfinished concept. Only after the full quiz does the player return to Marry for a review. See [the internship flow](internship-flow.md) for where this fits into the ten working days.

| What the player sees | Where to look in the project |
| --- | --- |
| Nick asks a question and the player chooses A, B, or C. | Search the [bundled onboarding bank](../../../Assets/Resources/Questions/questions.json) for `What is IoT?`. Each record holds the question, three options, the correct answer, and feedback. The `DisplayQuestion` node in the [Yarn dialogue](../../../Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn) places the question and options into character lines. |
| Feedback appears and the next question depends on the answer. | [YarnJsonLoader](../../../Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs) supplies Yarn's variables. `CheckAnswer` records the response and `GetNextQuestionByCorrectness` selects the next question. Edit the bank to change wording. Edit the selection logic to change what happens after a wrong answer. |
| The player finishes the quiz and returns to the onboarding area to see Marry. | `PrepareConceptStats` saves the completed result in the active slot. [ConceptStatsResultTrigger](../../../Assets/Scripts/Training/Onboarding/Results/ConceptStatsResultTrigger.cs) starts the review dialogue. [ConceptStatsPersistentLoader](../../../Assets/Scripts/Training/Onboarding/Results/ConceptStatsPersistentLoader.cs) updates the record when the review command runs. Onboarding requires a score strictly above 6.25 for sign-off. |
| A first sign-off updates the Dashboard and date and opens the concept labs. | [GameManager](../../../Assets/Scripts/Core/Game/GameManager.cs) brings together badges, dates, and the next action. [LearningPrerequisiteGuard](../../../Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs) checks entry against the runtime state and the active save slot. |

The same question can be spoken offline. The audio tools use the same bank and Yarn templates. Both release scopes include onboarding questions and the local assessments in all four concept labs. To change a recording or check whether a line is selected for a build, see the [offline speech menu guide](../systems/audio/offline-speech.md).

## How scenes, content, and scripts work together

```mermaid
flowchart LR
    Content["Question banks, Yarn, teaching prefabs"] --> Session["Room coordinators and minigames"]
    Session --> Result["Attempt result"]
    Result --> Review["Marry's review"]
    Review --> Progress["Sign-off, badge, date and next action"]
    Result --> Slot["Active save slot"]
    Progress --> Slot
```

Unity scenes hold characters, entrances, review triggers, and Inspector references. Yarn specifies what mentors say and when the dialogue hands control to an activity. Question banks and teaching prefabs hold the content. Room scripts control when to start, submit, pause, resume, or review an activity. Minigames handle input and scoring, and review scripts update progress from the result.

For example, a Mechatronics mentor explains how heat becomes voltage or resistance while a region on the sensor table lights up. To change that region, open the teaching prefab and find the corresponding Yarn line. The illustrated guide shows both assets and the Inspector controls. [Edit the Mechatronics teaching highlight](../learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell)

## Find the code by feature

| Behavior to change or inspect | Location and responsibility |
| --- | --- |
| Onboarding questions, images, and performance records | `Assets/Scripts/Training/Onboarding` handles question selection and review. [Onboarding quiz](../learning/onboarding/README.md) |
| Lessons, minigames, interrupted sessions, and transcripts in the four concept labs | [RoomSessionCoordinator](../../../Assets/Scripts/Training/ConceptLearning/Session/RoomSessionCoordinator.cs) in `Training/ConceptLearning` runs the room session. Teaching, MiniGames, and Results handle instruction, answers, and results. [Concept labs](../learning/concept-labs/README.md) |
| The five baggage-handling project stages | `Training/ProductDesign/Stages` groups code by design stage. Session and Results track stage progress and technical review. [Product design labs](../learning/product-design/README.md) |
| Training behavior shared across rooms | `Training/Shared` holds training HUDs, pause behavior, and prerequisites. `Core` tracks internship progress. `SceneControl` handles scene entry, exit, and return. |
| Saves, characters, audio, dialogue, and interface | `SaveSystem` manages slots and restoration. `Player` handles movement and appearance. `Dialogue` and `Audio` manage conversations, history, and playback. `UI` displays the Dashboard, guidance, and reports. `Platform` provides Windows file dialogs and other platform features. [Shared game systems](../systems/README.md) |
| Authoring in Unity | `Assets/Editor` provides speech export and bake commands and the teaching-highlight Inspector. `Assets/Scripts/Tools` contains in-game authoring tools. `DeveloperTools` contains runtime administration helpers. [Editor scripts](../tools/unity-editor-scripts.md) |
| Online questions, cloud speech, or presentation recording | `Tools/TTSBackendPython` is the optional backend. `Tools/PresentationRecording` handles recording and composition. `Tools/Validation` contains developer preview and capture utilities. [Backend](../backend/README.md) · [Presentation recording](../tools/presentation-recording.md) |

Short paths such as `Training` and `Core` in the table are under `Assets/Scripts`. Scenes, prefabs, and ScriptableObjects connect components through serialized references in Unity. Completed results, unfinished sessions, and targeted review have separate records, so practising one topic leaves the official score intact. [Save structure](../systems/save-and-load.md)

## Verify a change

1. **Content.** Inspect the references in the scene or prefab. Play the affected activity through the edited line and check the text, feedback, and highlight on screen.
2. **Progress.** Complete a review in a fresh slot and check the badge, date, and **Next Step**. Continue from an existing slot and verify the latest result, historical best, and room checkpoint.
3. **Scripts.** When moving a script or changing a type, preserve its `.meta`, serialized fields, and component identity. Check Yarn commands, reflection, dynamically created components, and older saves for references, especially for code under `Legacy`. After Unity regenerates the project files, run:

```powershell
dotnet build .\Assembly-CSharp.csproj --no-restore
dotnet build .\Assembly-CSharp-Editor.csproj --no-restore
```

Open the affected scene in Unity, check for Missing Script references, and play through the changed interaction.
