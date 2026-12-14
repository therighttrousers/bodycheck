# 082: Standing still

Status: closed. Its outcomes are in the [progression design](../designs/progression.md#damage) and the [Controllers architecture](../../src/BodyCheck.Core/Controllers/architecture.md#health-the-freeze-and-invulnerability).

## Context

The inciting event (2026-12-13) was issue #303: the player doesn't heal while it stands still on a moving platform. The player heals after standing still for 2 seconds (`080 §6.3`). It stands still when it is on the ground, with no movement held, and moving less than 0.1 tiles per second relative to what it stands on. Any tick that isn't still restarts the wait.

The cause was `Entity.GroundVelocity`. It came from the engine's contacts, which report the support's velocity from the middle of the step: after the support's forces act, and before the weight of what stands on it pushes back. A platform's thrust holds up what it carries, so the platform seemed to rise under the player at (weight of the load ÷ mass of the platform) × the step's length. For the player alone on a platform 3 tiles wide, that is 0.0625 tiles per second, under the limit. For the player on a platform 1 tile wide, or with a block beside it on a platform 3 tiles wide, it is 0.14 to 0.19 tiles per second, so the player never stood still. In a test, a block riding beside the player stayed 0.106 tiles away throughout, so the block didn't push the player.

Neil first saw the player fail to heal with a block on a platform 3 tiles wide. With the bias removed, that came from something else: the platform's range ended a tile from each wall, which is where Neil places the ends, and the platform bumped each wall at about 1.5 tiles per second. The player slipped 0.006 tiles on the platform, for a speed of 0.36 tiles per second in that tick, so the wait restarted on every trip. Neil judges the platform's movement nearly perfect as it is. A platform also stands in for gameplay mechanics to come, and healing should be fairly independent of them, so the test of standing still is what should change.

Neil asked for a test of standing still that is more robust than one tick's speed: a mixture of intent and actual movement.

Goals:

- The player heals when it means to rest and does, wherever it rests: on tiles, on a platform, on a robot, or frozen.
- A brief jolt that the player didn't cause, such as a platform turning around, doesn't restart the wait.

Anti-goals:

- Healing while the player moves. A false positive, which heals a player that is moving, is worse than a false negative, which makes a resting player wait longer.

## 1. The ground's velocity

- [x] 1.1 Where does `GroundVelocity` come from?

  It is used by the run (through `GroundSpeed`, for braking and its drive), the jump (the jump's speed is relative to the ground), the walkers' run animation, the test of standing still, the telemetry, and a probe.

  Options:

  - (a) The engine's contacts, as before. It is biased by the load, as the context describes.
  - (b) The support's own velocity at the ground contact, recorded in `_IntegrateForces`. Measured: that velocity is the one the controllers read in the next tick, as the body's own velocity is, so the two match while the body rides without slipping.
  - (c) The same, but read from the support whenever `GroundVelocity` is read. An impulse that a controller gives the support earlier in the tick, such as a jump's push down, would then show, so the result would depend on the order in which the entities step.

  Leaning (Claude): (b). It removes the bias, and it is recorded once a tick as before, so no use depends on the order of the entities. The change to each use is small: the run loses a bias of up to 0.03 tiles per second along the ground, and a jump from a loaded platform is about 1% lower than it was, since the jump speed is 12.7.

  Decision (Neil, from Claude's proposal): (b), approved with the code.

## 2. What standing still means

- [x] 2.1 Which input counts as intent to move?

  Options:

  - (a) A move direction, as now.
  - (b) A move direction, or jump or phase held, or a jump buffered.
  - (c) Any input at all.

  Leaning (Claude): (b). Each of these makes the player act. (c) would also count a button that only opens a menu or talks, which doesn't move the player.

  Decision (Neil, from Claude's proposal): (b).

- [x] 2.2 How does the test measure actual movement?

  Options:

  - (a) The speed relative to the ground in this tick, under 0.1 tiles per second, as now. A one-tick jolt restarts the wait.
  - (b) The speed relative to the ground, smoothed exponentially over a time such as 0.25 seconds, under 0.1 tiles per second. Smoothing a speed is a measure of how far the player moved over about the smoothing time: a jolt that moves the player 0.017 tiles in a tick peaks at about 0.07 tiles per second, so it passes, and a steady slide fails within about the smoothing time.
  - (c) The distance moved relative to the support over a window, such as under 1 pixel in 0.25 seconds. It is the same measure as (b), with a sharp window, but it needs a history of positions in the support's frame, which a change of support breaks.
  - (d) No measure: intent and being on the ground are enough. Being pushed along by a block or a robot would count as still, which is a false positive.

  Leaning (Claude): (b). It is a small change, it keeps a measure of movement for the false positives, and it uses `Smoothing.Exponential`, which the game has.

  Decision (Neil, from Claude's proposal): (b), smoothing the magnitude of the velocity relative to the ground, so that movement back and forth doesn't cancel out. A frozen player's speed counts as 0, because its reported velocity can be the move to a hazard respawn. A move to a hazard respawn clears the smoothed speed, because the movement before it happened somewhere else. In the air there is no ground to measure against, so the smoothed speed is left unchanged until the player lands.

  Tried in play (Neil): the bump of a platform whose range ends a tile from each wall no longer stops healing. A platform whose range ends at the walls hits them harder, and that does stop healing, which Neil judges right. The speed and the smoothing time are features, `PlayerStillSpeed` and `PlayerStillSmoothTime`, so that they can be tuned in play.

- [x] 2.3 What counts as being on the ground?

  Options:

  - (a) A floor contact in the engine's last step, as now. A tick in the air, as when a platform heading down turns, restarts the wait.
  - (b) The controller's grounded state, which includes coyote time. Leaving the ground for longer than coyote time restarts the wait.

  Leaning (Claude): (b), because the controller already decides what being on the ground means, and one tick in the air isn't movement the player chose.

  Decision (Neil, from Claude's proposal): (b). It is a corner case, but easy to handle.

- [x] 2.4 What does a tick that isn't still do to the wait?

  Options:

  - (a) Restarts it, as now.
  - (b) Pauses it, so that a brief interruption costs only its own length.

  Leaning (Claude): (a). With 2.2 (b) and 2.3 (b), brief jolts no longer interrupt, so what does is real movement, which should restart the wait.

  Decision (Neil, from Claude's proposal): (a), to start with.
