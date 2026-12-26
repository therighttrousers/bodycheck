# 086: Stopping a jump's rise when jump is let go of

Status: closed. Removing the flag went to the open questions of [movement.md](../designs/movement.md#open-questions).

## Context

The inciting event was issue #327, which asks for more control over how high a jump rises. Neil built `PlayerJumpStopOnRelease` (2026-12-16): when the player lets go of jump before the apex, the player stops rising. Claude reviewed it.

Goals:

- The player controls a jump's height continuously, from a tiny hop to the highest jump.
- Letting go stops the player's rise, and nothing else. A player that something large knocks aside during the jump retains most of the knock. (At first, a player that jumped from a moving platform was also to retain the platform's velocity. 1.10 changed that.)

Anti-goals:

- Tracking every force that acts on the player. That would reach into every controller and entity that can push the player.

The flag is short-lived. Whether the behaviour is kept or not, the flag will be removed, and the tests that set it will be revisited then.

## 1. Stopping the rise

- [x] 1.1 How does the jump know which part of the player's velocity to remove?

  Options:

  - (a) Track every other force on the player, and remove the rest.
  - (b) Integrate, within `JumpAction`, the velocity that the jump alone would cause: the impulse and thrust, and the gravity and drag since the jump. Remove that on release.

  Decision (Neil): (b). It needs nothing outside `JumpAction`. It works because drag is linear in velocity, so the velocity splits exactly into the jump's part and everything else's. The integration matches the engine's exactly: drag acts on the velocity from before the tick's impulses, as it does in `Entity.Step`. When nothing else acts on the player, the jump's part equals the player's velocity.

- [x] 1.2 Does the jump's part include gravity?

  Decision (Neil): yes. Without gravity, a release before the apex threw the player down much faster than expected. With gravity, removing the jump's part is the same as setting the vertical velocity to zero whenever nothing else acts on the player.

- [x] 1.3 When does a jump end?

  The jump's part of the velocity must not be removed once it points down. If it were, a player that a rising platform still lifts would be pushed up on release. It also must not be removed after the player hits a ceiling, which has already stopped the rise. If it were, the player would be thrown down.

  Decision (Neil): the jump ends when the player stops rising, or when the jump's part of the velocity stops rising. Both end the thrust as well. Stopping the player while it rises looks believable, like an invisible ceiling. Stopping it while it falls looks silly, like an invisible floor.

- [x] 1.4 What does a coyote jump's part of the velocity start at?

  A jump sets the vertical velocity to the jump speed plus the ground's velocity from the last tick on the ground. In coyote time the player has been falling, so the jump's impulse also cancels that fall. With the impulse as the jump's part, letting go restores the fall, and a coyote jump released early drops faster than a jump from the ground. Claude offered starting the jump's part at the jump speed instead, which would leave the ground's velocity on release.

  Decision (Neil): keep the impulse. Then the jump's part equals the player's velocity whenever nothing else acts on the player, which makes a release stop the player exactly.

- [x] 1.5 The step on the release tick applies drag to the velocity from before the release impulse, so the player ends that tick moving down slightly faster than gravity alone would make it. Should the release make up for that?

  Decision (Neil): no. Applying a force to make up for one that the engine applies later from stale data is brittle, and it would set a precedent. The tests assert the drag instead.

