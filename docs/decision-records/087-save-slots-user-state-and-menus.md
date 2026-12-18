# 087: Save slots, user state, and menus for an artist

Status: closed. 1.4 moved to the open questions of [`game/bodycheck/menus/`](../../game/bodycheck/menus/architecture.md#open-questions). Saving the user's state (§2) is issue #330, and the location and play time of a save (§3.1) are issue #331.

## Context

The inciting event (2026-12-17) was preparing the menus for a pixel artist. Neil changed the menus on the `file-select` branch to learn how Godot's interface works, and to make sure that the artist can do all of her work in the Godot editor. Start now opens a file select menu, as `075 §1.2` planned. The file select menu needs more than one save slot, which changed how slots are named, and which slot to play has to reach the play scene from the title screen.

Goals:

- The artist decorates the menus in the Godot editor, without changing code.
- A player chooses a save slot from a list, and the game remembers the last one.
- The settings that the options menu changes outlast the game.

Anti-goals:

- A text input for naming slots. It complicates console ports, and the artist would have to decorate it.
- One interface for playtesters and another for players.
- Implementing the persistence of settings, or the extra fields of a save, in this PR. Each gets a follow-on PR.

This record supersedes parts of `065 §3.5` and `065 §4.2`, which planned named slots, and settles `016 §3.3` and `073 §1.4`, which left open where settings are saved.

## 1. Save slots

- [x] 1.1 Are slots named or numbered?

  `065 §3.5` made a slot a name, with one slot, `default`. `065 §4.2` planned named slots, so that a playtester could keep checkpoints.

  Options:

  - (a) Named slots, with a text input in the menus.
  - (b) Named slots for playtesters only, and numbered slots for players.
  - (c) Numbered slots for everyone.

  Decision (Neil): (c). A text input is a complication for console ports, and the artist would have to decorate it. (b) is a middle ground that gives playtesters an interface that players don't have.

- [x] 1.2 What are the slots' files called?

  Decision (Neil): `game-NN.json` in `user://saves`, where `NN` is the slot's number in two digits, starting at `game-00.json`. A file kept aside is `game-NN.bad.json`. The prefix states what the file contains, and leaves room for other kinds of file in the same directory, such as `user.json` (§2) or `icon-NN.png`, if a screenshot taken at a save can save art production time.

  The old `default.json` is no longer read. Nobody has a save worth keeping.

- [x] 1.3 How many slots does the file select menu show?

  Decision (Neil): at least 4, because 4 file buttons, each with a 32×32 icon, fit on the screen. At most 100, the slots that two digits can number. During development, the menu shows one empty slot after the used ones, so that a new slot is always available.

- [ ] 1.4 How does the menu decide whether to show more than 4 slots, and when is it "during development"?

  To be settled when the first demo build is made. Options include `#if TOOLS`, a feature tag of the export, or always showing an empty slot after the used ones.

- [x] 1.5 What happens to the playtesters' checkpoints that `065 §4.2` planned?

  Decision (Neil, as Claude suggested): a checkpoint is a numbered slot. Starting from a checkpoint by copying it into the slot being played still waits for an in-game developer menu, as `065 §4.2` said. Until then, a slot's file can be copied by hand. Only the names are dropped.

- [x] 1.6 Which part reads the list of saves?

  The file select menu creates its buttons from `SaveStore` itself, so `menus/` now uses `state/`. Before, only `scenes/` used `SaveStore`. The alternative is for `Title` to read the saves and give the menu what each button shows.

  Decision (Neil, as Claude suggested): the menu reads them, as it does now. The dependency is light, two types, and it creates no cycle. The menu is the only part that shows the list.

## 2. User state and settings

- [x] 2.1 How does the chosen slot reach the play scene?

  `065 §3.5` said that `Play` owns the current slot. Godot's change of scene passes no arguments, so the title screen can't give the slot to `Play` directly.

  Decision (Neil): `UserState.Current` is a single object that lasts for the whole process. `Title` sets its `SaveSlot` when a game starts, and `Play` reads it to load and save. The scene that is running is the one that reads or changes it.

- [x] 2.2 What does user state contain?

  Decision (Neil): the current slot, and every setting that the options menu changes and that should outlast the game: the bindings of keys and buttons, the buses' volumes, the language, and the window's mode. The settings belong to the user, not to a save, so they are the same in every slot.

- [x] 2.3 Where is user state saved?

  Decision (Neil): in `user://user.json`. This is the settings file that `065 §3.5` said remembering the last slot would need, and it answers where settings are saved (`016 §3.3`, `073 §1.4`). `user://` is per user of the operating system on each machine, so the settings are also per machine, as issue #141 asks.

- [x] 2.4 Does `UserState` store a copy of the settings?

  Neil asked whether the window's mode is an engine setting. It is: Godot's `DisplayServer` stores it. The same is true of every other setting in the options menu. `AudioServer` stores the buses' volumes, `TranslationServer` stores the locale, and G.U.I.D.E's remapping configuration stores the bindings. So the window's mode is no special case.

  Options:

  - (a) `UserState` stores a copy of each setting, and the options menu changes the copy, which is applied to the engine.
  - (b) `UserState` stores no copy. Saving reads each setting from the engine, and loading applies each setting to the engine. In memory, `UserState` contains only what the engine has no place for, such as the current slot.

  Decision (Neil, as Claude suggested): (b). A copy is a second source for the engine's state, which can drift from it. The controls in the options menu already read the engine's state each time they are shown (`073 §1.4`).

- [x] 2.5 When is `user.json` read and written?

  It must be read before the first scene shows anything, including when the play scene starts directly with `--scene`, as probes and the editor's run of the current scene do. Options:

  - (a) Read it in an autoload, before the main scene.
  - (b) Read it the first time `UserState.Current` is used.

  It could be written when the options menu closes, when a game starts (to remember the slot), and when the game quits. Writing at each change is simpler, but a slider changes many times while it is dragged.

  Neil suggested properties that stand in for the engine's settings, and that save when they change. Claude advised against them, for two reasons. A property sees only the changes made through it, and some changes bypass it: Alt+Enter changes the window's mode directly, and G.U.I.D.E stores bindings in its own configuration. And each property would be a second way into the engine's state, which 2.4 avoids.

  Decision (Neil, as Claude suggested):

  - An autoload reads `user.json` when the game starts, so the settings apply before the first scene, even one started with `--scene`.
  - `UserState` contains a table of settings. Each entry has its key in the file, a getter that reads the engine, and a setter that applies a value to the engine. Saving reads every getter. Loading calls the setter of each key that the file contains, so a setting that the file lacks keeps the engine's default (2.6). Adding a setting adds an entry, and nothing else.
  - Whatever changes a setting requests a save after it changes the engine: the options menu's controls, and the handler of Alt+Enter. Because saving reads the engine, a request needs to say nothing about what changed.
  - A request marks the user state as changed. The file is written once no request has come for about half a second, so a dragged slider writes once, and also when the game quits.

- [x] 2.6 What is saved for the language before the player chooses one?

  If the file always contains a locale, the game stops following the operating system's language after its first run. Options:

  - (a) Save no locale until the player chooses one, and follow the operating system until then.
  - (b) Save the locale that the game started with.

  Decision (Neil): (a), so that the game follows the operating system's language until the player chooses another.

- [x] 2.7 Can the player go back to following the operating system's language?

  With 2.6 alone, choosing a language can't be undone. Neil suggested a language option that follows the operating system. Choosing it removes the locale from `user.json`.

  Decision (Neil, as Claude suggested): add it, as the first entry of `LanguageOptionButton`. Its label is translated and names the language it follows, such as "System (English)".

## 3. What a file button shows

- [x] 3.1 What does a file button show?

  Decision (Neil): the save's location, when it was last played, and its play time, beside a 32×32 icon. A slot with no save shows a button for a new game, which looks different.

  The save already contains when it was last saved. It doesn't contain the location or the play time, so the buttons show placeholders for those. The placeholders are all that the artist needs, so extending the save is a follow-on PR. `065 §3.5` expected play time to be added when a menu wants it.

## 4. Menus that an artist decorates

- [x] 4.1 What does the artist change, and what does the code depend on?

  Decision (Neil): the artist changes the menus' scenes in `game/assets/menus/` and `game/assets/title/`, and the menus' theme, `menu_theme.tres`. The code finds the nodes that it needs by their unique names, so the rest of each scene's layout is free to change. A choice about the look that the code must know about, and that the theme can't express, is in `MenuStyle`, such as which fault of the monitor's signal plays when a submenu opens.

- [x] 4.2 How does the artist see a list that the code fills in?

  Decision (Neil): the scene contains example children, such as file buttons with sample text, so the layout shows in the editor. The script removes them in `_Ready` and adds the real ones. A file button is a scene of its own, `file_button.tscn`, and so is the button for a new game, `file_new_button.tscn`.

- [x] 4.3 Where is the title's art?

  Decision (Neil): in `title_box.tscn`, which the main menu's main page contains. The file select menu leaves it out, because the art is large, and too busy to be behind a list of slots.

- [x] 4.4 Do the menus have panels?

  Decision (Neil): no, for minimalism. The artist may add them, or something like them, back.

- [x] 4.5 Which transitions have effects?

  Decision (Neil): opening and closing a submenu plays a fault of the monitor's signal, and so do starting, quitting and returning to the title screen. The title screen plays the recovery's fault when it starts. The pause menu has no effect when it opens or closes, because an effect when play resumes could disorient the player, and an effect when it opens would then be asymmetric. Its submenus have effects, like the main menu's.
