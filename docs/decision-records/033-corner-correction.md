# 033: Corner correction

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-27, issue #106 asked to try adding corner correction. Neil pointed at Celeste's player code, whose upward correction is the model. When Madeline rises into a `Solid`, it tries shifts of 1 to 4 pixels sideways, each also 1 pixel up, takes the first that is clear, and returns before her vertical speed is zeroed. It shifts only the way she moves horizontally, or either way, left first, when she doesn't. It applies to any rise, not only jumps.

Neil said not to overindex on Celeste: we have no one-way platforms, and with phase might never have them, and we may want things Celeste doesn't.

Goals (all Neil's):

- Upward corner correction: a player that rises into a corner it clips by a smidgen slides round it instead of bumping.
- Self-contained, like `RunAction`.
- Generalizable to a sideways case, such as running into the top corner of a step, with its own threshold.
- Simple. Where simplicity conflicts with generalizability, simple wins.

For scale, Celeste's tiles are 8 pixels and Madeline is 8 pixels wide, so she needs correction to enter a shaft 1 tile wide at all. With 4 pixels of correction, she can be up to half a tile off center. Our player is 0.8 tiles wide, so it already has 0.2 tiles of slack in such a shaft. A correction of `c` makes the window 0.2 + 2c wide, and Celeste's window, 1 tile, corresponds to `c` = 0.4 for us. Jump speeds per tick are about the same: 0.22 tiles for Madeline, 0.21 for our player.

## 1. How it works

- [x] 1.1 Predict the bump before the engine's step, not after it.
  - Decision (Claude): the controller casts the player's box along the motion it expects in this tick's step, as of the engine's last step, and nudges the player before the step if it would bump. Nothing is lost, so nothing needs restoring: velocity, thrust and the rest go on as they were.
  - Rationale: Jolt solves a bump inside the step. By the time a ceiling contact is reported, the vertical speed is gone, the impulse has gone into what was hit, and the solver may have moved the player. Godot offers no hook between finding a contact and solving it.
  - Decision (Neil): accepted, by asking for the implementation.
- [x] 1.2 How is the nudge found?
  - Decision (Claude): try sizes a pixel (1/16 of a tile) apart, smallest first, with every allowed side tried at each size, as Celeste does.
  - The other option was an exact nudge computed from the obstacles' edges, possible by casting a thin box back toward the player. It was not taken because it is more to read, and the pixel search works the same for any motion and side. Neil: simple wins (§Context).
  - The step became a quarter of a pixel (§4.2).
- [x] 1.3 The nudge is all or nothing.
  - Decision (Claude): a nudge is taken only if both it and the motion after it are clear, so the move needs no sliding and can't end early. If nothing clears, the player bumps as before. If something moves into the way during the tick, the engine pushes it and the player apart, as when any two bodies meet.
- [x] 1.4 What triggers correction?
  - Decision (Claude): only tiles, and only when a tile is the first thing the cast would meet, because bumping a body can be meant, as in knocking a block or catching it on the head. A block carried on the head is met first, so a loaded player gets no correction. Platforms may be added later.
  - Superseded by §6.6: only tiles are checked, and what the player carries moves with it.
- [x] 1.5 What can stop the correction?
  - Decision (Claude): everything the player collides with. The nudge and the motion after it must be clear of tiles and bodies; otherwise the engine would push the player out of a body it was shoved into.
  - Superseded by §6.6.
- [x] 1.6 The nudge is drawn.
  - Decision (Neil): the player keeps physics interpolation, so it is drawn sliding over the tick instead of jumping. `Entity.MoveTo` receives whether to interpolate.
- [x] 1.7 Corrections may chain, one per tick, under a staggered ceiling. Neil said this is okay.
- [x] 1.8 Corner correction is a static action in the controllers, `CornerCorrection.Correct`, like `RunAction.Run`.
  - It receives the entity, the motion, the sides it may nudge to, and the furthest nudge. Upward correction passes the vertical motion and sideways sides. A sideways correction would pass the horizontal motion and up.
  - Superseded by §6.3: it receives the surface it corrects against.

## 2. Upward correction for the player

- [x] 2.1 Upward correction applies to any rise in the air, not only a jump, as in Celeste.
  - A throw from a phase that rises into a corner gets it too.
  - It does not apply on the ground, so that a rising platform pressing the player into a ceiling doesn't slide the player.
  - Superseded by §4.3: it applies on the ground too.
- [x] 2.2 The motion is the vertical part of the velocity, as of the engine's last step, times the tick's game time.
  - Gravity makes this a slight overestimate, which only nudges a tick early.
  - Superseded by §4.3, as to the velocity: the velocity includes this tick's jump impulse.
  - The horizontal part of the velocity is left out: when moving away from a corner, as the sides of §2.3 require, the cast from the start of the tick sees the clip as at least as large as it will be.
- [~] 2.3 Which side to nudge to?
  - Claude: the way the player drives, or either way while the player is idle.
  - The alternative is Celeste's way, the sign of horizontal speed. Drag here never brings horizontal speed exactly to 0, so using speed would need a dead band, a new value to tune. Input says what the player means and needs no new value.
  - Against: a player drifting right with nothing held can be nudged left, against its momentum, by up to the correction.
  - To be confirmed by Neil, and checked by playing.
  - Superseded by §4.4: the side is chosen by the velocity's angle.
- [~] 2.4 The furthest nudge is a feature, `PlayerUpwardCornerCorrection`.
  - It is 0.25 tiles to start: 4 pixels, as in Celeste, but at our 16 pixels a tile. Celeste's window would be 0.4.
  - To be tuned by playing.
- [x] 2.5 The design's open question, jumping up through a 1-tile gap without perfect alignment, is answered.
  - `PlayerControllerTest` jumps into a shaft 0.25 tiles off center, which clips the shaft's mouth by 0.15, and the player enters. It also jumps 0.5 off center, which clips the mouth by 0.4, and the player bumps.

## 3. Not done

- [ ] 3.1 A jump's own tick.
  - The impulse is applied this tick, but the velocity read is from the last step. So a ceiling within a tick's rise of the head, as in a tunnel 2 tiles high, is bumped without correction.
  - Answered by §4.3.
- [ ] 3.2 Clips within the cast's tolerance.
  - `Entity.RoomToMove` casts a box smaller by `Entity.ContactTolerance`, 0.01, on every side, so a smaller clip isn't seen.
  - A nudge can also leave the box overlapping the corner by up to that much. Presumably the engine pushes the player out sideways; this was not checked.
  - Superseded by §4.1: the box is widened instead.
- [ ] 3.3 Sideways correction: when running with the feet clipping the top corner of a step, nudge up.
  - It could make crossing 1-tile gaps reliable (`007`), and could help landing on ledges.
  - It would have its own threshold.
  - Still to decide: whether it applies on the ground, in the air, or both.

## 4. After playing the first draft

Neil, on 2026-10-28, said that it works very well, except in two cases:

1. Standing at the mouth of a tunnel 2 tiles high, there is no correction, while at one 3 tiles high there is.
2. A player standing flush with a corner, having slid down the wall above it into a tunnel, bumps the corner when it jumps and is knocked away from the wall. A player a little further under the corner, and so less precise, is corrected past it.

- [x] 4.1 The flush bump is caused by the engine's speculative contacts.
  - Claude found this, from probing. At the start of a step, Jolt gives a contact to shapes within `speculative_contact_distance` of each other, 0.02 tiles by default. A corner within that distance of the head, across and ahead, gets a contact whose normal points from the corner, so the player loses most of its rise and is knocked away.
  - Whether this happens depends on where the ticks land. Placed flush, the player rose past a lone ceiling row every time. It was knocked away below a corner with the wall going on above it, at gaps under 0.02. The cast, smaller than the box by the contact tolerance, couldn't see such a corner.
  - Decision (Neil, Claude): widen the cast's box across the motion by the speculative contact distance and some slack. `Constants.SpeculativeContactDistance` reads the distance from the project setting, as `Constants.Gravity` does gravity.
  - The box is widened only as far as each side has room, because a cast whose box starts overlapping anything misses everything, as probing confirmed. A box widened into a wall beside the player would see nothing.
  - So a player against a wall built of boxes stacked with a seam in its face can still be bumped at the seam, as it can land on one (`001 §1.2`).
- [x] 4.2 Nudges are a quarter of a pixel apart, so a player flush with a corner is nudged about 0.03 tiles, which looks flush, instead of a pixel.
- [x] 4.3 Correction uses actual movement instead of intended movement.
  - Decision (Neil): this. `CornerCorrection.UpwardCorrect` receives the entity's velocity, so anything can use it, even an entity that flies.
  - It doesn't check whether the entity is on the ground, because the engine still reports the floor for a tick after a jump, which is where the tunnel 2 tiles high was bumped.
  - The velocity is passed in, not read by the method, because the jump's impulse doesn't show until the engine's next step. The player passes its velocity plus the impulse's change, so a clip within the jump's first step is seen too. Extended by §6.2, with the other changes this tick makes.
  - Against: a rising platform carrying the player into a ceiling corner nudges the player on the platform. That is probably welcome.
- [~] 4.4 The side is chosen by the velocity's angle, not by a dead band on the velocity's horizontal part.
  - Decision (Neil): this. A side is allowed unless the velocity leans away from it by more than `PlayerUpwardCornerCorrectionAngle`, tested with the dot product of the normalized velocity and the side.
  - At 0, this is Celeste's rule: nudge only the way the body leans, or either way when moving straight up. At 90, either way is always allowed.
  - An angle is easy to tune. It can be made lax, for example for getting up through a 1-tile gap in a ceiling easily, or, for sideways correction, for running over 1-tile gaps in a floor at low speed, perhaps carrying a block.
  - It is 10 degrees to start, to be tuned by playing.
- [x] 4.5 `PlayerControllerTest` checks the flush corner under tunnels 3 and 2 tiles high: the jump rises as high as from open ground, and the player stays within a pixel of the wall.
  - Not tested: a clip within the jump's first step, and the angle. Both have been tested since (§5.2).

## 5. Against the lean

- [x] 5.1 Neil, from playing: nudging against the lean, within the angle, makes getting up through 1-tile gaps in a ceiling fairly easy, and sideways correction will need it to run over 1-tile gaps in a floor, where gravity moves the player against the upward nudge.
  - `PlayerUpwardCornerCorrectionAngle` goes to 30 degrees.
- [x] 5.2 A player nudged against the lean drifts back towards the corner during the step.
  - The drift is up to 0.12 tiles at 30 degrees from a full jump. The motion had been checked from where the nudge left the player, so a nudge could be taken that the drift undid, and the player bumped anyway.
  - Decision (Claude): check the motion from where the drift leaves the player, as far as nothing stops the drift. This is subsumed by §6.3, which checks the whole motion, drift and all.
  - So a nudge against the lean is larger by the drift, and is less often within the furthest nudge.
  - `PlayerControllerTest` jumps at angles from a tunnel 2 tiles high, with the angle set in the test: leaning towards the nudge; against it within the angle, with much drift and without much; and against it beyond the angle.

## 6. Forward correction

Neil (2026-10-28): forward correction, nudging a player that runs into the corner of a tile up or down. There were two cases from playing:

1. Jumping onto a step 1 tile high while carrying a block of mass 1. With a jump thrust of 0.6 seconds at 0.518 of the weight, the player rises only about 0.82 tiles.
2. Running over a comb-shaped floor, with 1-tile gaps back to back, every time at full speed.

Steps should then just work too.

- [x] 6.1 `CornerCorrection.ForwardCorrect` nudges an entity moving sideways up or down.
  - Decision (Neil): it has its own furthest nudge and angle, `PlayerForwardCornerCorrection`, 0.25 tiles, and `PlayerForwardCornerCorrectionAngle`.
  - Neil, from playing: the angle is 10 degrees, so that the player runs over 1-tile gaps in a floor but not 2-tile ones. It would fall into a 2-tile gap far enough to lean down by more than that angle.
  - The player's controller tries forward correction only if upward correction didn't nudge, since the second move would undo the first.
- [x] 6.2 The velocity is predicted.
  - Decision (Neil, Claude): the predicted velocity is the engine's last velocity, plus the changes from what this tick applies, which don't show until the engine's next step: the jump's impulse or thrust, the run's drive, gravity and drag. A player pushing into a wall it touches has no velocity into the wall as of the last step, and only the drive shows the push.
  - It is called predicted, not intended, since the question is whether the engine will stop the entity this step. The prediction is only good enough, since other bodies push on the entity too.
  - On the ground, the drive is the grip's motor, which changes the speed relative to the support towards the target by at most the drive's change in a tick, and not past the target.
  - The drive and the jump's impulse and thrust also move what the player carries directly, so their changes divide by the masses of the player and its load together (`Entity.LoadedMass`). When the player carried a block of mass 1, the jump's impulse gave it half the speed it predicted.
  - Measured against the engine, the prediction was exact for running and braking when unloaded, and within 0.02 tiles per second when carrying a block, the difference coming from the block's drag. For a held jump, it was exact through the jump, the thrust and the fall, both unloaded and carrying a block.
  - Left out: friction while the player brakes or is idle, which only slows the player, so the prediction runs slightly fast; and what a carried body carries.
- [x] 6.3 Correction is by surface.
  - Decision (Neil): `Correct` receives the normal of the surface it corrects against, the bottom of a tile for upward correction and a side of a tile for forward correction, and nudges across that surface.
  - It nudges only when the velocity points into the surface, and the box's motion along the velocity meets a tile first on a face with that normal (`Entity.GetNearestContact`). Without that check, it nudged for meeting other faces, which it could do nothing about.
  - A nudge is taken if, from the nudged position, the widened box can make the whole motion along the velocity, drift of §5.2 included. That is what the engine must do for the entity not to be stopped.
  - Nudges are tried in quarter pixels, smallest first, as before.
  - Neil, from playing: nudges show in places he didn't expect, and he likes them there, since they tend to keep speed that hitting the corner would lose. Extra height from forward correction is now hard to get, so it isn't worth mitigating.
- [x] 6.4 A bump is meeting anything within the motion.
  - Decision (Claude, Neil): `Entity.RoomToMove` returns exactly the distance when it meets nothing.
  - Before, a bump was meeting something short of the motion by more than `Entity.ContactTolerance`. That missed corners within the motion's last 0.01, and every corner when the motion was less than that.
  - When the test was made exact, the room's arithmetic, `safe * (distance + ContactTolerance) - ContactTolerance`, rounded to a little less than the distance, or to 0 for a distance far below the tolerance. So a block on the player's head, whose contact makes the vertical velocity jitter at 1e-8, counted as a bump, and the player was nudged a sixty-fourth of a tile the way it ran, from tick to tick.
  - Neil regrouped it as `safe * distance + (safe - 1) * ContactTolerance`, which is exactly the distance when the cast meets nothing, and keeps a short distance's precision.
- [x] 6.5 The motion checked is at least `Constants.SpeculativeContactDistance` long.
  - Decision (Claude): check at least that length, because `RoomToMove`'s box is smaller by the contact tolerance, so a short motion mostly along a wall the entity touches never reaches across the gap.
  - Neil, from playing: a player rising against a step while pushing into it was seen to meet the step only at the top of the rise, where its velocity already leaned down, so the nudge needed an angle of 30. Now it is nudged while still rising, at any angle.
  - `PlayerControllerTest` jumps onto the step from against it with an angle of 0, and this test fails without the minimum.
- [x] 6.6 Only tiles are checked, as an approximation, and what the entity carries moves with it.
  - Decision (Neil, Claude). The problem was that the nudge moved the player into the block on its head, which pushed the player back down, and the player lost the step.
  - `Entity.Above` is what touched the entity's top during the engine's last step. The nudge moves, by the same amount, those in it whose tuning says they can be carried. They are moved through entities but sliding along tiles, and are drawn interpolated. A platform bumped from below isn't moved.
  - What those carried bodies carry in turn is not moved, so the bottom of a stack, moved alone, is pushed apart from the rest of the stack, which pushes the player less. A player carrying a stack can't jump into correction's range: with a jump thrust of 0.6 seconds, it rises 0.33 tiles holding two blocks of mass 1, and 0.11 holding two of mass 2 (Neil).
  - A nudge into any other body leaves the engine to push the two apart, as when any two meet.
- [x] 6.7 What `PlayerControllerTest` tests:
  - running over a comb at two speeds and five phases of the ticks, and not at a slow speed, whose lean is beyond the angle;
  - jumping onto a step while carrying a block at three distances (near the rise's top, rising, and falling), each checked to reach the step's face high enough to be corrected;
  - jumping from against the step, with an angle of 0.
- [x] 6.8 Corner corrections show while the collision debug view is on (F4).
  - Decision (Neil, Claude): each is a line from where the entity was to where it was nudged, lasting for a second and fading. The telemetry reports each correction for it, and the predicted velocity.
