# `game/bodycheck/menus/`

Relevant decision records:
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [073: The pause menu](../../../docs/decision-records/073-pause-menu.md)

## What it is

This directory contains the scripts of the game's menus: the pause menu, the options screen, and the controls that set the game's settings. The menus are scenes made of Godot's own controls, in `game/assets/menus/`, so that they are laid out and decorated in the Godot editor. The scripts connect the scenes' controls to what they do (`073 §1.1`).

## What it is not for

Deciding when a menu is shown doesn't belong here. The top-level scene shows the pause menu by the game's mode, and acts on what the player chose in it, such as resuming or quitting.

Reading keys and buttons doesn't belong here either. The menus react to Godot's `ui_*` actions, which the game's input sends while the menu is open.

## The scenes

- `pause_menu.tscn` is the pause menu, a canvas layer whose script is `PauseMenu`. Its main page offers Resume, Options and Quit. Options replaces the main page with the options screen. Each time the menu is shown, it starts on its main page with Resume focused. `PauseMenu` raises `ResumePressed` and `QuitPressed`, and acts on neither itself.
- `options_menu.tscn` is the options screen, whose script is `OptionsMenu`. It has a tab for each group of settings, and a Back button that raises `Closed`. It is a scene of its own so that a main menu can use it too.
- `menu_theme.tres` is the menus' theme: the font, Fusion Pixel at 10 pixels, and the panels' style. It is where the menus are decorated.

Each script finds the nodes it needs by their unique names, which its doc comment lists. The rest of a scene's layout is free to change in the editor.

## The settings

The options screen's tabs are Audio, Video and Controls:

- **Audio** has a `BusVolumeSlider` for each of the `Master`, `Music` and `Sfx` buses. A slider sets its bus's volume on a linear scale, and mutes the bus at zero.
- **Video** has a `FullscreenToggle`, which switches the game's window between fullscreen and windowed. It is disabled while the game runs in the editor's Game tab, because Godot ignores changes to the mode of a window embedded there.
- **Controls** is a placeholder for remapping: a disabled button for each action's keyboard and gamepad binding.

`BusVolumeSlider` and `FullscreenToggle` are global classes, so they can be added in the editor like Godot's own controls. Each sets the engine's own state, and reads it back each time it is shown, so it stores no copy of the setting. Settings aren't saved, so they last until the game quits (`073 §1.4`).

## Open questions

- Where settings are saved, and when, is undecided (`016 §3.3`).
- Escape and Start close the whole menu from any screen, because they are the modes context's `menu` action. It is undecided whether the menu gets a way to go back one screen at a time (`073 §2.1`).
- Remapping is to use G.U.I.D.E's `GUIDERemapper`, with a dialog of the game's own (`073 §1.1`). It isn't built yet.
