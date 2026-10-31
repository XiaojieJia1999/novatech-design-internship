# Main menu buttons and the question editor link

[中文](../../../zh/systems/interface/main-menu-buttons.md) · **English**

In the main menu, choose **New Game** to start an internship, **Continue** to return to the most recently saved slot, or **Load Game** to choose another slot. **Enter Editor** opens the question administration page in a browser and leaves the game at the menu. [Save slot controls](../save-and-load.md)

## Scene Styling and Runtime Responsibilities

Fixed buttons in `Assets/Scenes/MainMenu.unity` store their Image, Button Color Tint, Outline, and text styling directly. `Canvas/ButtonEnterGame` is the style source; other menu buttons share its blue highlight, pressed, and selected states. Disabled colors are darker and grayer.

`Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` binds Continue, New Game, and Load Game at runtime. It enables Continue and Load Game when saves exist, updates their text dimming, and sets state colors for generated save cards, Prev, and Next. The scene stores the fixed buttons’ positions, sizes, labels, and font sizes.

Under the main `Canvas` in MainMenu, select `ButtonContinueGame`, `ButtonEnterGame` (New Game), `ButtonLoadGame`, `ButtonEnterEditor`, or `ButtonExit`. Edit the Image, Button Color Tint, Outline, and child text in the Inspector. Edit exit confirmation on `Canvas/ExitConfirmPanel` and the save list and deletion confirmation under `Canvas/LoadGamePanel`. After changing layout or references, check the Continue, Load, and cancel actions.

## Enter Editor Web Entry

`Canvas/ButtonEnterEditor` invokes `OpenWebPage()` on `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs`, opening question administration in the system browser while the game stays in MainMenu.

Choose **Enter Editor** to open the service configured for this game. For a self-hosted service, set the component's `url` to `/admin/questions` on your own domain, for example `https://backend.example.com/admin/questions`.

The script accepts only valid absolute HTTP/HTTPS addresses; invalid addresses produce warnings. Change the Inspector Url field and ensure the button does not also retain an old `LoadScene()` binding. The website uses existing administrator login; Unity neither stores nor fills credentials. Clicking the entry itself creates no questions and triggers no AI. Access depends on network/service availability.

In the button Inspector, check the On Click target and its `OpenWebPage()` method. For editing, review, and publication in the web interface, see [Question Library and AI Generation](../../backend/question-library.md).

## Verification

- Check consistent normal, hover, pressed, selected, and outline states for Continue, New Game, Load Game, Enter Editor, and Exit.
- Without saves, Continue / Load Game are dimmed and disabled; with saves, they return to normal.
- Check save cards, Close, Prev, and Next colors and actual operations. See [Save and Load](../save-and-load.md) for listing/deletion confirmation.
- In Play Mode and the updated build, click Enter Editor and confirm the browser opens the configured page while the game stays in MainMenu. Correct static bindings do not prove browser opening, login, or server response has been tested.
