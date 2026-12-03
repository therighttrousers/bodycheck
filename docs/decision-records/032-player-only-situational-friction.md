# 032: Player-only situational friction

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event (2026-10-26) was issue #54, with which robots turn around when they stall, and don't drive towards a side that they touch. So a robot that is boxed in stands still. Neil found two problems:

- The player takes a long time to run off an idle robot. While driving, the player slips: its coefficient is 0, not rough. But an idle robot has its ground coefficient, 4, rough. A rough coefficient wins (`027 §1.4`, `§1.5`), so the player's traction fights a friction of 4. A driving robot slips too, which is why this problem didn't show while robots never stood still.
- A block on a robot's head has the robot's carrying coefficient, 6, rough.

Neil said that the situational friction in `Entity.SetFrictionAfterEntitySteps` isn't necessarily wrong, but is misapplied. He said that friction will be wrong in some situation whatever we do, so the situations should be confined to one entity: the player, which has the most reason to need them. A body's coefficient is the same for all of its contacts, so what one body's friction does depends on every body that it touches. The fewer the bodies whose friction changes, the fewer the combinations to get wrong.

Goals:

- Only the player's friction changes with its situation.
- Every other body has one coefficient, its own, all the time.
- Robots behave about as they do now, after retuning.

Anti-goal: choosing the coefficients. Neil is considering lowering friction in general, based on playing, and that is for playtesting.

## 1. Who has situational friction

- [x] 1.1 Decision (Neil): only the player.
  - Only the player carries: a body standing on anything else has its own coefficient. `CarryFriction` is removed from robots. Whether it stays for the player is the subject of §2. This point is superseded by §1.7.
  - Only the player slips while it drives.
  - Only the player has no friction in the air, so that it slides along walls (`027 §1.2`, `§1.3`).
- [x] 1.2 Robots have one coefficient, not rough, like a block's or a platform's. `RobotGroundFriction` and `RobotCarryFriction` become `RobotEngineFriction`, a name Claude chose to match `BlockEngineFriction` and `PlatformEngineFriction`.

  Because the robot's coefficient is not rough, the engine uses the smaller of it and the other body's. On tiles that is at most the tiles' 1. Under a slipping player it is 0, and under an idle player it is the player's rough ground coefficient. So the player runs off an idle robot as easily as off a driving one, and an idle player on a robot rides it as it does now.
- [x] 1.3 Robots don't slip: `RunAction.Run` receives a flag for whether the entity slips, true for the player and false for robots (Neil). A robot still drives with traction, which is a motor, so it stays a walker. The question of where slipping lives later changed this: `Run` instead returns whether the entity should slip (§3.3).
- [~] 1.4 A robot that doesn't slip drives against its friction for as long as it walks, because its box slides along the floor (Claude). It can't start unless its drive beats its coefficient times its weight. A robot weighs about 28.1 (mass 1, gravity 28.125) and drives at 11.25, so against tiles the coefficient must be under about 0.4, or else the drive must be raised. `RunAction.Run` fades the drive near top speed, so the robot settles at the speed where the faded drive equals the friction. With a coefficient of 0.25, the faded drive equals friction at about 7, and the robot goes at about 1.1 tiles per second instead of 3.

  Neil said to raise the robot's drive and top speed to bring back about the same behavior. The behavior then differs only on a surface with friction 0, which is the player while it slips. There the player steadies the robot with a motor (§2), so the robot can't zoom off at more than its usual speed. Tuning is still to be done, compared against the robot's current patrol.

  Found while laying out §3.4 (Claude): the friction a robot drives against is its coefficient times the normal force from the floor, and that force includes what the robot carries. The player's mass is 1, as a robot's is, so a robot carrying the player drives against twice the friction. A robot carrying a block, whose mass is 2, drives against three times the friction. A loaded robot walks slower, and with enough load it stalls and turns round. Now the robot slips, so only its drive and drag decide its speed, whatever it carries. Whether this is a problem or a feature is open. `RidingTest`'s patrolling robot will show it (§3.4).
