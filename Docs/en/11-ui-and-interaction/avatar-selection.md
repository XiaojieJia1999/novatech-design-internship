# Player Avatar Selection

[中文](../../zh/11_%E9%80%9A%E7%94%A8UI%E4%B8%8E%E4%BA%A4%E4%BA%92/PlayerAvatar%E9%80%89%E6%8B%A9%E7%B3%BB%E7%BB%9F%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality

Avatar selection appears when entering `GameScene` from `MainMenu`, or when no avatar selection is saved. Runtime code generates the popup; it does not depend on preplaced scene UI.

The popup pauses player movement and displays five intern engineer cards, a name input, and a confirmation button. Cards show a portrait, age, and gender, without preset names Alex, Ben, Mia, Noah, or Emma, or Avatar numbers. The name field automatically contains the selected avatar's preset name. Switching avatars updates it until the player manually edits the field. A pale-blue outline is always visible; opening the popup focuses the field automatically, making the outline brighter/thicker blue and lightening the background. Clicking other UI removes focus; the player must click the field again to resume typing.

Confirmation saves the selected avatar, default avatar name, player display name, and gender. The display name is used in Dashboard, certificates, transcripts, Yarn `$playerDisplayName`, and other player-facing text. The default avatar name remains available for TTS voice-profile matching.

The popup is modal. While open, `EnterToAdvanceDialogue` checks `AvatarSelectionBootstrap.IsSelectionOpen` and suspends global Yarn advancement, so left-click, touch, and Enter cannot advance the current line.

## Applicable Scenes

- `Assets/Scenes/GameScene.unity`
- First-entry opening flow from `MainMenu` to `GameScene`

## Scripts and Resources

| Path | Purpose |
|---|---|
| `Assets/Scripts/Player/Avatar/AvatarSelectionBootstrap.cs` | Decide whether selection is needed after scene loading; create popup, cards, name field, and confirmation button at runtime. |
| `Assets/Scripts/Player/Avatar/PlayerAvatarProfile.cs` | Define avatar default names, gender, age, PlayerPrefs keys, display-name cleanup/reserved-name validation, and save selections. |
| `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs` | Load directional Sprites and Animator for the selection and apply them to the player. |
| `Assets/Scripts/Dialogue/Runtime/DialoguePlayerNameVariableBinder.cs` | Synchronize `PlayerAvatar.PlayerDisplayName` to Yarn `$playerDisplayName`. |
| `Assets/Resources/Avatars/Directional/RuntimeSheets/*_Directional_sheet.png` | Source for avatar selection previews and runtime player Sprites. |
| `Tools/TTSBackendPython/voice_profiles.json` | Source for reserved display names and TTS profiles associated with default avatar names. |

## Saved Data

| PlayerPrefs key | Content |
|---|---|
| `PlayerAvatar.SelectedAvatarId` | Selected avatar ID, such as `InternEngineer_01`. |
| `PlayerAvatar.SelectedAvatarName` | Default name, such as Alex, Ben, Mia, Noah, or Emma; used for TTS speaker/voice-profile matching. |
| `PlayerAvatar.PlayerDisplayName` | Confirmed display name; initially the avatar's default name in the input field, editable by the player. |
| `PlayerAvatar.SelectedAvatarGender` | Selected avatar's gender. |

## Interaction Rules

- The popup appears only on entering `GameScene` when avatar selection is needed.
- While visible, `PlayerController2D` is disabled; confirmation restores its previous enabled state.
- Global Yarn advancement in `EnterToAdvanceDialogue` is suspended, preventing avatar-selection clicks from advancing dialogue.
- Clicking a card immediately applies that avatar as a preview.
- Cards express selection through portrait, age, gender, and selected background color, without preset names or numbers.
- The field defaults to the current avatar's preset name. Once the player types, changing avatars no longer overwrites custom text.
- The field always has a pale-blue outline and receives focus when the popup opens. Focus brightens/thickens the blue outline and lightens the background.
- It uses standard TMP_InputField structure with `Text Area` / `RectMask2D` / `textViewport`; TMP_InputField draws its own caret.
- An `Editable name` hint below the field explains that the name can be changed.
- Maximum length is `PlayerAvatarProfile.MaxDisplayNameLength`.
- Top-level profile names in `Tools/TTSBackendPython/voice_profiles.json` define reserved names. Except for player defaults Alex, Ben, Mia, Noah, Emma, and special speaker `you`, existing profile names are treated as reserved NPC/character names and cannot be player display names.

## TTS Boundary

Cards do not display TTS default names, but `PlayerAvatar.SelectedAvatarName` still stores Alex, Ben, Mia, Noah, or Emma. For Yarn speaker `You`, `DialogueTtsController` reads that value to select a voice profile. Custom display names affect `$playerDisplayName` and visible text only; they do not change the voice of `You`.

## Verification

On entering `GameScene`, verify the popup appears when required, pauses movement, and blocks left-click, touch, and Enter from advancing active Yarn dialogue. Cards should show portraits, age, and gender without preset names or Avatar numbers. The input should contain the current preset name and a persistent pale-blue outline. Opening should focus it automatically with a clearly brighter/thicker outline and lighter background. Clicking a card or other UI should remove focus and restore the pale-blue outline; clicking the input again should restore focus styling and keyboard input. Changing avatars before editing updates the default name; doing so after typing preserves custom text. Confirmation restores controls, saves avatar/display name, and updates Dashboard, Yarn `$playerDisplayName`, certificates, and transcripts. Also verify that existing NPC profile names such as Nick, Marry, and Sofia prevent confirmation, while Alex, Ben, Mia, Noah, and Emma remain allowed.
