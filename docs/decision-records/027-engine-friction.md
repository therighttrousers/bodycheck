# 027: Engine friction for walkers and carrying

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

Closed on 2026-10-25. Outcomes and unresolved items are in the design docs: [movement.md](../designs/movement.md) and [architecture.md](../designs/architecture.md).

## Context

Before this record, a walker's friction was its own, and the engine's friction for it was 0. A grip motor between the walker and what it stood on held the walker with the walker's coefficient times the load, which `Entity.ComputeLoad` added up through the stack (019 §1.5). What a walker carried was held the same way, with the carrier's coefficient. So `RunAction.Run` had to take that friction back off while driving, keep only part of it while reversing (019 §4.8) and take all of it off while jumping (019 §6.5). A landing also needed a catch on top (019 §2.1).

Neil, on branch `refactoring`, said that the load is approximate and its interplay with the run isn't obvious, so let the engine's friction do it, as it already does for blocks on tiles. The obstacle was the reason a walker's engine friction was 0: with it, a walker grips walls, and loses its speed when it lands.

## 1. Where friction comes from

- [x] 1.1 Option: a second, frictionless body, slightly shorter and wider than the walker, joined to it, so that it touches walls first. Neil tried it. Rejected, because the joint stretches. With the mass split evenly, every force and impulse computed from the walker's `Mass` had to be split across both bodies, and jumps fell short. With a light second body, a wall pushes it aside and the walker's own box meets the wall.
- [x] 1.2 Neil's proposal: the walker's engine friction is its ground coefficient while it stands on something, and 0 in the air, so it slides along walls. It worked better than anything else tried.
- [x] 1.3 Neil: a walker's friction is also 0 on any tick its controller drives the way it is already going, or jumps, so that only traction moves the walker against its support. Driving against a wall and jumping no longer catches on the ground's last contacts.
- [x] 1.4 Carrying (Claude). A body has one coefficient for all its contacts, so a walker that slips while it drives would let go of what is on its head. Godot passes a rough material's coefficient to Jolt as negative, and Jolt combines two bodies' coefficients as the absolute value of the smaller (`jolt_space_3d.cpp`, Godot 4.7.2). So a rough coefficient wins over one that isn't rough, and of two rough ones, the larger wins. What stands on a carrier therefore takes the carrier's `CarryFriction` as its own coefficient, rough. The engine multiplies it by the normal force, so `ComputeLoad` goes. A landing's impact comes with friction, so the catch goes too. The steadying motor (019 §5) stays.
- [x] 1.5 A walker's ground coefficient is rough too, because tiles' coefficient is 1 and the smaller would win, making the player's 4 into 1.
- [x] 1.6 When is the friction set? At the end of the tick, for this tick's step. In `_IntegrateForces` it was a tick late: Godot runs that when it flushes the engine's queries, before the scene tree's physics process, so it saw the controller's decision from the tick before. Claude first set it at the end of `Entity.Step`, which was safe because each entity sets only its own coefficient, from its own support and controller. Neil moved it to the end-of-tick actions, so that every change that waits, waits for the same moment, and named it `SetFrictionAtEndOfTick` (architecture, "Timing in names").
- [x] 1.7 Neil: the player can't be carried (`CanBeCarried = false`). When carried, it received a robot's carry coefficient, 6, and couldn't run off the top of a robot going the other way. Instead, the player stands on a robot with its own ground coefficient, and isn't steadied there.

## 2. The run

- [x] 2.1 Traction is a motor with the drive as its limit, and a flag for whether the walker slips. When reversing without a jump, the walker doesn't slip: the engine's friction then helps to stop it, and stops at no slip, which is what 019 §4.8 computed by hand.

## 3. Results, 2026-10-25