- [x] 1.5 Robots get easier for other bodies to push, because a robot resists with its coefficient times its weight, and against tiles the coefficient is at most 1. Neil accepted this. The player already pushes robots fairly easily: a robot turns round after a quarter of a second, while driving with friction 0. Also, Neil has wanted idle robots that stand on other entities to be easier to push.
- [ ] 1.6 Neil's question: shouldn't the player's coefficient also be 0 while it touches something at its left or right? In the air the coefficient is 0 already, so this concerns the ground. A body's coefficient applies to all its contacts, so a coefficient of 0 there removes the player's grip on the floor as well as on the wall (Claude).

  For (Claude): it answers the open question about a player that is pressed into a wall by something else, such as a robot, while riding a platform past the wall; this would hold the platform at the player's ground coefficient. A player driving into a side already slips (`027 §6`), so the change makes no difference to driving.

  Against (Claude):
  - An idle or braking player that touches anything at its side has no grip on what it stands on; it has only its traction, which an idle player doesn't apply. So a robot walking into an idle player pushes the player along, whereas now the robot turns round against the player's grip. The design's open question says that this grip is far stronger than the robot's drive.
  - An idle player beside a block or a robot on a platform slides on the platform as the platform speeds up or slows down. So does what the player carries, which grips the player's head at the smaller of the two coefficients, 0.
  - A player braking against a robot that pushes it brakes with its drive alone.

  The contacts are from the last step, and a side contact can come and go from tick to tick, such as when standing against a wall, so the grip may flicker.

  Options:
  - (a) 0 at any side contact.
  - (b) As now: 0 only in the air or while slipping, with driving into a side counting as slipping.
  - (c) 0 at a side contact only while the player drives or brakes, not while it is idle, so that an idle player keeps its footing.

  Claude leans (b) until something in play needs more, because the case that (a) fixes hasn't been seen in play, and (a) changes how the player is pushed everywhere.

  Decision (Neil): (b).
- [x] 1.7 Carrying needn't belong only to the player (Neil, after §2.1). With no carry friction anywhere, there is nothing left that only a carrier does with friction. Whatever stands on a body grips it at the smaller of their two coefficients, or at the larger rough one, as any two bodies do. So a robot carries a block, or a block carries a robot, by plain friction, just as a platform carries what rests on it. What remains the player's alone is steadying, which only the player's tuning gives it (§2.2).

  This supersedes the first point of §1.1: no rule restricts carrying. `CarryFriction` is removed from every body, not only from robots.

## 2. Carrying

- [x] 2.1 Decision (Neil): carry friction doesn't keep what the player carries on its head. What stands on the player has its own coefficient. So the rule that the carried body uses its own coefficient while it touches something at its side (`027 §4`) is removed too.
- [~] 2.2 The steadying motor holds what is carried instead, like a hand (Claude). On the ground, what is on the player's head then grips the head with 0 while the player slips, driving or jumping (the smaller of the player's 0 and the carried body's own coefficient), and with the player's rough ground coefficient, 4, while the player is idle or brakes.

  Holding a block through a reversal took about 5.6 of carry friction. So `PlayerCarrySteadying`, which is 0 now (`027 §5.2`), is raised. It must stay below `PlayerGroundDriveForce`, so that a tunnel 2 tiles high still knocks a block off. Neil said it is to be tuned.

  This may also answer the open question about a block that is left tipped after a reversal at speed, held by friction at its base. That question suggested that the friction at the base should drop while the player steadies the block (`019 §5.1`).
