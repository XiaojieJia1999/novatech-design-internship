# Office small talk

[中文](../../../zh/systems/dialogue/office-small-talk.md) · **English**

## Player Experience

Each of the eight seated staff members in the center of the hall has three English small-talk lines: colleague opening, player reply, and colleague closing. These use the existing Yarn framework, sharing the hall's DialogueRunner, Line Presenter, Enter/click advancement, TTS, Dialogue History, and dialogue UI.

- Conversation starts automatically within approximately 1.05 world units; overlapping ranges select the nearest colleague.
- Existing Enter/click or Next controls advance lines. The original Line Presenter's typewriter effect and settings remain; there is no separate timed line switching.
- Movement remains available during small talk, including speech preparation and playback. Beyond 1.5 world units, Yarn Stop closes text, stops current speech, and cancels pending playback.
- A single approach triggers only once. Another conversation requires leaving the range and a 12-second cooldown measured from the previous opening. Standing still does not cycle through nearby colleagues.
- Small talk does not begin during main-story dialogue. Pause, avatar selection, save loading, or disabling/removing the current staff member ends it. Main-story dialogue retains its movement lock.
- Tasks, scores, and room entrances are unchanged. Existing history records small talk.

## Reusing Existing Systems

| File | Responsibility |
| --- | --- |
| `Assets/Yarn/OfficeSmallTalk.yarn` | Eight `OfficeSmallTalk_<name>` nodes, 24 lines, and stable line IDs. |
| `Assets/Yarn/ProjectIntroduction.yarnproject` | Includes small talk through its existing `*.yarn` rule; no separate Yarn Project. |
| `Assets/Scripts/Dialogue/Runtime/OfficeSmallTalkSpeaker.cs` | Scene staff anchor, display name, starting Yarn node, distances, and cooldown. |
| `Assets/Scripts/Dialogue/Runtime/OfficeSmallTalkController.cs` | Select staff, start/cancel its own Yarn session, and prevent repeated triggers only. |
| `Assets/Scripts/Player/PlayerController2D.cs` | Allow movement only for the same Runner and node currently run by the controller. |
| `Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` | Reuse `SetDialogueSpeaker`; the window follows staff/player and restores its previous position afterward. |
| `Assets/Scripts/Audio/DialogueTtsController.cs` | Reuse audio engines, caches, candidate preloading, voices, loading indicators, and cancellation. |
| `Assets/Resources/Audio/KokoroVoices.json` | Editable offline staff voice mapping; Maya retains her existing mapping. |
| `Assets/Scenes/GameScene.unity` | Stores staff anchors, Yarn nodes, trigger distances, and references to the hall's `Dialogue System`. |

The scene retains its original `Dialogue System`. `ChangeDialoguePosition` binds the original Line Presenter, Options Presenter, Canvas, and eight staff members/You. No second Runner, speech player, or dialogue UI is added.

The hall Yarn Canvas sorts at 10, above room signs at 8 and below the main UI at 100. Dialogue dimensions, font, colors, and opacity retain their existing configuration.

`OfficeSmallTalk/StaffProfiles` contains eight editable profiles: Evan, Leo, Owen, Maya on the top row; Zoe, Sam, Riley, Theo on the bottom. They reference original objects under `Arrangement/SittingHuman`, without changing staff names, positions, images, or colliders. Dialogue text is maintained in Yarn.

## Dialogue and TTS

Edit content in `OfficeSmallTalk.yarn`:

```yarn
title: OfficeSmallTalk_Evan
wait_for_first_line_speech: false
---
<<SetDialogueSpeaker Evan>>
Evan: Morning! Settling into NovaTech? #line:office_smalltalk_evan_1
<<SetDialogueSpeaker You>>
You: Getting there. There's a lot to explore. #line:office_smalltalk_evan_2
<<SetDialogueSpeaker Evan>>
Evan: One step at a time. The coffee helps. #line:office_smalltalk_evan_3
===
```

`wait_for_first_line_speech: false` is an optional Yarn node header read by the existing TTS controller. The first small-talk line appears immediately; speech uses the original `RunLineAsync` asynchronous request/playback flow. Walking away ends it through Yarn's line cancellation token and completion callback. This avoids waiting for LineProvider first-line speech in a conversation the player can leave at any time, and avoids the current Yarn version logging normal LineProvider cancellation as an exception. Main-story nodes without the header retain their first-line speech waiting policy.

Human Voice, volume, and Voice engine settings remain authoritative; text still displays when voice is off. Cloud uses the existing Azure service, and offline uses existing Kokoro. Staff voices extend the original mapping; `You` uses the current player Avatar's voice. Existing candidate preloading is reused without extra speech requests or generating all hall dialogue as a batch.

## Inspector Adjustments

Select `OfficeSmallTalk/StaffProfiles/<name>`:

- **Speaker Anchor**: existing seated object.
- **Display Name**: the staff configuration label. Yarn lines supply the speaker name shown in subtitles. When changing a character anchor, also check that speaker's `ChangeDialoguePosition` mapping.
- **Start Node**: corresponding Yarn start node.
- **Greeting Radius / Leave Radius**: start/exit distances; exit radius must be at least the greeting radius.
- **Repeat Cooldown**: minimum interval between openings.

Edit dialogue, speaker labels, and line IDs in Yarn. Style the original Yarn Line Presenter; speaker-position mappings are on `Dialogue System/ChangeDialoguePosition`.

In the `GameScene` Inspector, check each `OfficeSmallTalkSpeaker`'s anchor, start node, trigger distances, and cooldown, then check `OfficeSmallTalkController` and its existing Runner. Walk up to each speaker and leave again. Check subtitle positioning, cancellation on departure, and the start of a subsequent story dialogue.

## Verification

Use an independent temporary save and test input to verify:

- All eight nodes compile in the original Yarn Project and bind to original seats.
- Real TTS playback, player Avatar voice replies, existing history, and Next advancement.
- Real movement input during small talk, including walking away during speech preparation and playback.
- Cooldown, natural completion, no replay while stationary, main-story movement locking, muted text, pause, and disabled/removed profiles.
- Validation does not change persistent audio preferences or user saves; temporary test scripts/runtime settings are not retained in scenes.

See [Main Office Layout](../interface/main-office.md) for scene layout and entrance protection, and [Dialogue TTS](../audio/cloud-dialogue.md) for speech preparation/cancellation.
