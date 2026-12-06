# 071: Every engine step follows a played turn

Status: closed. 3.2 went to the open questions of [the modes' doc](../../game/bodycheck/modes/architecture.md#open-questions).

## Context

The inciting event (2026-12-06) was issue #272. Opening the map just as the outer door started to open left the door shut, although its cue played. The map ends when Phantom Camera's host finishes its tween. Physics interpolation is on, so the host does that in its `_physics_process`, at a physics priority of 300, after the world's turn. `CameraRig` then calls `GameModeManager.NotLookingAtMap`, which unpauses the tree. On that tick the world had no turn, because the tree was paused when its turn came, but the engine stepped. The door's thrust was a force applied for one step, so that step had gravity and no thrust, and the door stalled and ended its move. The door and the platforms now push with constant forces. That fixes the symptom, but not the cause.

Goals (Neil):

- If the world's controllers and its `TickScheduler` step, then the engine steps.
- If the engine steps, then the world's controllers and its `TickScheduler` stepped before it.

Together they mean that every tick is played or paused, the engine's step included. `022 §1.1` meant this, but it considered only the world's turn, not the engine's step, which follows every node's `_PhysicsProcess`.

These are the ticks on which the goals fail now:

- A turn and no step: when `SlowingForPhase` reaches the slowest factor, `GameModeManager` enters `Phasing` in its `_PhysicsProcess`. That runs after the world's turn, and it pauses the tree, so the engine doesn't step.
- A step and no turn: ending the map, as in #272.
- A step after `StepPaused` and not after `Step`: when a phase is released while paused, `StepPaused` throws it, and the manager unpauses afterwards, so that the engine steps the throw on the same tick (`022 §1.1`, `022 §2.1`). Controllers had their paused step, but neither their played step nor the `TickScheduler` ran.

Key presses for the menu and the map arrive in `_UnhandledInput`, between ticks, so they don't break the goals. `GameModeManager` is the only code that sets `Tree.Paused`.

`022 §1.1` rejected running the manager before the world (priority -1). On a paused release, the manager then unpaused before the world's turn, so `StepPaused` and `Step` both ran on that tick, and every controller that does work on both paths would have to guard against it.

## 1. Where the pause changes

- [x] 1.1 Where may the tree's paused state change?

  Options:

  - (a) Only in the manager's `_PhysicsProcess`, which runs before the world's turn. `NotLookingAtMap` and the key presses record what they request, and the manager applies it on its next turn. The goals then hold by construction: the world's turn and the engine's step both see the state that the manager set at the start of the tick.
  - (b) Only between ticks, or before the world's turn. Key presses stay as they are, and `NotLookingAtMap` records its request for the manager's `_Process` or `_PhysicsProcess`.

  Leaning (Claude): (a). It is one rule in one place, so it doesn't depend on when Godot delivers input or on a third party's priority. Each request waits at most one tick.

  Decision (Neil, 2026-12-06): (a). All pause requests then act like the world's own, and the manager can order them, or drop them, explicitly in its `_PhysicsProcess`, rather than by an order of events that we don't control.

  As built (2026-12-06): `GameModeManager` queues the menu and map actions and `NotLookingAtMap`, and applies them at the start of its physics tick, oldest first.

- [x] 1.2 Does the manager run before the world? With 1.1 (a), it has to. It decides each tick from the world's requests as of the end of the last tick, and calls `StepPaused` only on a tick that it leaves paused. This reverses `022 §1.1`, and section 2 has to keep `StepPaused` and `Step` from both running on one tick.

  Decision (Neil, 2026-12-06): yes. As built, its physics priority is one below the world's. It applies the queued requests, then the world's requests, then sets the time scale, and calls `StepPaused` last, once the tick is settled as paused.

## 2. A phase released while paused

- [x] 2.1 When does a phase released while paused move the bodies?

  Options:

  - (a) On the next tick, which is played. The paused path only aims. A release while paused ends the aim, so the world stops requesting the pause, and the player's controller remembers the release. The manager unpauses before the world's next turn, and `Step` throws the phase exactly as a release during play does. There is one path for throwing a phase. It costs one tick (about 17 ms) between the release and the move. Nothing moves while paused, so the contacts on that tick are still current.
  - (b) As now: `StepPaused` throws the phase, and the engine steps on that tick. This tick is an exception to the second goal.
  - (c) On the tick of the release, `StepPaused` and then `Step`. `022 §1.1` rejected this.

  Leaning (Claude): (a). It meets both goals with no exception, and it puts phasing's code on one path, which was a goal of `022`.

  Decision (Neil, 2026-12-06): (a). A 17 ms delay between the release and the move is fine.

  As built (2026-12-06): `PhaseAction.ApplyPaused` only aims. A release there sets `AimReleased`, which ends the player's request for the pause, and the next `Apply` throws or cancels the aim with the direction held at the release. A grab no longer checks for game time, since it now runs only in play. Gravity comes back after the step of the tick that throws, as after a release during play. The tests that checked the throw on the tick of a paused release now check it on the next tick, and `AimingWhilePausedPhasesOnRelease` is renamed `AimingWhilePausedPhasesOnTheNextTickOfPlay`.

## 3. Checking the guarantees

- [x] 3.1 How do tests check the goals? A test can open and end the map, and enter and leave `Phasing`, through the real `GameModeManager`, with the camera's call at the host's priority. In each case it checks that a body pushed by a one-step force on every played tick moves as if there had been no pause.

  As built (2026-12-06): `EveryEngineStepFollowsAPlayedTurnAndEveryPlayedTurnIsStepped`, in `PhaseTest`, checks both goals more directly. A body with no gravity and no collisions moves at a constant speed, so it moves on exactly the ticks that the engine steps, and a task on the world's tick counts the ticks it plays. The test goes through a phase's slowdown, pause and release, and through the map, ended at the camera's priority. With the manager as it was, it fails on the tick that enters `Phasing`. `A_door_opens_all_the_way_after_the_map_interrupts_its_start`, in `DoorTest`, checks #272 itself.
- [ ] 3.2 Should the game also check the goals as it runs, for example with a warning when the tree's paused state changes outside the manager's turn?