- [~] 2.3 In the air. Nothing is steadied in the air, so that jumping or falling can drop what is carried (`027 §5.4`). With carried bodies at their own coefficient, and the player at 0 in the air, a block would grip the head at 0 throughout a jump. Neil said this might have to change, and he asked whether the player's coefficient in the air could be its current carry coefficient.

  Claude's points:
  - With the player rough at 6 in the air, a block on its head grips it as it does now: today the block receives the player's 6, rough, and the player has 0. So carrying through a jump stays as it is. In free fall the block barely presses on the head, so friction holds little either way, which is part of why the block drops now (`027 §5.4`).
  - But then the player isn't frictionless in the air, so it would grip walls. So it has 0 while it touches something at its side, as of the engine's last step; this makes "zero friction next to a wall" literal. The thing at the side may be another entity, such as a robot.
  - The contacts are from the last step, so on the tick when the player reaches a wall, it has 6 for that tick's step. The impact's normal force is large, so that one tick may take much of the player's vertical speed. To be measured: jumping into a wall, and falling past the corner of a ledge.
  - The ceiling is also a contact in the air, and so is the carried block. Bumping a tile ceiling would grip it at 6, taking horizontal speed. Contacts don't say what is at the ceiling, so having 0 under a ceiling of tiles needs more than `Contacts` has. To be measured.
  - Other options are (b), to steady in the air too, and let reversing hard, beyond the steadying force, be the way a block drops in the air; or (c), to accept that a block slides over the head in the air.
  - If (a) is chosen, the feature isn't about carrying any more, and perhaps it would be named `PlayerAirFriction`.

  Decision (Neil): try (c) first, without carry friction. The player keeps 0 in the air, as now. A player that grips a ceiling at 6 for even one tick is probably bad. How carrying through a jump feels is to be checked by playing.
- [x] 2.4 `CanBeCarried` stays, because it still says what the player steadies: not a platform (`025 §5.1`).
- [~] 2.5 A block stacked on a carried block now has its own coefficient against that block, not the carrier's (`027 §5.1`). Tall stacks were fairly stable when held by motors only at the bottom. Neil said to assume that it is fine for tall stacks to be less stable; this is to be checked by playing.

## 3. Where the code goes

- [x] 3.1 A `PlayerEntity`, which is a `WalkerEntity` that only the player is. Neil said that we might have to make one, and might want to. Decision (Neil): as laid out below. `PlayerEntity` derives from `WalkerEntity` to get the traction. Whether its rule also has 0 at a side contact is the subject of §1.6. It would be the natural place for situational friction that applies to nothing else.

  Claude's layout:
  - `SetFrictionAfterEntitySteps` and slipping (`SlipAfterEntitySteps` and its flag) move into `PlayerEntity`. Without the carrying branch, the player's rule is short: 0 while it slips or is in the air, otherwise its ground coefficient, rough. The player's `EngineFriction` is already 0, so the rule can be read as "its engine friction, except on the ground while it doesn't slip", with the engine friction serving as its coefficient in the air.
  - In `Entity`, every other body's coefficient stays the `EngineFriction` of its tuning, all the time. `UpdateFromFeatures` puts it into the engine when the entity is built, and when the features change. It leaves it out now because `SetFrictionAfterEntitySteps` sets it every tick. `PlayerEntity` would override that, so as not to set its material twice.
  - Steadying stays in `Entity`. The carried body steadies itself with its own joint, reading its support's tuning, in its own step. Moving steadying into `PlayerEntity` would need either `Entity` to know about `PlayerEntity`, or the player to find what is on its head, which it doesn't know now.
  - `WalkerEntity` keeps traction, the animation properties and the controller, and loses the account of friction in its doc comment. Robots are plain `WalkerEntity`s.
  - The player is built as a `PlayerEntity` in `WorldNode.CreatePlayer`. `WorldNode.Player`, `PhaseAction.Player`, the player's controller and the carrying probes receive a `PlayerEntity`.
  - `PlayerEntity` belongs in the entities subsystem, beside `WalkerEntity`, because it is a kind of body, and its friction is how it meets other bodies, not behaviour. The subsystem's `intent.md` already names the player and friction, so it needn't change.
