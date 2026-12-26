# 103: The time that shaders use

Status: closed. Swaying leaves (2.1) went to the open questions of [rendering.md](../designs/rendering.md#open-questions).

## Context

The inciting event (2026-12-25) was the grass outside, the second animated shader in the world after the consoles' screens. Both used the engine's `TIME`, which follows the engine's time scale but not the tree's pause. So they slowed down before a phase, and kept moving during its pause, while everything around them was still. The fireflies, which are particles, already stopped.

`050 §3.1` decided that the game defines a time uniform of its own and advances it. `050 §3.2` left open which clock it runs on.

Goals:

- What moves in the world has one sense of time.
- An artist can still see a shader move in the editor, where no game runs.

## 1. The clock

- [x] 1.1 Which clock do the world's shaders run on? This settles `050 §3.2`.

  Options:

  - (a) Game time. It slows down with the game, stops while the game is paused, and then continues from where it stopped.
  - (b) Real time, which never slows down or stops.
  - (c) Real time that stops while the game is paused.

  Decision (Neil): (a).

  Rationale (Claude): entities and particles already run on game time, so the whole world slows down and stops together. With (b), the grass would blow at full speed around a player who is paused in the air. With (c), it would blow at full speed through the slowdown, then stop abruptly.

- [x] 1.2 What does a shader read in the editor, where nothing advances the uniform?

  Decision (Claude): the uniform's default is negative, which means that there is no clock, and a shared function then returns `TIME`. Shaders therefore stay animated in the editor's previews, and in any scene with no clock.

## 2. What uses it

- [~] 2.1 The Cosmo Tree Gen addon has a shader for leaves that sway, which uses `TIME`. Do we change the addon?

  Options:

  - (a) Change its shader to use our time, and reapply the change whenever we update the addon.
  - (b) Leave the addon as it is, so that the leaves sway while everything else is paused.

  Leaning (Neil): (a). He chose it when Claude had said, wrongly, that our trees use that shader. They use plain materials, and their leaves don't sway, so the addon is unchanged until a tree needs it.

- [x] 2.2 Does the fire on the title screen use it?

  Decision (Claude): no. The title screen has no world and is never paused, so the fire keeps `TIME`.
