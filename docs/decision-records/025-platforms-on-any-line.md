# 025: Platforms that move along any line

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

Closed on 2026-10-24. Outcomes and unresolved items are in the design docs: [progression.md](../designs/progression.md), [movement.md](../designs/movement.md) and [architecture.md](../designs/architecture.md).

## Context

The inciting event (2026-10-23) was issue #84, vertical platforms. Platforms patrolled horizontally until something stopped them. They held their height with a PD controller, whose thrust also cancelled their weight and was capped at 1.5 times that weight.

Neil wants one kind of platform that moves between two points in any direction, reusing what there is. His objectives for the thrust are:

- The player can overload a platform by putting enough weight on it.
- All platforms accelerate at the same rate, whichever way they move.
- All platforms return to their lines the same way.

## 1. The line

- [x] 1.1 How is a platform's line set?

  Decision (Neil): in LDtk, the entity `PlatformHorizontal` becomes `Platform`, with two Point fields, `RangeA` and `RangeB`, set by clicking on the map. The middle of the platform's box moves between the middles of the two cells. LDtk keeps the points inside the level.

- [x] 1.2 What about platforms without a range?

  Options: (a) the fields are optional, and a platform without them patrols horizontally as before; (b) the fields are required.

  Decision (Neil): (b), so that there is one kind of platform. LDtk warns when the fields are missing but saves anyway, so the reader rejects a platform without both. It also rejects one whose two points are the same cell, since that has no line. Text rooms' `'H'` platforms move between the walls on either side.

- [x] 1.3 A platform's width in tiles may be even. Its middle is then on a cell's edge and can't be clicked. Neil decided to accept this. Such a platform stops half a tile short of a wall.

- [x] 1.4 As built, the platform's body is shorter than its box and starts at the box's bottom. The line is moved down by the difference, so that the body retains its place in the box.

## 2. Thrust

- [x] 2.1 Options:

  - (a) Generalize the two forces as they were: a drive along the line, and a PD controller across it that also cancels gravity's share across the line and is capped at 1.5 times the platform's weight.
  - (b), proposed by Neil: three thrusts, each for one job. One cancels the platform's own weight, uncapped; one is a drive along the line; one is a PD controller across the line, back onto it.

  Decision (Neil): (b). Gravity never uses up a capped thruster, so a platform accelerates the same way in every direction. A rider's weight, which nothing cancels, is what the caps resist.

- [x] 2.2 The caps. Decision (Neil): both are 0.5 times the platform's weight under unscaled gravity, so that the same load overloads a platform whichever way it moves, and so that the caps don't change while a grab holds the platform. Across a horizontal line, the cap's 0.5 over the weight matches the old 1.5. Unscaled gravity is the project setting. Core reads it as `Constants.Gravity`, so that nothing assumes gravity is normal when a platform is built.

- [x] 2.3 The drive.

  First decision (Neil): a PD controller toward the end the platform is heading for, with no top speed at first, to see what it looks like. If it overshoots, lower its stiffness. If platforms move too fast, add a top speed.

  Tried (Neil, 2026-10-24): platforms crawled into their ends, much slower than in the middle, and a vertical platform carrying the player never reached its top. Near its target, a critically damped PD's speed is about its frequency over 2 times the distance left, so raising the frequency sped up the ends only by speeding up the middle as much. Against a steady load, such as a rider's weight along the line, a PD settles short of its target by the load over m ω². At 2 radians per second, that shortfall was more than the turn distance. At 8 radians per second, the platform reached the top with the player, but hit the floor at the other end. Neil found nothing he liked by changing the cap or the damping.

  Options then:

  - (a) The old headroom drive, which looked good, but stopped only against a wall.
  - (b) A PID controller. Its integral would cancel a steady load, but builds up while the drive is at its cap, and then overshoots. It must be reset at each turn, and it adds a gain.
  - (c), proposed by Claude: a speed controller, as headroom was, toward a target speed. That is top speed, or less near the end, where it is on the curve along which braking at a constant rate stops the platform there.

  Decision (Neil): (c).

  As built, the target speed is the least of `PlatformTopSpeed` and √(2 × braking × (distance left + turn distance)). The curve aims past the end by the turn distance, so the target speed is above zero where the platform turns. The braking is `PlatformBrakeFrac`, 0.5, of the drive's maximum acceleration, which leaves the rest for braking a load. The drive is the mass times `PlatformDriveGain`, 10 per second, times how far the speed is short of the target, capped either way. Unlike headroom, it brakes, so it doesn't need a wall to stop it. With the gain high, a rider only slows the platform a little: one of weight 28 slows a platform of mass 5 by about 0.6 tiles per second.