- [x] 3.2 Where is the player's ground coefficient read from? Decision (Neil): (b), for now. Only the player would have a ground coefficient, and `Entity` and `WalkerEntity` wouldn't read it. Options (Claude):
  - (a) `PlayerEntity` reads the feature `PlayerGroundFriction` itself, and `BodyTuning.GroundFriction` is removed. Against: the player's tuning then no longer contains all of how its body meets other bodies, and a test can't give the player another ground coefficient through its body, as `NoDrag` does for drag; it can only do so through the features, as tests do now.
  - (b) `BodyTuning.GroundFriction` stays, and its doc comment says that only a player entity reads it. Every body's values stay in one place, as `029 §1.1` and `019 §6.1` have it. But it is a value that does nothing on any body but one. The steadying values already are like that, since only the player's tuning has them; but `Entity` reads those for any carrier.
  - (c) As (b), and `PlayerEntity` requires the tuning's ground coefficient: it throws if the tuning has none.

  Claude leans (b): what a body is like stays in its tuning, as with the steadying values, which only the player's tuning has, like the ground coefficient.
- [x] 3.3 Slipping is only the player's, but `RunAction.Run` receives a `WalkerEntity` (§1.3), and so do the player's controller and `WalkerEntity.Controller`. Decision (Neil): (b), with `Run` returning whether the entity should slip, in place of §1.3's flag. Options (Claude):
  - (a) `SlipAfterEntitySteps` stays on `WalkerEntity`, and `Run`'s flag says whether to call it. Nothing else changes. But every walker can then be told to slip, and on anything but the player it would have to do nothing, or else keep the machinery that §1.1 removes.
  - (b) Slipping is on `PlayerEntity` only. `Run` returns whether the entity should slip, or receives an action to call, and the player's controller makes its entity slip. The controller then needs a `PlayerEntity`: it becomes an `ICharacterController<PlayerEntity>`. `PlayerEntity` stores the controller, hiding `WalkerEntity.Controller`, and overrides `Control`, `ControlPaused` and `RequestsPause` to call it. `ICharacterController` is contravariant, so a controller for any walker still fits a player. But the hidden property is a wart: a player could be given a controller of each kind.
  - (c) As (b), but the controller moves out of `WalkerEntity` into a generic base, `ControlledEntity<TSelf>`, that every controlled kind of body shares, and whose controller is an `ICharacterController<TSelf>`. There is no hiding. `SimpleControlledEntity` could share it too. It is more machinery, for three kinds of body.

  Claude leans (b), if `Run` returns whether to slip: §1.3's flag becomes `Run`'s result, and only the player's controller acts on it.
- [x] 3.4 What changes in tests and probes (Claude, from reading them). Decision (Neil): as listed.

  Changes needed because a name changes:
  - `BodiesTest.Colliding_bodies_share_their_momentum_without_bouncing` sets `RobotGroundFriction` to 0; that becomes `RobotEngineFriction`.
  - `CarryProbes.Describe` says "player" for any `WalkerEntity` support, and robots are `WalkerEntity`s too: the check becomes one for `PlayerEntity`.
  - The carrying probes' `WalkerEntity player` parameters may become `PlayerEntity`, but needn't.

  Tests that may fail, because what they test now rests on different friction:
  - `BodiesTest.A_block_that_lands_on_the_players_head_stays_there_while_the_player_runs`. The catch at landing, and the block staying put to within 0.05 tiles, came from the player's carry coefficient. Now the block grips the running player at 0, so steadying alone holds it. This test is where `PlayerCarrySteadying` gets tuned (§2.2). Its last part, stopping without throwing the block, rests on steadying and on the player's ground coefficient, which is 4 instead of 6.
  - `RidingTest.An_idle_player_stays_where_it_stands_on_a_patrolling_robot`. The player stands on the robot at the player's rough 4, as now, but the robot drives against twice its friction (§1.4). The test asserts that the robot covers more than 67 tiles in 30 seconds, so it checks the retuned drive under load. Also in `RidingTest`, `A_jump_from_a_robot_keeps_the_robots_speed` needs the robot to be moving at more than 1 tile per second.
  - `BodiesTest.A_running_player_pushes_a_robot_faster_than_it_walks` and `A_robot_that_walks_into_an_idle_player_turns_round`. The robot no longer slips while driving, and its drive is raised. The second test asserts that the idle player isn't moved, which the player's grip, 4 times its weight, should still hold against a raised drive. To be seen.
  - `PhaseTest.RunningAtStackedRobotsGrabsTheBottomOne`: the top robot stands on the bottom one at the robots' own coefficient instead of 6.

  As far as reading shows, the player's own tests in `PlayerControllerTest` are unaffected, including that it has no friction in the air and that friction stops it without reversing, because the player's rule doesn't change (§1.6).

  New tests, kept few:
  - The case that started this: the player runs off an idle robot about as quickly as off tiles. A robot boxed in between two walls stands still (`_move` 0), with the player on it.
  - Perhaps: a block on an idle robot stays on it, at the block's own coefficient. This is probably covered by playing.

  Probes to compare before and after, run on this branch before the change: `ride-robot`, `ride-platform`, `run-off`, `push`, `carry`, `carry-checks`, `wobble`, `offset-landing`, `tilted`, `landing`, `buffered-landing`, `player`, `phase`. The probes about carrying will differ by design. The rest should print about what they did before.

