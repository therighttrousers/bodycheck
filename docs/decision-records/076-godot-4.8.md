# 076: Upgrading to Godot 4.8

Status: closed.

## Context

The inciting event (2026-12-10) was the release of Godot 4.8, and Neil's upgrade from 4.7.2 for issue #288. Neil changed the version in `scripts/dev-setup.ps1`, and opened the editor, which changed the game's project files and added settings to the SVG files' `.import` files. The game worked in manual testing, and the tests passed.

Goals:

- Move to 4.8 with no build warnings.
- Use what 4.8 adds, where that is cheap.
- Remove workarounds for engine bugs that 4.8 fixes.

The [migration guide](https://docs.godotengine.org/en/4.8/tutorials/migrating/upgrading_to_godot_4.8.html) lists no breaking change that affects the game. The build reported six deprecation warnings, for settings of `Generic6DOFJoint3D` that 4.8 renames. The code uses the new names. `BodyCheck.Core` references the `Godot.SourceGenerators` package by version, which the editor doesn't change, so that was changed by hand.

## 1. Changes in the engine's behaviour

- [x] 1.1 Can the calls to `Finalizers.RunPending` be removed?

  They work around a race inside Godot, between .NET's finalizer thread and the engine (`073 §1.5`, `075 §1.3`). The 4.8 changelog lists some fixes for leaks and for objects' lifetimes.

  Checked (Claude): the race is still there. In a copy of the repository, `RunPending` was disabled, and another thread collected garbage every millisecond, so that finalizers ran during loads and at exit. The game then switched from the title screen to play, and quit, 100 times in each version of Godot:

  | | 4.7.2 | 4.8 |
  |---|---|---|
  | Runs that logged `Handle is not initialized` | 41 | 49 |
  | Runs that crashed | 15 | 14 |

  Without the thread that collects garbage, neither version logged the error in the runs that were tried, 4.7.2 included. So a quiet run without it says nothing about the race.

  Decision (Neil): the calls stay.

- [x] 1.2 4.8 adds a shortcut, Alt+Enter, that toggles fullscreen. It also pressed the focused button, because the menu's `ui_accept` includes Enter. What do we do about that?

  Options:

  - (a) Turn off the shortcut in the project's settings.
  - (b) In the menu's input context, make Enter match only without other modifiers, as the debug keys do.
  - (c) `GameInput` consumes the shortcut before G.U.I.D.E sees it.

  Decision (Neil): Alt+Enter toggles fullscreen, and doesn't press the button.

  Decision (Claude, during implementation): (c). With (b), a player who releases Alt before Enter would still press the button, because G.U.I.D.E would then see Enter pressed with no modifier. For the same reason, `GameInput` also consumes the repeats of a held Enter. The fullscreen toggle now follows the window's mode when the shortcut changes it.

- [x] 1.3 The editor now shows a running game in its main window. Can the fullscreen toggle be enabled there?

  Checked (Neil): no. Godot still can't make an embedded window fullscreen, so the toggle stays disabled in the editor (`074 §1.1`).

- [x] 1.4 Do we adopt 4.8's new defaults?

  4.8 turns on multi-bounce ambient occlusion, ignores gamepads while the window isn't focused, and chooses which control gets focus by a new method. These apply only to new projects, so the game keeps the old behaviour.

  Decision (Neil): leave them off.

## 2. New features

- [x] 2.1 4.8 adds physics queries that write into a result object that the caller supplies, such as `IntersectRayInto`. Do we use them?

  Decision (Neil): yes, in this upgrade. They can speed up corner correction now, and any ray casts added later.

  Decision (Claude, during implementation): each `Entity` creates its queries' parameters, shapes and results when it first needs them, and reuses them. So a query no longer creates objects that only a finalizer releases, which also gives the race in 1.1 less to work with.

  Measured (Claude), in the editor's build, each query called 20,000 times in a small room:

  | Method | Before | After |
  |---|---|---|
  | `RoomToMove` | 11.6 µs, 360 B | 7.8 µs, 0 B |
  | `GetNearestContact` | 9.2 µs, 648 B | 1.3 µs, 0 B |
  | `CastRay` | 8.2 µs, 976 B | 0.5 µs, 0 B |

  The bytes are those allocated on .NET's heap for each call.

- [x] 2.2 What about UI sounds in themes, `Trail3D`, and the editor's preview of pseudolocalization?

  Decision (Neil): each is separate work. Sounds and trails will come in naturally when the menu is redecorated, when the phase effect is remade, and with robots and turrets that launch rockets. Trying pseudolocalization is issue #289.
