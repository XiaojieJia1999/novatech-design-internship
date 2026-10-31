# MainMenu Button Styling

[中文](../../zh/12_%E9%80%9A%E7%94%A8%E9%85%8D%E7%BD%AE%E4%B8%8E%E6%95%B0%E6%8D%AE/MainMenu%E6%8C%89%E9%92%AE%E6%A0%B7%E5%BC%8F%E8%AF%B4%E6%98%8E.md) · **English**

## Scene Styling and Runtime Responsibilities

Fixed buttons in `Assets/Scenes/MainMenu.unity` store their Image, Button Color Tint, Outline, and text styling directly. `Canvas/ButtonEnterGame` is the style source; other menu buttons share its blue highlight, pressed, and selected states. Disabled colors are darker and grayer.

`Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` enables Continue / Load Game based on available saves and synchronizes text dimming. It also sets state colors for runtime save cards, Prev, and Next, without scanning the whole Canvas to overwrite fixed buttons' scene styles. The scene owns each button's position, size, wording, font size, and On Click bindings.

`Assets/Editor/ApplyMainMenuTheme.cs`, `SetupMainMenuSaveSlots.cs`, `AddExitToMainMenu.cs`, and `RestyleMainMenu.cs` are menu editing tools that write scene configuration. Existing manual changes in the current scene take precedence; do not regenerate the menu for routine wording edits.

## Enter Editor Web Entry

`Canvas/ButtonEnterEditor` invokes `OpenWebPage()` on `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs`, opening question administration in the system browser while the game stays in MainMenu.

The component's current `url` is:

`https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions`

The script accepts only valid absolute HTTP/HTTPS addresses; invalid addresses produce warnings. Change the Inspector Url field and ensure the button does not also retain an old `LoadScene()` binding. The website uses existing administrator login; Unity neither stores nor fills credentials. Clicking the entry itself creates no questions and triggers no AI. Access depends on network/service availability.

`Assets/Editor/CreateMainMenuScene.cs` includes the same web binding but is a complete creation tool, suitable only when rebuilding MainMenu is explicitly intended. See [Question Library and AI Generation](../91-tools/question-library-and-ai-generation.md).

## Verification

- Check consistent normal, hover, pressed, selected, and outline states for Continue, New Game, Load Game, Enter Editor, and Exit.
- Without saves, Continue / Load Game are dimmed and disabled; with saves, they return to normal.
- Check save cards, Close, Prev, and Next colors and actual operations. See [Save and Load](save-and-load.md) for listing/deletion confirmation.
- In Play Mode and the updated build, click Enter Editor and confirm the browser opens the configured page while the game stays in MainMenu. Correct static bindings do not prove browser opening, login, or server response has been tested.
