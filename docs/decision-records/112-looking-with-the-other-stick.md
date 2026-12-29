# 112: Looking with the other stick

Status: closed. The outcomes are in [rendering.md](../designs/rendering.md), [interface.md](../designs/interface.md), and the docs of [the camera](../../game/bodycheck/camera/architecture.md) and [the input](../../game/bodycheck/input/architecture.md).

## Context

The inciting event was issue #420, which came out of the deliberation about remapping the controls on 2026-12-28 (`110 §4.12`). On a gamepad, the player chooses the stick that moves them, and the other stick did nothing during play.

What was there: the player looked by holding up or down for half a second while giving no other input (`014 §1.1`, `§1.2`). The delay is there because up and down also control the player. A stick that only looks doesn't have that conflict.

Goals:

- On a gamepad, the stick that doesn't move the player looks, whichever stick that is.
- A player without a second stick can still look.

## 1. What the look stick does

- [x] 1.1 Which stick looks?

  Decision (Neil, in the issue): the one that doesn't move the player. When the player changes which stick moves, the two change places.

- [x] 1.2 Do up and down still look?

  Decision (Neil): yes, after the same delay as before. The keyboard and the D-pad have no second stick.

- [x] 1.3 Does the look stick need the delay?

  Decision (Neil): no. The view starts to move at once. It still eases over 1 second, and still goes as far as `014 §1.3` says.

- [x] 1.4 Can the player look with the look stick while moving, jumping, phasing or giving another input?

  Decision (Neil): no. Any other input stops a look, as `014 §1.1` says for up and down. Neil tried allowing it. It looked odd, and it was awkward to press the buttons above the right stick while using the stick.

  `PlayerInput.CanLook`, which `014 §1.1` named, is now `PlayerInput.IsLooking`. It is true for either input.

- [x] 1.5 Does the look stick look left and right too?

  Options:

  - (a) No, only up and down.
  - (b) Yes. It needs a rule for combining the look with the camera's lead, which already moves the view horizontally (`059`).

  Decision (Neil, as Claude suggested): (a). The lead already shows more of what is ahead of the player.

## 2. From the inputs to the view

- [x] 2.1 How do the two inputs combine when the player uses both?

  Options:

  - (a) The larger input wins. When the two are nearly equal and opposite, the view flips between them. A margin of 0.1 in favour of the look stick was tried (Neil), but a margin only moves the point where the view flips.
  - (b) Add them. Each input has a timer of its own for its delay and its ease, and the sum is clamped to a full look.

  Decision (Claude, agreed by Neil): (b). The look has no point where it flips, and opposite inputs cancel out. If the player holds the two in opposite directions, the view follows the look stick at first, because up and down have the delay, and then returns smoothly to where it is without a look.

- [x] 2.2 How does a fractional push of a stick give a fractional look?

  `014 §1.3` says that it does, but it had stopped working. Neil found that pushing the stick slightly up moved the view down. The view blended from the lifted height, 3 tiles above the player, to a height that was the full look's distance times the input. For a small input, that height is near the player, which is below the lifted height.

  Decision (Neil): the view blends toward the full look's height, and the input's size scales how far it blends. A slight push up therefore raises the view slightly.

## 3. The controls menu

- [x] 3.1 Does the menu tell the player that the other stick looks?

  The row is "Move", with "Left stick" and "Right stick". The menu is 320x240, so there is little space.

  Options:

  - (a) No. Leave the row as it is.
  - (b) A "Move/look" row, with "Left/right" and "Right/left" (Neil, in the issue). Those could be read as directions.

  Decision (Neil, as Claude suggested): (a). A player finds out what the other stick does by pushing it.