- [x] 1.6 Is stopping on release kept?

  With the flag on, the lowest jump rises about 0.21 tiles. The [movement design](../designs/movement.md#jumping) states that the lowest jump clears 2 tiles but not 3, and tests check that. Both apply to the flag's default, off, and change only if the behaviour is kept. Two configurations try it: `jump-stop-on-release.jsonc`, and `jump-stop-on-release-no-thrust.jsonc`, whose jump speed reaches 4.5 tiles without thrust.

  Decision (Neil, 2026-12-25): yes. The flag is on by default. Neil likes it a lot better, because it gives much more control over the jump's height, and having to change configurations at the start of each session was annoying. The playtester hasn't reported on it, and Neil doesn't need to wait for that. `jump-stop-on-release.jsonc` is deleted, because it matches the defaults. `jump-stop-on-release-no-thrust.jsonc` stays as `no-thrust.jsonc`, without the flag.

  Consequence (Claude): with the minimum height of 1 tile (1.8), the lowest jump clears 1 tile but not 2, in place of 2 but not 3. The highest jump is unchanged.

- [x] 1.7 Does letting go of jump end the jump, whatever the flag?

  Before this record, letting go stopped the thrust but left its time running, so pressing jump again within the thrust's time started the thrust again. The first version of stopping on release did the same with the flag off. That was not what Neil intended.

  Decision (Neil, 2026-12-16): yes. Letting go ends the jump, with or without the flag, as `JumpAction.Interrupt` does. A second press can't start the thrust again, which is arguably better. `IsJumping` turns false as soon as jump is let go of, so the jump's animation ends then.

- [x] 1.8 Does stopping on release have a minimum jump height?

  Hollow Knight also stops the rise when jump is let go of, and its shortest jump is about 1 tile. Here the shortest is about 0.21 tiles. Neil's case for a minimum is leniency: a tunnel 3 tiles high with spikes on its ceiling, over a gap that needs a jump of about 1 tile. The player is 1.8 tiles tall, so the tunnel leaves 1.2 tiles above the player's head. Without a minimum, the jump needs a hold timed to a few ticks. With a minimum of 1 tile, a tap does it.

  What else a minimum would change (Claude, 2026-12-16):

  - A press buffered in the air jumps on landing as a tap if jump has been let go of by then. Without a minimum, that is a hop of 0.21 tiles, which may feel like a lost press.
  - A tap dodges a robot's laser, which [characters.md](../designs/characters.md) says should be generous.
  - A tap climbs steps 1 tile high. Forward corner correction lifts the player onto a step that its jump falls up to 0.25 tiles short of.
  - In a tunnel 2 tiles high, which leaves 0.2 tiles above the player's head, every tap hits the ceiling. Without stopping on release, every jump does.
  - A jump while carrying a block already rises only about 1 tile, according to [progression.md](../designs/progression.md), so a minimum changes it little. Underwater, drag may stop a jump short of the minimum anyway.

  Options for how:

  - (a) A minimum time: letting go earlier counts from that time. It is the simplest, but the height that it gives depends on the jump speed, the thrust, and the carried mass, and it is tuned in seconds rather than tiles.
  - (b) A minimum height: letting go earlier delays the stop until the jump has risen that far. The rise can be the integral of the jump's part of the velocity, so it is measured from the jump's own motion, as the stop is. The thrust ends on letting go, so the shortest jump is the impulse alone, stopped at the minimum.

  Open details for (b):

  - The stop happens on a tick, so the apex can overshoot the minimum by up to one tick's rise, about 0.17 tiles at 1 tile with the default jump. That uses most of the spike tunnel's spare 0.2 tiles, and it is half as much at half speed. The step that crosses the minimum could instead set the velocity that lands exactly on it, with the stop on the next tick.
  - The jump's own rise isn't the player's rise in a coyote jump, whose earlier fall continues (1.4). A coyote tap would then rise less than the minimum. The rise could be measured from the take-off point instead, but then a rising platform would add to it.

  Decision (Neil, 2026-12-16): (b), built simply, with the minimum as a feature, `PlayerJumpMinHeight`. Corner correction covers both details. If the overshoot is a problem in a tunnel like the spiked one, the minimum can be lowered, and forward correction lifts a player that falls up to 0.25 tiles short of the far side. A coyote tap at the end of coyote time starts about 0.06 tiles low, and its fall of about 1.9 tiles per second continues, so it stops about 0.23 tiles short, which forward correction also covers.

  As built (Claude, 2026-12-16): `JumpAction` integrates the jump's rise from the jump's part of the velocity, as the engine moves the body by the velocity after each step. Letting go before the minimum ends the thrust at once, and the stop comes on the first tick on which the jump has risen the minimum. Pressing jump again meanwhile doesn't restart the thrust. The minimum is 1 tile, and a tap rises 1.088 tiles, with or without a second press. `A_tap_rises_the_minimum_height` checks this. The tests of the stop itself, and of a second jump, set the minimum to 0.

- [x] 1.9 Letting go after bumping a block threw the player down. How do we prevent it?

  Found by Neil (2026-12-16): spawn a block, phase down through it, jump from the floor while holding jump, and let go just after bumping the block from below. The player sped back down to the floor. Reproduced by `Letting_go_of_jump_after_bumping_a_block_doesnt_throw_the_player_down`, where the player jumps into a block that hangs in the air. The bump slowed the player from 10.8 to 3.5 tiles per second, still rising, so the jump didn't end (1.3). Letting go then threw the player down at 29 tiles per second. Two things caused it:

  - The block took the momentum that the player lost, but the split counted the loss as everything else's part. Letting go removed the jump's whole part, about 10.8 tiles per second, from a player rising at 3.5, as Neil suspected. A ceiling made of tiles doesn't do this, because it stops the player, and the jump then ends.
  - The release's impulse was for the mass of the player and what it carries, as Claude had advised in review. After the bump, the block counted as carried, so the impulse was three times the player's own mass. But pulling the player down doesn't pull what is on its head down with it, so the player alone took the whole impulse.

  Leaning (Claude, 2026-12-16), built for Neil to review:

  - While the jump rises, a downward change in the player's velocity from anything else comes out of the jump's part first. The jump caused the bump, so letting go shouldn't remove the velocity a second time. `JumpAction` predicts everything else's part from step to step, with drag, and moves any downward difference into the jump's part. An upward difference, such as a push from a rising platform, stays in everything else's part. Without bumps and pushes, the difference is zero, so the invariant of 1.1 holds.
  - The release's impulse is for the player's own mass.

  With both, letting go just after the bump leaves the player falling at 0.49 tiles per second, one tick of gravity.

  Decision (Neil, 2026-12-16): both, as built. The bump is fixed in play.

- [x] 1.10 Does a player that jumps from a moving platform retain the platform's velocity on letting go?

  Until now, yes: the jump's part of the velocity started at zero, and the velocity from before the jump was everything else's part (1.4). Neil tried it after 1.9 (2026-12-16). After a jump from a platform moving down, letting go seemed to suck the player down onto it. After a jump from a platform moving up, the player seemed to float above it for a moment.

  Neil proposed starting everything else's part at zero. Claude pointed out that, with 1.9, that alone fixes only the platform moving down: its downward velocity would move into the jump's part on the next step, but a platform's upward velocity would stay in everything else's part.

  Leaning (Neil and Claude), built for Neil to review: the jump's part starts with the player's vertical velocity from before the jump, and everything else's part starts at zero. Letting go then stops the player, whatever the ground was doing. The jump's part still follows the engine's integration exactly, since drag acts on the velocity from before the jump in both. This supersedes the decision of 1.4. A coyote jump released early now stops the player too, as a jump from the ground does. The minimum height (1.8) is now the player's rise unless something pushes it during the jump, so a coyote tap and a tap from a falling block reach it. A push up during the jump still stays in everything else's part.

  `Letting_go_of_a_jump_from_a_moving_platform_stops_the_player` checks both directions. It fails with the jump's part starting at zero.

  Decision (Neil, 2026-12-16): as built. It plays well.

- [x] 1.11 Can stopping on release be simpler?

  After 1.9 and 1.10, the jump's part of the velocity was the player's vertical velocity, less any upward push from something else since the jump. 1.9 moved downward changes into the jump's part, and 1.10 moved the velocity from before the jump there. Without an upward push, the jump's part equalled the player's vertical velocity, so `JumpAction` was computing the player's velocity a second time. Nothing in the game pushes a rising player up, since a phase ends the jump. Tracking only upward pushes would take a prediction of the next tick's velocity, as subtle as the integration it would replace. If a push up during the rise ever needs to be retained, this is how: at the end of each step, predict the next tick's vertical velocity from the player's velocity, the jump's or thrust's change, gravity, and drag on the velocity from before the step. On the next tick, add any surplus of the actual velocity over the prediction to the pushes so far, and let drag decay them each tick. On release, cancel only the upward velocity above the pushes. End the jump when the velocity less the pushes is no longer upward. The prediction must match the engine's integration exactly, or rounding counts as pushes.

  Decision (Neil, 2026-12-16): letting go cancels the player's upward velocity, as Hollow Knight does. It only ever cancels a rise, never a fall, because the jump ends as soon as the player stops rising. This supersedes the integration of 1.1 and the bookkeeping of 1.9 and 1.10, whose outcomes remain: a bump and a moving platform need nothing special. The impulse is still for the player's own mass (1.9). The minimum height (1.8) is measured from the player's height when it jumped. A push up during the rise is now cancelled too.

  As built (Claude, 2026-12-16): `JumpAction` drops `_jumpVelocity`, the expected velocity of everything else, and the integrated rise, and keeps whether a jump is under way and the height where it started.

## 2. A second jump just after the first
## 2. A second jump just after the first

- [x] 2.1 Can the player jump again right after a jump?

  The engine still reports floor contact on the tick after a jump, which refreshes coyote time. `PlayerController` doesn't start a jump while `JumpAction.Thrusting` is true, and the thrust lasts longer than coyote time, so this has not been a problem. But with stopping on release, a release ends the jump on the next tick, and `Thrusting` with it. Coyote time is then still left. A press within about five ticks of the jump, after a release, jumps again about 0.2 tiles up. The [movement design](../designs/movement.md#jumping) has no jump in the air.

  Found by Claude, by reading the code, and confirmed by `Pressing_jump_again_just_after_a_stopped_jump_doesnt_jump_in_the_air` (2026-12-16). The player taps, lets go on the next tick, and holds jump again from the tick after. The player rises again at 12.2 tiles per second.

- [x] 2.2 How do we prevent it?

  `Thrusting` does three jobs: it says whether to thrust, it blocks a new jump, and it stops the take-off point from moving on the tick after a jump, which `PlayerController` measures jump heights from. `IsJumping`, which the looks read, uses it too.

  Options:

  - (a) A separate timer that blocks a new jump after a jump.
  - (b) Ignore the floor contact on the tick after a jump, so that it neither refreshes coyote time nor moves the take-off point. `Thrusting` then means only that the thrust is running.

  Neil first leaned toward (a), because the thrust and blocking a new jump are separate things.

  Claude pointed out that the timer in (a) has to outlast the coyote time that the stale contact refreshes, which runs on real time while the thrust runs on game time. (b) removes the cause, and needs no timer. With (b), a player that hits a low ceiling and lands while the thrust's time is left jumps on landing from a buffered press. With the jump blocked, the press can expire first.

  Neil chose to try (b) first. With (b), nothing blocks a jump while the thrust's time is left, so a player who keeps pressing jump in a tunnel 2 tiles high hops as soon as it lands. If that looked wrong, (a) would be considered again.

  Decision (Neil, 2026-12-16): (b). Pressing jump repeatedly in a tunnel 2 tiles high looks fine.

  As built (Claude, 2026-12-16): `Entity.ContactSteps` counts the engine steps whose contacts the body has recorded. `JumpAction` notes the count when it jumps, and its `OnGround` is false while the contacts come from the step after the jump. The controller uses it for coyote time, for the take-off point it measures jump heights from, for standing still, and for the overlay's `OnGround`. `Thrusting` no longer blocks a jump. A count, rather than a flag that the jump sets and clears, gives the same answer whether it is read before or after the jump in a tick. The heights of the lowest and highest jumps are unchanged, and `Pressing_jump_again_just_after_a_stopped_jump_doesnt_jump_in_the_air` passes.

  The take-off point had been wrong for a jump without thrust. The thrust's timer then runs out on the jump's own tick, so on the next tick the stale contact moved the take-off point to feet that had already risen. `jump-stop-on-release-no-thrust.jsonc` had been tuned to 4.5 tiles against that measurement, which missed the first tick's rise of about 0.29 tiles. With the fix, its jump speed of 17.85 measured 4.79 tiles, and Neil retuned it to 17.27 for 4.5. Jumps with thrust were measured correctly, since the thrust's timer was still running on that tick.
