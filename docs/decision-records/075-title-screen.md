# 075: The title screen

Status: open, for Neil's review. The decisions marked "Claude, during implementation" are proposals until Neil confirms them.

## Context

The inciting event (2026-12-08) was issue #286, which adds a placeholder title screen with a main menu. Neil started it: he chose the font Bold Type and copied the pause menu into `main_menu.tscn`, with a title and a background. A pixel artist is to replace the placeholder later.

Goals, from Neil:

- The main menu's Options works, and so do Start and Quit.
- The menu is drawn at 320x240, and the resolution doesn't change when the player starts a game.
- A command-line switch starts the play scene instead of the title screen.
- A Spanish translation tests whether the title's font works for other languages written in Latin script.

Anti-goals:

- Designing the title image, or how it suggests 1980s propaganda in each language. That is the artist's job.

## 1. The title screen

- [x] 1.1 How is the menu drawn at 320x240, without changing the resolution when a game starts?

  Options:

  - (a) One top-level scene for the title screen and play, which shows the menu or the world in one `WorldViewportContainer`.
  - (b) A top-level scene of its own, `Title`, with its own `WorldViewportContainer` at the same resolution. Start switches to `play.tscn`.
  - (c) Godot's stretch mode, which draws the whole window at 320x240. The debug overlay, which is drawn at the window's resolution (`008 §2.3`), would be drawn at 320x240 too.

  Decision (Claude, during implementation): (b). Both scenes draw at 320x240 with the same whole-number scale, so the player sees no change of resolution, only a change of scene. `Play` stays as it is, and the scenes follow the existing rule that a top-level scene is one that Godot switches between. `WorldViewportContainer` needs no change: it shows any scene, and only its name and its telemetry assume a world.

  Decision (Neil): rename it `LowResViewportContainer`, and its `World` property `Viewport`, since it no longer shows only the world.

- [x] 1.2 What is the switch that skips the title screen?

  Options:

  - (a) Godot's own `--scene <path>`, which starts a scene in place of the main scene.
  - (b) An argument of the game's own after `--`, which `Title` reads, and on which it switches to `play.tscn` at once.

  Decision (Claude, during implementation): (a). It needs no code, and the play scene then starts exactly as it did when it was the main scene. The arguments that `Play` reads, such as a world's name and `--probe=`, need it.

  Decision (Neil): `play.cmd` doesn't pass it, so playtesting starts at the title screen. Start will lead to a screen for choosing a save slot, which is more useful for playtesting than the save in slot 0.

- [x] 1.3 What about the `Handle is not initialized` errors after Start?

  In captures, about half the switches from the title screen to play logged `Handle is not initialized` from Godot's C# bridge, while `Play` loaded the environments' decorations, which are resources with C# scripts. Starting `play.tscn` directly logged none in ten runs. The title screen leaves garbage, and a finalizer on .NET's finalizer thread can release the handle of a cached resource while Godot uses it.

  Decision (Claude, during implementation): `Play` runs the pending finalizers on the main thread before it builds its first world, as it already did before quitting (`073 §1.5`). Both now call `Finalizers.RunPending`. Ten switches then logged no errors. The same race could still happen when the garbage collector runs during a later load, such as F5.

  Decision (Neil): `Finalizers` belongs in the root, so that the tests' `RoomRun` uses it too. `Title` also runs the pending finalizers when it starts, since it can now replace `Play`.

- [x] 1.4 How does the player leave a game?

  Decision (Neil): the pause menu's Quit becomes Return to Title. The main menu's Quit quits the game.

  Decision (Claude, during implementation): `GameModeManager` unpauses the tree and sets the time scale to 1 when it leaves the tree, and `Muffler` disables its filter, since otherwise the title screen would be paused, and its sound muffled.

  Decision (Claude, during implementation, after Neil saw the errors): `Title` and `Play` defer the change of scene with `CallDeferred`. `ChangeSceneToFile` removes the current scene from the tree at once, while the viewport is still passing on the button's press, and the viewport then logged `Condition "!is_inside_tree()" is true` from `is_input_handled` and `_push_unhandled_input_internal`. Deferred, three round trips logged none.

## 2. Text

- [x] 2.1 What is the title?

  Decision (Neil): a placeholder label in Bold Type, which a localized title image is to replace. In English, the lettering should have its own personality but suggest 1980s propaganda, with bold angles and shades of orange like Soviet posters.

- [x] 2.2 How is the title font tested with another Latin-script language?

  Decision (Neil): a Spanish translation of the title, *Núcleo Botota*, which has an accented letter.

  Decision (Claude, during implementation): the Spanish translation has only the title and the name of the language, since each kind of text is translated into a sample of languages, and the interface's first is Simplified Chinese.

  Decision (Neil): translate the main menu's buttons into Spanish too. Bold Type is likely to be used only to make images, such as the title image, so the missing punctuation matters little. Bold Type is imported like the menus' font, without antialiasing, hinting, subpixel positioning or system fallback. It has the characters of ISO 8859-1, but not `¡`, `¿` or the hyphen.

- [x] 2.3 Does the colour pass recolour the title screen?

  Neil tried the colour pass on the title screen, and liked it on the title but not on the menu.

  Decision (Neil): separate the title's art from the main menu, so that a colour pass can sit between them. Whether the final title screen keeps it is undecided. It would suit a title image that a shader animates, or save the artist from quantizing and dithering by hand.

  Decision (Claude, during implementation): the art is `assets/title/title_art.tscn`, a control on the viewport's default canvas layer, which is the world's. `Title` adds a `ColorPass` above it, and the main menu above that, on the interface's layer.
