# 081: Faces on doors

Status: closed. Whether the game keeps a door that is off from speaking moved to the open questions of [dialogue.md](../designs/dialogue.md).

## Context

The inciting event (2026-12-13) was issue #305: doors get faces, so that they look like something the player can talk to. The face is the platform's, moved into a scene that both share. A door is off, with no face, until the player comes near, as the story has it: "Doors light up as the player approaches them" ([story.md](../designs/story.md)). Turning on plays a flicker of 1.5 seconds.

Goals:

- A door looks like something the player can talk to.
- Turning on reads as effort, and the change of expression after it as agency.

Anti-goals:

- Making being on mean more than showing the face, for now.

## 1. Doors that turn on

- [x] 1.1 What turns a door on?

  Options:

  - (a) The player coming within a distance of it, `DoorAutoTurnOnDistance`, measured between their boxes.
  - (b) Routes, with the actions `TurnOn`, `TurnOff` and `ToggleOnOff`.
  - (c) Both.

  Decision (Neil): (a). Doors don't respond to the on/off actions yet. With (c), the player coming near would undo a route's `TurnOff` on the next tick. The outer door, which a route closed and then turned on, now turns on by distance like the other doors. When being on means more, such as a door that can't move or speak until it is on, the outer door must be on anyway to let the player in.

## 2. The flicker and stepped animation

- [x] 2.1 The flicker is keyed every 1/30 of a second, but `AnimationStepper` advances every animation 10 times a second (`038 §4.1`). So each turn-on shows a different few of the flashes, and never the pattern as keyed. What do we do?

  Options:

  - (a) Key the flicker on a grid of 0.1 seconds, so that stepping shows every flash.
  - (b) Exempt the face's tree from stepping, so that it advances every frame.

  Decision (Neil): (b), by eye: the flicker looks much better unstepped. This amends `038 §4.1`, which stepped all animations together.

  Rationale (Claude): stepping stands for the few stored poses of mid-1990s models. A face is a lit display, not a pose, and a display could change every frame even then.

- [x] 2.2 How is a tree marked as exempt?

  Options:

  - (a) A Godot group on the mixer, `unstepped_animation`, set in its scene.
  - (b) A subclass, `UnsteppedAnimationTree`, that the stepper skips.

  Decision (Neil): (a), as long as it works without a new class, and (b) otherwise. It works: a node's groups from its scene are set before the node enters the tree, which is when the stepper sees it. `unstepped_animation` is a global group in the project's settings, because the editor's Groups dock offers only global groups and the groups of the open scene. It needs no new class, and it is set in the editor, in the scene that is already the interface between code and art. Stepping stays the default, so a new model gets the stepped look unless its scene marks it.

- [x] 2.3 A door that was on when its world was built sometimes flickered on again. Why?

  Found (Claude): a race. The door copied its saved `IsOn` to its entity in `RestoreGameState`, which runs in the world's first physics tick. The stepper advances the trees in `_Process`, which can run before that tick. Godot can run a frame with no physics tick, and a world can be added after a frame's physics ticks.

  Decision (Claude, agreed by Neil): the door copies `IsOn` in `Ready`, which the world calls before it enters the scene tree. `turn_off` must stay instant, because a door that is off passes through it from the tree's `Start`.

## 3. Doors that are off and speak

- [x] 3.1 A door's dialogue is set off by a trigger, which may extend beyond `DoorAutoTurnOnDistance`. Then a door that is off could speak. What stops it?

  Options:

  - (a) The dialogue's `Show` finishes at once while its speaker is off, as a trigger that is off isn't set off. A `Once` that leads to it would be used up with nothing said.
  - (b) The dialogue waits until its speaker is on, as opening is to wait. It must wait before it requests the cutscene, or the player would be held out of range for ever.
  - (c) Building the world fails when a dialogue's trigger isn't entirely within the distance of its speaker. That ties checking the levels to a feature that can change while the game runs.
  - (d) Each door dialogue that can be set off from far away guards itself with `if Speaker.IsOn`.
  - (e) Nothing, until there is a clear need.

  Decision (Neil): (e), with (d) for any dialogue that needs it. (a), (b) and (c) are open questions in [dialogue.md](../designs/dialogue.md), for when being on means more.
