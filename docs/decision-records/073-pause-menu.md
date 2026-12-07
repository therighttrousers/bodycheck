# 073: The pause menu

Status: closed. The outcomes are in the design docs of [the menus](../../game/bodycheck/menus/architecture.md), [the top-level scenes](../../game/bodycheck/scenes/architecture.md) and [rendering](../designs/rendering.md). Unsettled items moved to the menus' open questions.

## Context

The inciting event (2026-12-06) was issue #278, which replaces the placeholder pause menu with one that works but isn't decorated yet. Before this record, `PauseMenuOverlay` was a panel with one label, built in code.

Goals, from the issue:

- The menu works, and gives Emma something to decorate.
- It shares what it can with the main menu that will come later.
- It is a reasonable approximation of the production pause menu.
- It has placeholders for what is known to come, such as remapping keys and buttons, and volume.
- Its layout and decoration are edited in the Godot editor.
- If there is a standard way to build it, or a standard library for it, the game uses that.

Record 072 already decided how the menu reads its input. The menu stays in the game's viewport, so that it shares the game's pixel grid (`072 §1.1`). The menu input context sends Godot's `ui_accept` and `ui_*` directions, so the menu is built from Godot's own controls with their focus navigation (`072 §2.3`).

## 1. The menu

- [x] 1.1 Is the menu built with a library, or from the game's own scenes?

  The most used library for menus in Godot is Maaack's Menus Template, an addon under the MIT licence, written in GDScript. It brings a main menu, options menus with audio, video and input remapping, credits and a scene loader. Its pause menu is in Maaack's larger Game Template.

  Options:

  - (a) Maaack's template. It adds autoloads of its own, a scene loader, and input remapping on Godot's `InputMap`. The game's input goes through G.U.I.D.E, and the `ui_*` actions have no keys of their own while the game runs (`072 §2.3`), so its remapping would conflict with G.U.I.D.E and its scene loading would duplicate `Play`'s.
  - (b) The game's own scenes, made of Godot's controls, with one theme for their decoration. Remapping, when it comes, uses G.U.I.D.E's `GUIDERemapper`, which G.U.I.D.E expects each game to build a dialog for.
  - (c) The game's own scenes, with the layout of Maaack's screens copied as a model.

  Decision (Neil): (b).

  Rationale (Claude): Godot's controls in scenes are the standard way. They are laid out and decorated in the editor, and a theme decorates all of them in one place. The library's main value is its input remapping and scene loading, and the game would have to remove both.

- [x] 1.2 Which of the menu's items work now?

  Options: resume, quit, volume sliders, a fullscreen toggle. The items that don't work yet are shown as disabled placeholders.

  Decision (Neil): all four.

- [x] 1.3 Where are the menu's code and scenes?

  Decision (Claude, during implementation): a new part of the game's code, `game/bodycheck/menus/`, because the options screen and its controls are to be shared with the main menu, which isn't an overlay. The scenes and the theme are in `game/assets/menus/`. `PauseMenuOverlay` is removed, and the pause menu's scene is the canvas layer that it was.

- [x] 1.4 Are the volumes and the window mode saved?

  Decision (Claude, during implementation): not yet. The sliders and the toggle set the engine's own state, the buses' volumes and the window's mode, and read it back when they are shown. They store no copy of it. Where settings are saved, and when, is still undecided (`016 §3.3`), so the settings last until the game quits.

- [x] 1.5 How does the game quit?

  The [top-level scenes' doc](../../game/bodycheck/scenes/architecture.md) asked that quitting from the menu and closing the window share one path, which flushes files, runs the garbage collector, waits for its finalizers and then quits, because of a crash inside Godot at exit (godotengine/godot#89188).

  Decision (Claude, during implementation): `Play` turns off the tree's automatic quit, and quits in one method for both the menu's Quit and the window's close request. There are no files to flush, since `SaveStore` closes each file as it writes it.

## 2. Left open

- [ ] 2.1 Can the menu be backed out of one screen at a time? Escape and Start close the whole menu, from any screen, because they are the modes context's `menu` action. A `ui_cancel` action in the menu context could go back one screen, but then the menu action and `ui_cancel` would share keys.
