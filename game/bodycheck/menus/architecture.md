# `game/bodycheck/menus/`

Relevant decision records:
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [073: The pause menu](../../../docs/decision-records/073-pause-menu.md)
- [074: The interface's text, and translating it](../../../docs/decision-records/074-interface-text-and-translation.md)
- [075: The title screen](../../../docs/decision-records/075-title-screen.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)
- [077: Interface sounds](../../../docs/decision-records/077-interface-sounds.md)

## What it is

This directory contains the scripts of the game's menus: the main menu, the pause menu, the options screen, and the controls that set the game's settings. The menus are scenes made of Godot's own controls, in `game/assets/menus/`, so that they are laid out and decorated in the Godot editor. The scripts connect the scenes' controls to what they do (`073 §1.1`). The rules for the menus' text, such as its size and the absence of tooltips, and how it is translated, are in [interface.md](../../../docs/designs/interface.md).

## What it is not for

Deciding when a menu is shown doesn't belong here. The top-level scenes show the main menu on the title screen and the pause menu by the game's mode, and act on what the player chose in them, such as starting, resuming or quitting.

Reading keys and buttons doesn't belong here either. The menus react to Godot's `ui_*` actions, which the game's input sends while the menu is open.

## The scenes

- `main_menu.tscn` is the main menu, a canvas layer whose script is `MainMenu`. Its main page offers Start, Options and Quit, and the title screen shows it over the title's art. Options replaces the main page with the options screen. It starts on its main page with Start focused. `MainMenu` raises `StartPressed` and `QuitPressed`, and acts on neither itself. The menu has no background of its own, so that the colour pass can recolour the art without recolouring the menu (`075 §2.3`).
- `pause_menu.tscn` is the pause menu, a canvas layer whose script is `PauseMenu`. Its main page offers Resume, Options and Return to Title. Options replaces the main page with the options screen. Each time the menu is shown, it starts on its main page with Resume focused. `PauseMenu` raises `ResumePressed` and `ReturnToTitlePressed`, and acts on neither itself.
- `options_menu.tscn` is the options screen, whose script is `OptionsMenu`. It has a tab for each group of settings, and a Back button that raises `Closed`. It is a scene of its own so that the main menu and the pause menu share it.
- `menu_theme.tres` is the menus' theme: the font, Fusion Pixel at 12 pixels, and the panels' style. It is where the menus are decorated. The theme names the font's Latin version, which the project's settings remap for each locale that has a version of its own.

Each script finds the nodes it needs by their unique names, which its doc comment lists. The rest of a scene's layout is free to change in the editor.

## The settings

The options screen's tabs are Appearance, Sound and Controls:

- **Appearance** has a `LanguageOptionButton` and a `FullscreenToggle`. The option button lists English and the locale of each translation, each by its own name, and sets the game's locale. The toggle switches the game's window between fullscreen and windowed, and follows the window's mode when Alt+Enter changes it (`076 §1.2`). It is disabled while the game runs in the editor's Game tab, because Godot ignores changes to the mode of a window embedded there, and its label states that, because the interface has no tooltips.
- **Sound** has a `BusVolumeSlider` for each of the `Master`, `Music` and `Sfx` buses. A slider sets its bus's volume on a linear scale, and mutes the bus at zero. The interface's sounds have no slider of their own, so `Master` sets their volume (`077 §2.1`).
- **Controls** is a placeholder for remapping: a disabled button for each action's keyboard and gamepad binding.

`BusVolumeSlider`, `FullscreenToggle` and `LanguageOptionButton` are global classes, so they can be added in the editor like Godot's own controls. Each sets the engine's own state, and reads it back each time it is shown, so it stores no copy of the setting. Settings aren't saved, so they last until the game quits (`073 §1.4`).

## Open questions

- Where settings are saved, and when, is undecided (`016 §3.3`).
- Escape and Start close the whole menu from any screen, because they are the modes context's `menu` action. It is undecided whether the menu gets a way to go back one screen at a time (`073 §2.1`).
- Remapping is to use G.U.I.D.E's `GUIDERemapper`, with a dialog of the game's own (`073 §1.1`). It isn't built yet.
