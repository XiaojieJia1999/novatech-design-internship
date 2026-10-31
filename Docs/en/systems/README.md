# Shared Game Systems

[中文](../../zh/systems/README.md) · **English** · [English documentation home](../README.md)

An internship spans several scenes. The player chooses a save in the main menu, checks the next task in the office, and enters a training room. After a first passing result, Marry reviews the work and awards the badge. Some entrances open only after that sign-off. Use the questions below to follow what happens at each step.

## Saves, progression, and certificates

| Question | Implementation guides |
| --- | --- |
| What loads first when continuing the game, switching slots, or restoring a room? | [Save slots, loading, and restoration](save-and-load.md) |
| When does finishing a task award a badge, open another entrance, or advance the day? | [Badges, scores, and task progress](progression/badges-and-scores.md) · [End-of-day transitions and internship dates](progression/day-transition.md) · [Scene access and room exits](progression/scene-access-and-exit.md) |
| How does HR issue certificates after Marry signs off, and how does an older save establish eligibility? | [HR reception, review, and certificates](progression/hr-certification.md) · [Certificate eligibility and older saves](progression/certificate-eligibility.md) |

## Interface, characters, and scenes

| Maintenance task | Implementation guides |
| --- | --- |
| Adjust the main menu background, credits, buttons, or question editor link | [Main menu title, background, and credits](interface/main-menu-art.md) · [Main menu buttons and question editor link](interface/main-menu-buttons.md) |
| Adjust the office layout, Dashboard, or next-target guidance | [Main office layout](interface/main-office.md) · [Office side menu and Dashboard](interface/side-menu.md) · [Blink guidance for interactive targets](interface/object-guidance.md) |
| Change player names, avatars, walking animations, or colliders | [Avatar and player name selection](interface/avatar-selection.md) · [Avatar animation and colliders](interface/avatar-animation.md) |
| Investigate monitor selection, window size, or different screen proportions | [Windows startup display and window](interface/windows-display.md) · [Fixed aspect ratio and UI layout](interface/fixed-aspect.md) |

## Dialogue and audio

| Question | Implementation guides |
| --- | --- |
| How do players advance lines, choose options, and revisit conversation history? | [Dialogue advancement and input](dialogue/advance-input.md) · [Yarn dialogue UI and lifecycle](dialogue/yarn-ui.md) · [Dialogue history](dialogue/history.md) |
| What triggers staff greetings in the main office? | [Office small talk](dialogue/office-small-talk.md) |
| How is speech configured, preloaded, played, and switched to the local engine? | [Voice engine, volume, and offline settings](audio/settings.md) · [Unity dialogue speech and fallback](audio/cloud-dialogue.md) · [Kokoro offline speech on Windows](audio/offline-speech.md) |
| After editing a mentor’s line or a local question, how do I check and generate the audio that will ship? | [The five audio menus and their outputs](audio/offline-speech.md#export-manifests-and-bake-audio-in-unity) |
| Do legacy typing-sound components on older scenes still play audio? | [Legacy typing sound compatibility](audio/legacy-typing-sound.md) |

For server-side synthesis, fixed-dialogue caching, and the question service, use the [backend guide](../backend/README.md).
