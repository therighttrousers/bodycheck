# 098: Parts that top-level scenes share

Status: closed. The outcomes are in the [scenes'](../../game/bodycheck/scenes/architecture.md) and [content's](../../game/bodycheck/content/architecture.md) architecture docs, and in the [high-level design](../designs/high-level-design.md#meaningful-choices-happen-only-in-play). Which statistics the credits show (3.3) is an open question in the scenes' doc.

## Context

The inciting event (2026-12-21) was issue #322, a refactoring of `Play`. `Play` had about 930 lines, and `Title` had its own copies of some of them. At least two more top-level scenes are coming: an opening cutscene and the credits (#200).

Goals:

- `Play` is smaller and easier to follow.
- A new scene can show the game's view, play music, show dialogue, and quit or change scene without copying code from `Title` or `Play`.

Anti-goals:

- Changing what the player sees.
- Moving `LoadWorld`, or the pending save or death, out of `Play`. They connect everything else, so moving them would only hide that behind callbacks.

## 1. What scenes share

- [x] 1.1 Do scenes share a base class, or parts that each scene adds?

  Decision (issue #322): small parts that a scene adds, so that each scene uses only what it needs.

- [x] 1.2 What are the parts?

  Decision (Claude, then Neil):

  - `GameView` is the low-resolution container with the colour pass and the monitor's signal. Claude first made it a subclass of `LowResViewportContainer`. Neil asked whether anything used the container without the monitor's signal, and nothing but tests did, so the two are one class, named `GameView`.
  - `SceneExit` contains every rule of leaving a scene, for a change of scene and for quitting. A scene does its own work in the event `Leaving`, which is raised in both cases, and in a callback just before a change of scene.
  - `GameInput.StopReading` turns off all input for good. Before, a change of the game's mode while the game was quitting enabled the input again.
  - `DialogueBox` needs a world only when a dialogue requests an action.

- [x] 1.3 Does music without a world need a part of its own?

  Options:

  - (a) A node that starts a cue, and fades it out when the scene leaves.
  - (b) The music director's own cues, as they are.

  Decision (Neil, as Claude suggested): (b). A scene pushes a cue, disposes of it in `SceneExit.Leaving`, and sets `SceneExit.MinTime` to the fade's time. That is three lines, so a node would only wrap the cue's handle.

## 2. Where the parts belong

- [x] 2.1 Where does `SceneExit` belong?

  It can be built without any one scene. It uses both `look/` and `input/`, and neither is about leaving a scene.

  Options:

  - (a) A new part, `transitions/`.
  - (b) `scenes/`, beside the scenes that use it.

  Claude chose (a), because `scenes/` was only for what can't be built without one scene.

  Decision (Neil): (b). Nothing else will use `SceneExit`, and `transitions/` would never gain another class.

- [x] 2.2 Where does reading the levels and configurations belong?

  It uses only Core, and can be built without any scene. No existing part reads files that Godot doesn't import, other than `state/`, whose files are the game's state.

  Decision (Neil, as Claude suggested): a new part, `content/`, with a class for the list of worlds and one for the list of configurations. Loading and saving the slot belongs in `state/`, as `SavedGame`.

  Rationale (Neil): these classes may well gain other consumers.

## 3. The game's state outside play

- [x] 3.1 Does the player make meaningful choices outside normal gameplay, which is the play scene?

  Decision (Neil): no. It is a design goal not to require any. The opening cutscene has none, because progression is on rails at the start of the game, when the player has little context with which to make a meaningful decision.

- [x] 3.2 Dialogue needs a `GameState`. Which one does the opening cutscene use?

  Decision (Neil): one of its own. By 3.1, nothing in it must reach `Play`.

- [x] 3.3 How do the credits get the game's state?

  The credits could show the total play time, and other statistics that the game could collect, such as the number of deaths.

  Decision (Neil): the credits load the state from the current slot's file.

  Claude: when the play scene leaves, it writes the play time into the save, so the credits read the whole of it. The rest of the state is as of the last save point.
