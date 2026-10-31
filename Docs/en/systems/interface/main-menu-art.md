# Main menu title, background, and credits

[中文](../../../zh/systems/interface/main-menu-art.md) · **English**

## Interface Composition

The main menu is `Assets/Scenes/MainMenu.unity`, titled `NovaTech Design Internship`. Its background depicts the NovaTech engineering internship environment. Title, buttons, and developer credits are separate Unity UI elements editable directly in the Inspector.

| Scene object | Content and responsibility |
|---|---|
| `Canvas/Title` | Two-line English title: `NovaTech Design` / `Internship`. |
| `Canvas/Curtain` | Full-screen background Image referencing `Assets/Resources/UI/MainMenu/novatech_design_internship_main_menu.png`. |
| `Canvas/Panel/MainMenuAuthorInfo` | Bottom-right developer credits. Current scene text starts `Developed by:` and lists Xiaojie Jia, Dr. Apoorv Bhatt, Hariharan Ravichandran, M.Sc, and Prof. Dr.-Ing. David Inkermann. |

The 16:9 background contains an engineering hall, product-design laboratory, conveyor prototype, instruments, and results displays. It contains no title/button text. The title/menu retain separate left-side layout, and bottom-right credits use scene TextMeshProUGUI.

## Editing and Tool Boundaries

Open `Assets/Scenes/MainMenu.unity` for routine edits. Change the Image component’s Source Image on `Canvas/Curtain`. Edit the title and credits in the TextMeshProUGUI components on `Canvas/Title` and `Canvas/Panel/MainMenuAuthorInfo`. Use each object’s RectTransform for position, size, and anchors. Save the scene and check both the Editor preview and the target window size.

See [MainMenu Buttons](main-menu-buttons.md) for visuals/web entry, and [Save and Load](../save-and-load.md) for Continue, New Game, and Load Game behavior.

## Verification

At Editor and target-build resolutions, check that the background covers the viewport, title/credits are fully readable, and menu buttons/popups are unobstructed. After branding edits, recheck existing Continue, New Game, Load Game, Enter Editor, and Exit operations.
