# 115: The phase's momentum, reach and cooldowns

Status: closed. The outcome is in [progression.md](../designs/progression.md#ability-phase), and the unsettled items are in its open questions.

## Context

This continues the tuning of phase, issue #61, after `114` settled its speed. The parameters covered here are what momentum a throw gives, how far apart it leaves the two, the reach, the two cooldowns, and how the spawned block moves.

Claude measured by playing scripted inputs in the engine, tick by tick. Neil measured by playing.

## 1. Tuning

- [x] 1.1 What momentum do the player and the target get? This settles `015 §3.2`.

  Options:

  - (a) `Fixed`: equal and opposite momentum replaces what they had.
  - (b) `Conserved`: equal and opposite momentum is added to what they had.

  Decision (Neil): (a), based entirely on juggling. Under (b), a single juggle is more finicky, because it depends on the block's velocity as well as on where the player meets the block. Meeting a rising block helps, and meeting a falling one hurts. His best double juggle of a block was 7.19 tiles, against 9.29 under (a). A more difficult trick should be rewarded, whatever physics says.

  `Conserved` is removed, and with it the feature `PlayerPhaseThrow` and the enum `PhaseThrow`.

- [x] 1.2 How far apart does a throw leave the player and the target, and how does that relate to the reach?

  Until now, these were two features. The reach decides what the player can grab: a target must meet a circle around the player's center, whose radius is half the player's diagonal plus the reach. The gap, 0.5 tiles, was the space that a throw left between the two boxes. Reach, gap and speed interacted in ways that were hard to see, so Neil wanted to replace reach and gap with one parameter. He prefers to tune the reach, because while playing he always thinks about whether he is close enough to a target to grab it, and not much about the gap.

  Why a throw leaves space at all, rather than placing the boxes so that they touch:

  - The player can't grab the same target again at once (Neil).
  - The two don't affect each other for a short time, for example by the impact of a target that rotates or moves fast, so the player goes on in the intended direction (Neil).
  - It looks as if the player cleared the target and will keep going (Neil).
  - The player doesn't stand on the target after phasing up. When the boxes touched, the engine reported that the player was on the ground in mid-air (Claude, measured). That would give the player a jump there.
  - The space adds height. With the boxes touching, the highest single juggle of a block was 8.44 tiles instead of 8.82, at a reach of 0.5 (Claude, measured).

  Options:

  - (a) Measure both between the boxes, as one distance. This changes which targets are in reach. Running at two stacked robots, the player often grabbed the top one when it stuck out by 0.1 tiles, and always when by 0.2, which the circle exists to prevent (`015 §5.16`).
  - (b) One gap for every direction: how far the circle extends above the player's head. With a gap of 0.5 tiles in every direction, mashing on every other tick could grab the same target again sideways (Claude, measured).
  - (c) Place the target so that its box just touches the circle.

  Decision (Neil): (c). It serves both preventing another grab and the look of the throw. Neil suspects that his intuition for how far the player is from a target, which the circle matches when choosing a target, applies to a throw as well. He tried it, and horizontal and vertical throws look and feel fine. The feature `PlayerPhaseGap` is removed.

  Because the target starts at the edge of reach, any speed takes it out of reach, whatever the direction. In the open, no rhythm of mashing grabbed the same target twice in a row, even on every other tick with no cooldown (Claude, measured). It can still happen where the two can't part, such as in a narrow shaft.

- [x] 1.3 How long is the reach?

  Decision (Neil): 0.4 tiles instead of 0.165. He first chose 0.5, after trying it with juggles, and shortened it because of 1.6. Juggling felt no different at 0.4. With a longer reach than before, the player can grab the block earlier, which made his singles better, and the opener of `114 §1.1` seems a little easier.

  Highest found with a block (Claude), with 1.2 in place and a speed of 14.7:

  | Trick | Before | Reach of 0.4 | Reach of 0.5 |
  |---|---|---|---|
  | Single, block underfoot | 8.77 | 8.76 | 8.82 |
  | The same, with the opener | 9.07 | 9.09 | 9.16 |
  | Single, block on the player's head, jumping before the first phase | 9.38 | 9.37 | 9.44 |
  | Double | 9.52 | 9.63 | 9.72 |

  Pressing phase two ticks after jumping now works for the opener too, where it had to be exactly one.

- [x] 1.4 How long is the cooldown after a throw?

  Neil found that at 0.125 seconds, mashing phase to go through a row of targets felt as if it dropped inputs, and at 0.0625 it didn't. Measured (Claude), as presses lost on the way through a row of 8 blocks:

  | Presses per second | 0.125 | 0.0625 | 0 |
  |---|---|---|---|
  | 6 | 0 of 8 | 0 of 8 | 0 of 8 |
  | 7.5 | 7 of 15 | 0 of 8 | 0 of 8 |
  | 10 | 7 of 15 | 0 of 8 | 0 of 8 |
  | 15 | 14 of 22 | 7 of 15 | 0 of 8 |

  Decision (Neil): 0. As short as possible is best for play, and some people mash faster than he does. This changes `015 §5.15`. It makes `030 §2.3`, whether this cooldown runs on game time, moot.

  In a shaft 2 tiles wide, the player and a block can't part, and each throw stops their fall, so mashing makes them sink slowly. Neil tried it, and finds it funny. He doesn't want a cooldown long enough to forbid it. A short one doesn't: at 0.125 seconds, the player sinks at about 2.3 tiles per second by pressing 6 times per second, and at 0, about 1.9 by pressing 7.5 times.

- [x] 1.5 How long is the cooldown after a cancel?

  Gravity now acts during the aim (`113 §1.1`), so grabbing a platform that moves sideways again and again no longer keeps the player up. But the player can still absorb the speed of a platform that moves up. Neil jumped beside one and cancelled repeatedly. At 0.125 seconds, 7 grabs took him to the top of its line, 16.52 tiles up, and he could have gone on. At 0.25, he managed 3 grabs and 10.30 tiles. Both heights include the jump.

  Decision (Neil): 0.25 seconds, as it was. Riding a platform this way isn't exactly bad, but it looks a little odd.

- [x] 1.6 Should the player be able to grab a target through a wall?

  Found by Claude after 1.3, in the engine. The old reach was less than a tile past the player's sides, so nothing on the far side of a wall was in reach (`015 §5.11`). At a reach of 0.5, the player can grab an entity through a wall 1 tile thick when both press against it, or nearly do. Neither crosses the wall, but a phase away from the wall throws both apart from it, at full speed.

  Options:

  - (a) Allow it, with a reach of 0.5.
  - (b) Shorten the reach to 0.4, the most that prevents it with some room to spare. At 0.41 there was no grab, and at 0.42 there was.

  Decision (Neil): (b). He tried it in a level: at 0.5, the player could target blocks behind a wall but not phase through it, and at 0.4, the player can't target them.

- [x] 1.7 Can platforms be phased through? This settles `015 §1.3` for platforms.

  Decision (Neil): yes. Getting onto platforms more easily is a nice perk of getting the ability, and no compelling reason to forbid it has come up in the months since it was left undecided.

- [x] 1.8 What about the settings that are left?

  Decision (Neil): they stay as they are, and tuning phase doesn't wait for them.

  - The 0.5-tile offset that favors targets in the direction held is a bit of a hack, but no more principled way is known, and it usually gives the player enough control. It is to be revisited if the player needs to target more precisely.
  - The 4 ticks for which a released direction still counts work well for Neil, and match the leniency elsewhere, such as coyote time. The main playtester is very skilled, so only broad playtesting can show whether players need more. A change would then apply to the other leniencies too.
  - The slowdown into the aim, 0.5 seconds, is good as it is. It probably depends on the visuals.

- [x] 1.9 Does the spawned block appear at rest, or with the player's motion (`023 §2.3`)?

  By hand, Neil found that the choice hardly matters for reaching a ledge 13 tiles up (`114 §2.1`), because the block is spawned at the top of the player's rise, where the two are nearly the same.

  Away from the top, they differ greatly (Claude, measured). A jump adds its speed to the velocity of what the player stands on. A block spawned with the player's motion rises with the player, so a jump from it adds to the speed of the phase. Spawning the block and jumping just after phasing up reached 19.6 tiles after a single juggle, and 20.5 after a double. With the block at rest, the most was 13.0 and 13.9. A ledge 15 tiles up was reachable with the player's motion, spawning up to 0.4 seconds after the phase, and not at rest.

  Neil confirmed this by hand, and finds it terrible.

  Decision (Neil): at rest. The other option is removed, and with it the feature `PlayerSpawnMotion` and the enum `SpawnMotion`.

## 2. Ideas

- [ ] 2.1 Should cancelling a phase be a mechanic in its own right?

  Until now it has been what happens when something goes wrong. But a throw replaces the player's velocity, while a cancel leaves the player with what the grab gave, which is the average of the pair's velocities weighted by mass. So grabbing something heavy and fast, then cancelling, gives the player most of its speed. Neil wonders about using this with fast travel, either by an entity that speeds up when it is phased through, or by a vessel that moves through the world very quickly and passes on its momentum as part of a trick. Claude noted that if players are to discover it, a cancel needs a look and a sound of its own, unlike a failure's.

- [~] 2.2 What does a throw look like (issue #62)?

  Leaning (Neil): space warps. It is pinched around the player and the target for a short time, and possibly ripples out from there.

  With no cooldown, the effects of several throws overlap. Neil thought of drawing a height map from a fixed maximum number of throws in one pass, and refracting with it in a second. Claude expects one pass to do: for each pixel, a shader on the canvas adds up the shifts from every throw still playing, and reads the screen once, before the colour pass. A shader for each throw, drawn over one another, wouldn't combine, because Godot by default gives them the same copy of the screen. None of this has been built. If the effects turn out not to overlap well, the cooldown after a throw could be the time that the effect plays (Neil).