- [x] 2.4 Where on the line does the hold aim? Decision: at the nearest point, as the old controller did with its height. The hold measures only the distance across the line, and leaves the ends to the drive.

- [x] 2.5 As built, the hold is critically damped. It is set by a natural frequency instead of a stiffness, so that platforms of any mass hold alike, as the objectives ask. Its 4.75 radians per second is the old stiffness at a mass of 5. The drive's values are accelerations and speeds for the same reason.

- [x] 2.6 While a grab holds it, a platform has no weight, so there is nothing to cancel.

  First decision: the platform doesn't hold to its line while held by a grab, as before (`024 §1.1`), and keeps driving, as it kept patrolling before. Neil says that looks fine and plays well.

  Changed (Neil, 2026-10-24): the platform holds to its line too. The old controller stopped holding its height when weightless only because the hold also cancelled its weight: with no weight, it would have thrust up with nothing to cancel. Neil: the old controller should have changed the cap instead. In the new design, cancelling the weight is a thrust of its own, which is zero when there is no weight, so the hold has no reason to stop.

## 3. Turning around

- [x] 3.1 When does a platform turn around? Contacts that worked horizontally don't work for other directions: for example, a rising platform has its rider above it, so a `Ceiling` contact would turn it at once.

  Options:

  - (a) Turn at the ends only.
  - (b) Also turn on contact against the direction of travel, from anything but riders. This needs contacts that say what they touch.
  - (c) Also turn when stalled, with too little speed toward its target for a while. This handles walls, the player, a ceiling with the player squashed under it, and overload, alike.

  Decision (Neil): (a) to start with, and (c) later if needed. Platforms no longer bounce off the player: they push the player.

  Found by playing (Neil, 2026-10-24): a platform coming down onto the player kept thrusting down, since its end was still below it. The player carried it, running around wearing it like a hat. This showed two problems: the player can carry a platform (§5.1), and a platform doesn't stall (§5.2).

- [x] 3.2 How does a platform know it reached an end? Decision (Neil): from where it is along the line as a fraction, 0 at A and 1 at B. A critically damped drive never quite reaches its target, so the platform turns 0.1 tiles before each end, a distance that is the feature `PlatformTurnDistance`. The drive that replaced it (§2.3) does reach its target, but turning short of the end keeps the platform off a wall there.

## 4. Open

- [ ] 4.1 The drive's tuning, to be seen by playing.

- [x] 4.2 Turning around when stalled (§3.1). It was built: see §5.2. Neil wants something similar for robots.

- [ ] 4.3 A platform's mass from its `Width` field.

- [x] 4.4 With a platform that moved up and down, it was seen once that the player bounced on it each time it landed on it (`005 §3.6`). This has not been seen with these platforms (Neil, 2026-10-24).

## 5. After the first playtest

- [x] 5.1 Can a platform be carried? Carrying is friction: what stands on a walker grips it with the walker's carry friction. The player also steadies and levels what it carries, so a platform on the player's head was a block there.

  Options: a flag in each entity's configuration, which LDtk could later override per entity, or a flag in the entity's `BodyTuning`, beside the values that carry.

  Decision (Neil): `BodyTuning.CanBeCarried`, which is false for platforms. The player's spawned block has no configuration, and the carrying values are already in `BodyTuning`. An entity that can't be carried gets only the engine's friction from an entity it rests on. On a walker that friction is none, so a platform slides off the player's head.

- [x] 5.2 Stalls (§3.1 (c)). Decision (Neil and Claude): a platform has stalled when its speed toward the end it is heading for has stayed below `PlatformStallSpeed`, 0.5 tiles per second, for `PlatformStallTime`, 0.25 seconds of game time; then it turns around. The stall speed is below the least of the braking curve, which is about 1.2, so braking to an end isn't a stall. The stall time is longer than speeding up again after a turn.

  Neil: stalls apply only between the places where the platform turns. Beyond them, the end the platform is heading for is the way back to its line, so turning would take it further off.

  As built, the detector is a class of its own in `Controllers`, so that robots can use it.