## 4. Results, 2026-10-26

- [x] 4.1 As built (Claude), it is as §3 has it. `PlayerEntity` sets its friction after it steps. Every other entity puts its tuning's engine friction into the engine when it is built and when the features change. `CarryFriction`, `PlayerCarryFriction`, `RobotGroundFriction` and `RobotCarryFriction` are gone, and `RobotEngineFriction` is new.
- [x] 4.2 Tuning (Claude), for §1.4 and §2.2. `RobotEngineFriction` is 0.1, `RobotDriveForce` is 14.0625 (11.25 plus the robot's friction on tiles, which is 0.1 times its weight, 28.125), and `RobotTopSpeed` is 3.75. Unloaded, a robot starts as fast as before and settles at the same speed, 2.73 tiles per second: the `push` probe prints exactly what it did before. Carrying the player, the robot walks at 1.88, where it walked at 2.5 before.

  Worked out, not measured: a block of mass 2 on a robot should stay on through starts, which speed the pair up at about 1.9 tiles per second per second, less than the 2.8 that the robot's coefficient holds. The block should slide when the robot brakes to turn round.

  `PlayerCarrySteadying` is 60, raised from 0. Below 55, a block that landed on the running player's head 5 tiles per second slower than it slid off. 60 is close to the player's drive, 67.5. How 60 plays against the lip of a tunnel is not checked.
- [x] 4.3 Found before the change, on this branch: four tests failed, three of them because the robot's first move had become left, with `ArbitraryFirstMove` at -1. In the robot-riding room, the robot then walked off the end of the floor. `ArbitraryFirstMove` is 1 again, as it was before #54. The baseline was taken with it at 1: 141 of 141 tests pass.
- [x] 4.4 After the change, 142 of 142 tests pass. Among them is the new `The_player_runs_off_an_idle_robot_about_as_quickly_as_off_tiles`, in which the robot stands on a block, where it doesn't patrol. Against the code from before the change, the player was still on the robot after 60 ticks; now the player is off within 15. `RidingTest`'s patrolling robot must cover more than 50 tiles in 30 seconds with the player on it, not 67 (§1.4).
- [x] 4.5 The probes, compared with the baseline. `ride-platform`, `push`, `landing`, `buffered-landing`, `player`, `phase` and `drop` print what they did before. `ride-robot` differs because of the robot's slower loaded speed (§4.2). In `run-off`, the player leaves an oncoming robot's head in 10 ticks, smoothly, where before it stuttered for 17. In `carry`, `carry-checks`, `wobble`, `offset-landing` and `tilted`, carried blocks move over the head as little as before or less: at most 0.008 tiles in `wobble`, against 0.013.
- [ ] 4.6 The following are left to playing, and were moved to the design docs' open questions:
  - Carrying through a jump (§2.3).
  - Tall stacks (§2.5).
  - The speed of a loaded robot, and the robot's coefficient for puzzles (§1.4).
  - The steadying force against the lip of a tunnel (§4.2).
