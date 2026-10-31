# MainMenu Branding and Background

[中文](../../zh/12_%E9%80%9A%E7%94%A8%E9%85%8D%E7%BD%AE%E4%B8%8E%E6%95%B0%E6%8D%AE/MainMenu%E5%93%81%E7%89%8C%E4%B8%8E%E8%83%8C%E6%99%AF%E8%AF%B4%E6%98%8E.md) · **English**

## Interface Composition

The main menu is `Assets/Scenes/MainMenu.unity`, titled `NovaTech Design Internship`. Its background depicts the NovaTech engineering internship environment. Title, buttons, and developer credits are separate Unity UI elements editable directly in the Inspector.

| Scene object | Content and responsibility |
|---|---|
| `Canvas/Title` | Two-line English title: `NovaTech Design` / `Internship`. |
| `Canvas/Curtain` | Full-screen background Image referencing `Assets/Resources/UI/MainMenu/novatech_design_internship_main_menu.png`. |
| `Canvas/MainMenuAuthorInfo` | Bottom-right developer credits. Current scene text starts `Developed by:` and lists Xiaojie Jia, Dr. Apoorv Bhatt, Hariharan Ravichandran, M.Sc, and Prof. Dr.-Ing. David Inkermann. |

The 16:9 background contains an engineering hall, product-design laboratory, conveyor prototype, instruments, and results displays. It contains no title/button text. The title/menu retain separate left-side layout, and bottom-right credits use scene TextMeshProUGUI.

## Editing and Tool Boundaries

For routine maintenance, edit existing scene text, layout, fonts, or Sprites directly. `Assets/Editor/UpdateMainMenuBranding.cs` is a branding configuration tool whose `AuthorText` remains the old default `Author: 51710`, unlike current scene credits. Rerunning it overwrites related settings; tool defaults are not authoritative for current scene content.

See [MainMenu Buttons](main-menu-buttons.md) for visuals/web entry, and [Save and Load](save-and-load.md) for Continue, New Game, and Load Game behavior.

## Verification

At Editor and target-build resolutions, check that the background covers the viewport, title/credits are fully readable, and menu buttons/popups are unobstructed. After branding edits, recheck existing Continue, New Game, Load Game, Enter Editor, and Exit operations.
