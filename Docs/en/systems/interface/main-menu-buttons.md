# Main menu buttons and the question editor link

[中文](../../../zh/systems/interface/main-menu-buttons.md) · **English**

## Scene Styling and Runtime Responsibilities

Fixed buttons in `Assets/Scenes/MainMenu.unity` store their Image, Button Color Tint, Outline, and text styling directly. `Canvas/ButtonEnterGame` is the style source; other menu buttons share its blue highlight, pressed, and selected states. Disabled colors are darker and grayer.

`Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` binds Continue, New Game, and Load Game at runtime. It enables Continue and Load Game when saves exist, updates their text dimming, and sets state colors for generated save cards, Prev, and Next. The scene stores the fixed buttons’ positions, sizes, labels, and font sizes.

Under the primary `Canvas` in MainMenu, select `ButtonContinueGame`, `ButtonEnterGame` (New Game), `ButtonLoadGame`, `ButtonEnterEditor`, or `ButtonExit`. Edit the Image, Button Color Tint, Outline, and child text in the Inspector. Edit the exit confirmation UI on `Canvas/ExitConfirmPanel`. When setting up the save-slot UI, `Tools/MainMenu/Setup Save Slots` in `Assets/Editor/SetupMainMenuSaveSlots.cs` configures the menu buttons, `Canvas/LoadGamePanel`, and save controller references, then saves MainMenu. It reapplies the affected buttons’ positions and styles.

## Enter Editor Web Entry

`Canvas/ButtonEnterEditor` invokes `OpenWebPage()` on `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs`, opening question administration in the system browser while the game stays in MainMenu.

The component's current `url` is:

`https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions`

The script accepts only valid absolute HTTP/HTTPS addresses; invalid addresses produce warnings. Change the Inspector Url field and ensure the button does not also retain an old `LoadScene()` binding. The website uses existing administrator login; Unity neither stores nor fills credentials. Clicking the entry itself creates no questions and triggers no AI. Access depends on network/service availability.

`Assets/Editor/CreateMainMenuScene.cs` writes an empty scene to `Assets/Scenes/MainMenu.unity`, then creates a basic menu and the Enter Editor web binding. Use it only when a full rebuild of the base menu is intended. See [Question Library and AI Generation](../../backend/question-library.md).

## Verification

- Check consistent normal, hover, pressed, selected, and outline states for Continue, New Game, Load Game, Enter Editor, and Exit.
- Without saves, Continue / Load Game are dimmed and disabled; with saves, they return to normal.
- Check save cards, Close, Prev, and Next colors and actual operations. See [Save and Load](../save-and-load.md) for listing/deletion confirmation.
- In Play Mode and the updated build, click Enter Editor and confirm the browser opens the configured page while the game stays in MainMenu. Correct static bindings do not prove browser opening, login, or server response has been tested.
