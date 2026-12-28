# `game/bodycheck/menus/`

Relevant decision records:
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [073: The pause menu](../../../docs/decision-records/073-pause-menu.md)
- [074: The interface's text, and translating it](../../../docs/decision-records/074-interface-text-and-translation.md)
- [075: The title screen](../../../docs/decision-records/075-title-screen.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)
- [077: Interface sounds](../../../docs/decision-records/077-interface-sounds.md)
- [087: Save slots, user state, and menus for an artist](../../../docs/decision-records/087-save-slots-user-state-and-menus.md)
- [089: A save's location and play time](../../../docs/decision-records/089-location-and-play-time.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [092: Deleting saves, and confirming it](../../../docs/decision-records/092-deleting-saves.md)
- [093: Controller buttons for the interface](../../../docs/decision-records/093-controller-buttons-for-the-interface.md)
- [095: Drop-down lists in low resolution](../../../docs/decision-records/095-low-resolution-drop-downs.md)
- [110: Showing and remapping the controls](../../../docs/decision-records/110-showing-and-remapping-controls.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)

## What it is

This directory contains the scripts of the game's menus: the main menu, the file select menu, the pause menu, the options screen, the developer menu, and the controls that set the game's settings. The menus are scenes made of Godot's own controls, in `game/assets/menus/`, so that they are laid out and decorated in the Godot editor. The scripts connect the scenes' controls to what they do (`073 §1.1`). An artist decorates the menus by changing their scenes and their theme, without changing code (`087 §4.1`). The rules for the menus' text, such as its size and the absence of tooltips, and how it is translated, are in [interface.md](../../../docs/designs/interface.md).

## What it is not for

Deciding when a menu is shown doesn't belong here. The top-level scenes show the main menu on the title screen and the pause menu by the game's mode, and act on what the player chose in them, such as starting, resuming or quitting. Playing the effects of a menu's transitions doesn't belong here either: a menu raises an event, and its owner plays the effect.

Reading keys and buttons doesn't belong here either. The menus react to Godot's `ui_*` actions, which the game's input sends while the menu is open. To remap an action, a menu asks the game's input for the next input that the player presses.

## The scenes

- `main_menu.tscn` is the main menu, a canvas layer whose script is `MainMenu`. Its main page shows the game's title, an instance of `assets/title/title_box.tscn`, and offers Start, Options and Quit. The title screen shows the menu over the title's art. Start replaces the main page with the file select menu, and Options with the options screen. The title is on the main page only, because it is large, and too busy to be behind a list of slots (`087 §4.3`). The menu starts on its main page with Start focused. `MainMenu` raises `GameStarted`, with the slot that the player chose, and `QuitPressed`, and acts on neither itself. The menu has no background of its own, so that the colour pass can recolour the art without recolouring the menu (`075 §2.3`).
- `file_select_menu.tscn` is the file select menu, whose script is `FileSelectMenu`. It lists a button for each save slot, and has a Back button that raises `ClosePressed`. It shows at least 4 slots, the number of buttons with a 32×32 icon that fit on the screen, and at least one empty slot, up to 100 (`087 §1.3`). It reads the saves itself, through `SaveStore`, and focuses the current slot of `UserState` when it opens (`087 §1.6`). Pressing a slot's button raises `GameStarted` with the slot. Pressing a save's delete button shows `confirmation_overlay.tscn`, and the menu deletes the save only if the player confirms (`092 §1.1`). The slot then shows as empty. If the save can't be deleted, the menu logs an error and the slot is unchanged. An unreadable save is logged as an error, and its slot shows as empty, because `SaveStore` has moved the file aside.
- `file_button.tscn` is the button of a slot that contains a save, whose script is `FileButton`. Its root is a container, which contains the button that starts the game. The button that deletes the save is inside the start button, so that the start button's focus border is as wide as an empty slot's (`092 §1.4`). It shows an icon, the save's location, when it was last played and its play time (`087 §3.1`). The location is the translated name of the save's area, and is empty for a save in no area, or from before areas were saved (`090 §3.7`). The play time is in hours, minutes and seconds, such as `1:02:03` (`089 §1.1`). Its labels show data, so they aren't translated.
- `file_new_button.tscn` is the button of an empty slot, which starts a new game in it. It looks different from a `FileButton`. Its script is `FileNewButton`, which adds nothing yet to `FileButtonBase`, the class that it shares with `FileButton`.
- `confirmation_overlay.tscn` asks the player to confirm or cancel something, and covers the menu that contains it. Its script is `ConfirmationOverlay`. The menu sets the overlay's text each time it shows the overlay, so that the text follows the locale, and hides it when it raises `OkPressed` or `CancelPressed`. The cancel button is focused when the overlay opens, so that pressing accept twice confirms nothing (`092 §1.3`). Its canvas layer has the role `CanvasRole.Modal`, because a menu can draw over an overlay on its own layer (`092 §3.1`). It is used instead of Godot's `ConfirmationDialog` because it is easier to style (`095 §2.2`).
- `binding_overlay.tscn` covers the options screen while the game waits for the player to press an input to bind, and shows which input cancels. Its script is `BindingOverlay`. It has no buttons, because every key and button is an answer.
- `pause_menu.tscn` is the pause menu, a canvas layer whose script is `PauseMenu`. Its main page offers Resume, Options, Developer and Return to Title. Options replaces the main page with the options screen, and Developer with the developer menu. Each time the menu is shown, it starts on its main page with Resume focused. `PauseMenu` raises `ResumePressed` and `ReturnToTitlePressed`, and acts on neither itself.
- `options_menu.tscn` is the options screen, whose script is `OptionsMenu`. It has a tab for each group of settings, and a Back button that raises `Closed`. It is a scene of its own so that the main menu and the pause menu share it.
- `developer_menu.tscn` is the developer menu, whose script is `DeveloperMenu`. It is a scrollable list of controls that change the game being played, and a Back button that raises `Closed`. Its only control so far sets the disposition of the facility's robots. The menu reads and changes the `GameState` that its `GameStateSource` supplies. `Play` supplies that function to `PauseMenu`, because `Play` replaces its `GameState`, such as after a death. What the menu changes is part of the game's state, so the next save contains it.
- `menu_theme.tres` is the menus' theme: the font, Fusion Pixel at 12 pixels, and the controls' styles, including the `FlatButton` variation that the file buttons use. It is where the menus are decorated. The menus have no panels, for minimalism, but the artist may add them back (`087 §4.4`). The pause menu must stay legible over the map as well as over the game (`111 §2.2`). The developer menu is the exception: it has a panel, so that its text is always legible. The theme names the font's Latin version, which the project's settings remap for each locale that has a version of its own.

Each script finds the nodes it needs by their unique names, which its doc comment lists. The rest of a scene's layout is free to change in the editor. A list that a script fills in, such as the file select menu's slots, contains examples in its scene, so that the artist sees the layout in the editor. The script removes them when it is ready (`087 §4.2`).

## Going back

The button that leaves a screen, such as Back, the confirmation's cancel button or the pause menu's Resume, is a `CancelButton`, which `ui_cancel` also presses while the button is visible. So Escape, and the gamepad's Start and the button that cancels, do the same as that button (`093 §2.1`, `111 §3.2`). A player can press any of them repeatedly to leave the pause menu from any screen. The main menu's main page has no such button, so it doesn't react. It handles `ui_cancel` in `_UnhandledInput`, because a button's shortcut doesn't react to the actions that the game's input sends (`092 §2.1`). Godot passes that input to the last node in the tree first, so an overlay must come after the Back button of the screen that it covers.

Escape and Start are also the modes context's `menu` action, which opens the pause menu. The mode manager ignores that action while the menu is open, so there they only cancel (`111 §3.1`). If the pause menu gets a confirmation, cancelling closes only the confirmation, because the last visible `CancelButton` in the tree is pressed (`111 §3.3`). The input that opens the map does nothing in the menu (`111 §1.2`).

## Transitions

The main menu and the pause menu raise `SubmenuOpening` and `SubmenuClosing` when a submenu opens or closes, and the top-level scene that owns the menu plays a fault of the monitor's signal for each. `MenuStyle` names those faults. It contains the choices about the menus' look that code must know about and that the theme can't express. The pause menu itself has no effect when it opens or closes, because an effect when play resumes could disorient the player, and an effect only when it opens would be asymmetric (`087 §4.5`).

## The settings

The options screen's tabs are Appearance, Sound and Controls:

- **Appearance** has a `LanguageOptionButton` and a `FullscreenToggle`. The option button sets the game's locale. Its first entry follows the operating system's language, and names it, such as "System (English)" (`087 §2.7`). Then it lists English and the locale of each translation, each by its own name. The toggle switches the game's window between fullscreen and windowed, and follows the window's mode when Alt+Enter changes it (`076 §1.2`). It is disabled while the game runs in the editor's Game tab, because Godot ignores changes to the mode of a window embedded there, and its label states that, because the interface has no tooltips.
- **Sound** has a `BusVolumeSlider` for each of the `Master`, `Music` and `Sfx` buses. A slider sets its bus's volume on a linear scale, and mutes the bus at zero. The interface's sounds have no slider of their own, so `Master` sets their volume (`077 §2.1`).
- **Controls** remaps the controls, by the rules in [interface.md](../../../docs/designs/interface.md#remapping-the-controls). Its script is `ControlsMenu`. It has a `BindingButton` for each action's key, and one for its gamepad button, a drop-down for the stick that moves the player, and a button for each device that restores its defaults. A `BindingButton` names its action and its device in the inspector, so an artist can arrange the buttons freely. Pressing one opens the `BindingOverlay`, waits for an input with `GameInput.ListenForInput`, and binds it with the root's `Remapping`. The top-level scene supplies the `GameInput` to the menu.

`BusVolumeSlider`, `FullscreenToggle` and `LanguageOptionButton` are global classes, as `CancelButton`, `DropDown`, `BindingButton` and `ControlsMenu` are, so they can be added in the editor like Godot's own controls. Each of the first three sets the engine's own state, and reads it back each time it is shown, so it stores no copy of the setting. After each change, it requests a save of the user's state, which contains the settings ([`state/`](../state/architecture.md#user-state)).

## Open questions

- How the game tells development from a release is to be decided for the first demo build (`087 §1.4`). The same criterion is to decide whether the file select menu shows more than 4 slots, and whether the pause menu shows its Developer button. For now, every build always shows an empty slot and the Developer button.
