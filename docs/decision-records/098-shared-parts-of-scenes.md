# 098: Parts that top-level scenes share

Status: open. Claude chose 1.2, 1.3, 2.1 and 2.2 while Neil was away, and Neil is to confirm them.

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

- [~] 1.2 What are the parts?

  Leaning (Claude):

  - `GameView` is the low-resolution container with the colour pass and the monitor's signal. It extends `LowResViewportContainer`, because everything that receives the container also works with the view.
  - `SceneExit` contains every rule of leaving a scene, for a change of scene and for quitting. A scene does its own work in the event `Leaving`, which is raised in both cases, and in a callback just before a change of scene.
  - `GameInput.StopReading` turns off all input for good. Before, a change of the game's mode while the game was quitting enabled the input again.
  - `DialogueBox` needs a world only when a dialogue requests an action.

- [~] 1.3 Does music without a world need a part of its own?

  Options:

  - (a) A node that starts a cue, and fades it out when the scene leaves.
  - (b) The music director's own cues, as they are.

  Leaning (Claude): (b). A scene pushes a cue, disposes of it in `SceneExit.Leaving`, and sets `SceneExit.MinTime` to the fade's time. That is three lines, so a node would only wrap the cue's handle.

## 2. Where the parts belong

- [~] 2.1 Where does `SceneExit` belong?

  It can be built without any one scene, so it doesn't belong in `scenes/`. It uses both `look/` and `input/`, and neither is about leaving a scene.

  Leaning (Claude): a new part, `transitions/`.

- [~] 2.2 Where does reading the levels and configurations belong?

  It uses only Core, and can be built without any scene. No existing part reads files that Godot doesn't import, other than `state/`, whose files are the game's state.

  Leaning (Claude): a new part, `content/`, with a class for the list of worlds and one for the list of configurations. Loading and saving the slot belongs in `state/`, as `SavedGame`.