- [x] 3.1 133 of 133 tests pass. Probes were compared against the commit before the experiment (`25a944f`):

  - `player`, `push`, `run-off`, `offset-landing`, `drop`: as before.
  - `landing`: an idle landing slides to a stop over 5 ticks, from 8.1 tiles per second, instead of stopping dead.
  - `landing`, `buffered-landing`: the tick after a jump no longer brakes (019 §6.5), presumably because the jump's impulse leaves no normal force for the engine's friction to scale, where the motor's limit was fixed. It leaves at 8.17 tiles per second, against 6.79.
  - `ride-robot`, `ride-platform`: two ticks after a jump, rider and carrier differ by 0.06 tiles per second, against 0.
  - `wobble`: the start of the run is unchanged, at 5.44 tiles per second after 20 ticks, with the block flat. Stopping from 7.5 tiles per second takes the player 2 ticks, against 4. The block slides 0.21 tiles forward and tips to 0.27 radians, against 0.11 and 0.21, then settles flat 0.07 tiles ahead of the player's center, against 0.005. The engine's friction follows the normal force from tick to tick, and the normal force rises at the front corner as the block tips; the motors' limits were fixed for the tick.
- [x] 3.2 Left open after these results, and where each went:

  - the stop in `wobble` (4.1);
  - carried blocks against walls (§4);
  - a block stacked on a carried block (5.1);
  - a block landing on a head (5.3);
  - the design docs, which still describe the grip motor's friction, until this record closes.

## 4. What is carried, against walls

- [x] 4.1 Neil, after playing: the stop in `wobble` is fine, and so is the rider's speed after a jump. A carried block gripping walls with its carrier's coefficient is worth fixing. A block stacked on a carried block can wait.
- [x] 4.2 Options (Claude):

  - (a) While what is carried touches something at its side, as of the last step, it has its own coefficient, not rough.
  - (b) Carried bodies retain their own friction, and a grip motor holds them on, limited by the carrier's coefficient times the normal force the engine reported at the support. There is no load to add up, but it is a tick late and solved apart from the contacts.
  - (c) Per-contact friction, which Jolt has but Godot doesn't expose.

  Neil: try (a).
- [x] 4.3 Measured on 2026-10-25, with a block of mass 2 on the player's head, with and without (a). Holding toward a wall, touching it, and jumping, the player rises 0.31 tiles with (a), against 0.004 without. It rises 0.38 with no wall, and unloaded, against the wall, 4.57. Running at a tunnel 2 tiles high, which the player fits and the block doesn't: with (a), the block's side meets the tunnel's lip, the block is knocked off behind, and the player runs on in; without, the player stops at the lip and stays there. `wobble`, `carry-checks` and the tests are as before (133 of 133).

## 5. After playing with it, 2026-10-25

- [x] 5.1 A block stacked on a carried block grips the carried block at the carrier's coefficient, since it makes the carried block rough. Neil, playing with tall stacks: they are fairly stable, and only the bottom is held by motors, which makes sense. This is kept for now. Open: whether to fix it later.
- [ ] 5.2 Steadying. Neil, tuning in a long test room: the torque matters most. `PlayerCarrySteadying` is 0 and `PlayerCarryTorque` is 100. Open: whether to drop the steadying force altogether.
- [x] 5.3 A block landing on a walker's head has its own coefficient for the impact (3.2). Neil: fine as it is. What players will care about is whether they can catch a falling block; for now they can't, which is fine. Open: whether to fix it.
- [x] 5.4 Dropping what is carried. Neil proposed a simple rule that may be intuitive, and seems close to how it works already: nothing is steadied while its carrier is in the air. Claude tried it, in `Entity.Steady`, and it was measured with a block of mass 1 and 2 on the player's head, with and without the rule. With steadying at 0, the rule only turns off the torque in the air.

  - Jumping in place, and running and jumping: the block stays on either way. Running and jumping, a block of mass 1 tilts by up to 0.18 radians with the rule, against 0.01.
  - Running, jumping, and reversing in the air: the block comes off either way. In free fall it barely presses on the head, so the engine's friction, which scales with that pressing, can't hold it against the player's braking; only a motor could.
  - Running off a ledge 2 tiles high, idle on landing: a block of mass 1 comes off with the rule and stays on without. In the air it tips by 0.1 radians with nothing to level it, and the landing's stop, in 2 ticks, throws it forward off the head. A block of mass 2 stays on either way.
  - Running off the ledge and reversing in the air: the same either way; mass 2 comes off, mass 1 stays.

  So jumping and reversing already drops a block, through friction, with or without the rule. What the rule adds is that a block tilts in the air, which a hard landing may then finish.

  Decision (Neil, playing): retain the rule; players already have to take some care running off a ledge with a block, and only a little more now; and a jump from idle to the side always knocks the block off, a simple motion. When steadying is animated, with the player's arms raised, lowering the arms in the air would show that the steadying waits for the landing.
