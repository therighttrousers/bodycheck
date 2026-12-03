# 014: Less disruptive looking

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-18, issue #56, "Make panning less disruptive", prompted this. Work on the phase ability showed a problem with looking up and down (`010 §1.3`): it moves the camera while up and down are used to control the player, as in setting up and using the phase ability. `010 §1.3` left this open, with these words: "A common answer is a short hold before the view moves."

What was there: up and down moved the view's centre 5 tiles from where it is without looking, which is 3 tiles above the player (`010 §1.2`). The move happened at once, whatever else the user was pressing, and the camera's damping smoothed it.

Goals, from the issue:

- Most important: no panning while the user gives any other input that controls the player.
- A short hold before panning starts, so that an accidental press of up or down doesn't pan.
- Slower panning, so that it disrupts less when the other guards aren't enough.
- When the conditions stop holding, panning stops at once, and the camera returns as fast as damping allows.
- Fully panned, the player is on the 1/8 line (looking down) or the 7/8 line (looking up).

## 1. When and how the view moves

- [x] 1.1 When can the player look?

  Decision (Neil): only while up or down is the only input, with no horizontal input and no jump. `PlayerInput.CanLook` says so, so that the record that gains a new input is the one that decides whether that input stops a look. Looking still never happens while the tree is paused.

  Not judged: the left stick. Each of the input actions has a dead zone of 0.2 on its own axis, so a stick pushed fully up gives no horizontal input up to about 11.5° either side of vertical. Past that, the player moves and the look stops.
- [x] 1.2 Timing.

  Decision (Neil): a hold of 0.5 seconds, then the view moves over 1 second, eased in (quadratic). The camera's damping applies on top. Neil's judgement after playing: easing in helps keep a press that wasn't meant to look from disrupting.

  When `CanLook` stops holding, the view's centre goes back to 3 tiles above the player at once. The hold starts again on the next look.
- [x] 1.3 How far does the view move?

  Decision (Neil): fully panned, the view's centre is three quarters of the view's half-height from the player's centre. That is 5.625 tiles, which puts the player on the 1/8 or 7/8 line.

  The distance is measured from the player, not from the 3-tile lift, so looking up raises the view only 2.625 tiles, while looking down lowers it 8.625. Looking up does more when the lift changes by area (`010 §3.1`). The left stick pushed partway still looks partway.

## 2. Timing the look

- [x] 2.1 How does the rig time the hold and the ease?

  Options:

  - A: count frames. It was tried first and rejected, because `CameraRig` moves the target in `_Process`, so the hold and the pan took less time at higher frame rates.
  - B: add up each frame's delta. It is correct, but every path through the code has to add to it or reset it.
  - C: store the time the look started and compare it with the clock. It was tried (Neil). In its favour: it doesn't depend on every path adding up deltas, a habit from Quake 3 modding. Against it: the wall clock ignores `Engine.TimeScale`, which the camera's damping follows, and keeps running at a debugger's breakpoint.
  - D: a Godot `Tween` that eases a look amount from 0 to 1 after a delay, and is killed when the look stops.
  - E: a second phantom camera, offset up or down, given priority after the hold. The host would tween to it with the tween and ease set for that pair by a `PhantomCameraTweenDirector`.

  Decision (Neil): D. It says what it does, with no time-tracking code or easing maths to read. The delay, duration, transition and ease are its parameters. It runs on the process delta, as damping does. In play it can't be told apart from C.

  E was rejected for now:

  - A look would be all or nothing, unless the second camera's offset is also scaled by the stick.
  - The host tweens from where the camera was when the switch happened, so the camera trails a player who moves during the tween.
  - It isn't less code, since it still needs the hold's timer and a second clamped target.

  E is worth another look when framing by area brings a phantom camera per area anyway (`010 §3.1`).