- [x] 5.5 Neil, testing: riding a platform up while driving against a wall stalls the platform. Near an end of the platform's run, where its drive is small, this holds it still. The probable cause is the walker's rough ground coefficient gripping the wall too, which is the walker's side of §4: when driving into the wall, the walker's speed against the platform is about 0, and often a little backwards, which `RunAction` takes for a reversal, so the walker doesn't slip. It was checked, and addressed, in §6.

## 6. A walker stalling a platform by driving into a wall

- [x] 6.1 Measured (Claude, 2026-10-25), in a shaft with a wall from floor to ceiling and a platform rising beside it, 0, 0.05 or 0.1 tiles from the wall, with the player on the platform driving into the wall. The traction's push-back moves the platform away from the wall, about 0.6 tiles in 60 ticks, and the platform's controller pulls it back. As the platform comes back under the player, whom the wall holds, the player moves backwards against the platform at about 0.22 tiles per second. `RunAction` took that for a reversal, so the player didn't slip, and its ground coefficient, 4 and rough, gripped the wall with about the drive for a normal force. At 0 tiles from the wall, the platform went from 5.35 tiles per second to 0 at 7.6 tiles up, was pulled back down, and the player fell off. When pushing into a wall on the floor, the speed alternated between exactly 0 and -2e-18, so the player's friction went on and off every tick.
- [x] 6.2 Options (Claude):

  - (a) driving toward a side the walker touches is driving, not reversing, so the walker slips;
  - (b) a reversal needs a speed beyond a small threshold;
  - (c) a walker touching something at its side isn't rough;
  - (d) a walker touching something at its side slips.

  Neil chose (a), since a simple test decides it, not a threshold. He allowed (b) only with a very small threshold, and ruled against (c) and (d), which change friction again. The measurement ruled out (b), because the backward speed, 0.22, is no noise. Built: `RunAction` takes driving into a side the walker touches for driving, with the drive force, not the brake.
- [x] 6.3 Results: at 0 and 0.05 tiles from the wall, the platform rises its whole way at 5.36 tiles per second with the player driving into the wall, as it does with the player idle. The player's friction stays 0. The tests (133 of 133) and the probes `player`, `push`, `run-off`, `corner`, `ride-robot` and `ride-platform` are as before.
- [x] 6.4 The traction's push-back moves a platform sideways, and at 0.1 tiles from the wall the player still slides off the platform's corner into the gap. Neil: not an issue, because LDtk puts platforms on whole tiles, so none is 0.1 from a wall, and a platform should move when the player drives against a wall.
- [x] 6.5 Found while measuring, not from this record, and taken up in 028: a walker falling while it holds toward a wall it touches stops in the air once it falls at about 20 tiles per second, and stays there, while its velocity keeps growing. Falling idle beside the wall, it lands. This happens with or without (a). The cause is probably Jolt's continuous collision detection, with `penetration_slop` and `continuous_cd_max_penetration` both 0: the wall the walker is pressed against would stop every sweep at its start. This is not yet checked.

## 7. Timing, named

- [x] 7.1 Neil, renaming for timing (architecture, "Ticks and steps" and "Timing in names"): `IEndOfTick` became `IDefer`, with two points in a tick.

  `RunAfterEntitySteps` is the old end of the tick: once every entity has stepped, before the engine's step. The friction of 1.6 and slipping are set there, as `SetFrictionAfterEntitySteps` and `SlipAfterEntitySteps`.

  `RunAfterPhysicsStep` is new: it runs at the start of the next tick, before any entity steps, played or paused. A change of gravity scale waits for it, as `SetGravityScaleAfterPhysicsStep`, so that controllers this tick, and this tick's step, see the gravity they reckoned with. This replaces `024 §1.2`'s compensating force, which was applied with the change before the step.

  In an earlier arrangement, drained first in `_Process`, once a frame, the queue lost a phase's restored gravity when the phase was released while the game was paused, since a paused world gets no `_Process` and the next tick cleared the queue. It could also lose actions whenever a frame held two ticks. Draining at the start of each tick fixed both problems. A test, `ReleasedWhilePausedRestoresGravity`, checks the first.
