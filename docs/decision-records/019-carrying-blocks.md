# 019: Carrying blocks on walkers

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event, on 2026-10-20, was issue #22, "Allow blocks to be carried", taken up as one of the last changes before a playtester is onboarded. The record was closed on 2026-10-20. Outcomes are in the design docs: [movement.md](../designs/movement.md), [architecture.md](../designs/architecture.md) and [models.md](../designs/models.md). What is still open is in the open questions of [movement.md](../designs/movement.md).

Picking a block up is already easy: one phases down into it from above or from the side, and it ends up on the player's head. But it doesn't stay there, though it does stay on platforms and on other blocks. The cause is that where two bodies touch, the engine uses the smaller of their coefficients of friction, since no body is `Rough` (`001 §1.4`). A walker's coefficient is 0 (`005 §3.8`), so every contact it has slides freely. At its feet, traction stands in for friction, but at its head nothing does. A block's friction of 1 is thrown away on the one contact by which it is carried. Godot exposes neither a per-contact friction callback nor friction per shape, so the walker can't have a grippy top alone.

Neil's position is that a controller on the block, applying friction as traction while the block stands on a walker, feels wrong: blocks aren't controlled by anything, and future simple props shouldn't need controllers. That position suggests a solution in `Entity` or `WorldNode`.

Goals:

- A block carried by a walker moves with it, as a block carried by a platform does.
- No controller on props.

Tensions:

- `005 §3.8` decided that the base `Entity`, which is what a block is, has no motors.
- Neil would rather not write lifetime-management code (`005 §3.8`), meaning a joint should live exactly as long as what uses it.

## 1. Where the grip lives

- [x] 1.1 Who grips the carried body?

  Decision (Neil): (d).

  - (a) A controller on the block, applying traction as friction while it stands on a walker. Against: blocks aren't controlled (Neil), and the block isn't acting, only being held.
  - (b) `WorldNode` finds, each tick, the pairs of an entity and the walker under it, and grips them. Against: it puts a rule of bodies in Simulation, whose `intent.md` excludes that, and `WorldNode` would manage the joints' lifetimes.
  - (c) The walker grips what stands on it, the mirror of traction, by which it grips what it stands on. Against: a walker has any number of riders, so it needs a pool of joints that come and go with its contacts.
  - (d), chosen: every entity grips its support. An entity has at most one `Support`, so it has one joint, a child of the entity with node A the support, which is the structure of the traction joint. The joint's X motor has a target speed of 0 relative to the support, and a force limit of a coefficient of friction times the normal force on that contact. Such a motor is Coulomb friction: it holds until the push exceeds the limit, then slides.

  Rationale (Claude): no controller is involved, it covers anything with friction that ends up on a walker, and the joint lives as long as its entity. It breaks the letter of `005 §3.8` but keeps that item's reasons, because the lifetimes match, and because the rule that an entity switches off every motor before its controller runs covers this motor too.

- [x] 1.2 One joint or two?

  Decision (Neil): one. The base `Entity` owns the support joint, and the traction motor moves from `WalkerEntity` to the base `Entity`. With two joints, a walker could be under two motors on the same axis against the same support. This supersedes part of `005 §3.8`: every entity has a motor.

- [x] 1.3 How does a walker's controller drive, when its entity already applies friction?

  Decision (Neil): (c), worked out in 1.6. Neil put off unifying the two `ApplyRun`s: he wants to think first about what adding a new kind of walker should be like. He said `ApplyTraction` may change, to assume that friction is dealt with by `Entity`, though that may not be where we end up.

  Today both controllers call `ApplyTraction(sign(move) × topSpeed, drive + friction)`, where friction is `GroundFriction × Weight` when idle or reversing, and 0 otherwise. When idle, the call is a target of 0 with a limit of μN, which is exactly the base entity's friction, with the walker's ground friction as μ. A joint axis has one motor, with one target and one limit, so drive and friction can't be two motors added together.

  - Sketch (a): the controller's traction replaces the entity's friction for the tick, as now. An idle walker then just doesn't call it. The controller still adds friction in when reversing.
  - Sketch (b): the controller asks for drive only, and the entity merges the drive with friction. The target is the drive's. The limit is the drive plus the friction when the drive opposes the motion, or the drive alone when it doesn't. The rule "driving the way you're going gets no friction" moves into `Entity`, for every kind of body.
  - Sketch (c): the controller only adds to what the entity does, and corrects for the entity's friction where the rule says there is none. Neil weakly prefers controllers that add to what `Entity` does over controllers that replace it, and would keep the rule in the controllers. He said that duplicating the logic of the callers of `ApplyTraction` between `PlayerController.ApplyRun` and `RobotController.ApplyRun` doesn't matter here, since unifying them has been on his mind anyway.

  Seen in passing: when reversing, the target is the far top speed and the limit includes friction, so for the rest of the tick friction keeps pushing past zero. This lasts at most a tick, and is in the code today.

- [x] 1.6 What does "adding" mean for one motor?

  Decision (Neil, agreeing with Claude): as leaning.

  Two motors on one axis really do add: the solver finds a force for each. One motor has one target and one limit, so adding needs a rule. Claude's leaning, on the ground: `Entity` sets its friction, which is a target of 0 and a limit of the friction force F, and exposes F. The controller's traction adds force to the limit, and the controller's target becomes the motor's target. `ApplyTraction(targetSpeed, extraForce)` gives a target of `targetSpeed` and a limit of F + `extraForce`, and the motor is off when that limit is 0 or less. Only the force adds. The target is replaced, since there is only one, but the entity's target is 0, so an idle walker that calls nothing brakes as it does now.

  The cases of today's controllers, with F their ground friction times their weight:

  - Idle: no call.
  - Reversing: an extra force of the drive.
  - Driving the way it is going: an extra force of the drive minus F, which may be negative and which corrects for the friction.

  All three give exactly the motor of today, as does driving above top speed, where the drive is 0 and the motor is off.

  Rejected: a second joint for the drive, with two motors that add in the solver. They do add exactly, but a controller can't cancel the friction motor. While moving, that motor pushes back with all of F, so a forward drive would need F more, and the walker would then also hold its speed against pushes with F more.

- [x] 1.4 Where does each coefficient of friction come from, and how do two combine?

  Decision (Neil, 2026-10-20): (c), below. Neil put off to the end of this PR the question of whether a controller should be what tunes a walker's ground friction and carrying friction. A controller does that only if it is expected to change them in reaction to its surroundings.

  Neil put the item off, to be taken up again before this PR is finished. Until then, the motor uses the rider's own coefficient, and ignores the support's.

  Neil expects friction to be what simulates a walker grabbing its rider, so a walker's head probably needs more than a block's 1. The walker's 0 was only ever needed on its sides (against gripping walls) and for landing (against losing speed). The motor fixes landing for walkers anyway, since traction's limit comes from tuning, not from the contact's impulse (`001 §2.1`). With the support's friction ours, a walker's head can grip.

  Neil, spitballing: bodies get a `BottomFriction` and a `TopFriction`, with the bottom treated as rough, so that the larger of the two wins. Claude said that with the larger winning, ice (a low top) can't make a block (a high bottom) slide. Claude said that once a walker's top no longer has to be 0, the usual rules work: the smaller wins, or the product, with a walker's top at 1. Only the sides need to stay frictionless, Claude said, and they keep the engine's friction.

  Today a walker's ground friction is a feature (`PlayerGroundFriction`, `RobotGroundFriction`, 4), while a block's friction and a platform's friction are in `BodyTuning`. Whether the walker's ground friction becomes a body value with the rest is part of this question.

  The item was taken up again on 2026-10-20, after 4.7. How much grip a walker's head needs was then computed, for the player (of mass 1) carrying a block of mass 2, with gravity of 28.1 tiles per second squared:

  - Driving forward from rest: the drive, 67.5, accelerates all three units of mass at 22.5, which friction of 0.8 holds. The block that slipped in `wobble` and `carry` slipped because of 4.8, not because of the drive.
  - Braking, idle: the player's friction, 4 times the load, decelerates both at 4 g. Holding the block needs a coefficient of 4, as much as the walker's own grip on the ground.
  - Reversing: friction and the reverse drive, 135, decelerate both at 5.6 g, which needs 5.6.

  So with the rider's own 1, a block on a running player's head slides off forward whenever the player stops or turns. Any coefficient above the walker's own ground friction plus its reverse drive per unit of what it carries holds the block always.

  Options:

  - (a) As now, the rider's own coefficient, which is 1 for a block. A walker's head is slippery compared with its feet, and carried blocks slide off when the walker stops.
  - (b) Neil's spitball: a body's top and bottom have coefficients of their own. A surface may be rough, in which case the larger of two wins, as in Godot. A walker's top is rough, so the walker sets the grip on whatever it carries: the carrier grabs. Everything else stays smooth, so later surfaces like ice still lower friction under blocks and walkers alike. A walker's top coefficient is a feature, like its ground friction, read through its controller, because it is tuning that playtesting will want to change (`PlayerCarryFriction`, `RobotCarryFriction`).
  - (c) (b) without coefficients for tops in general: only a walker's head has one, and it always wins. It is less general than (b), and the same as (b) today.
  - (d) The product of the two coefficients, with a walker's top above 1. Real materials don't combine this way, but it is common in games. Ice under a walker's top would need care: a high head times a low bottom.

  Claude's leaning: (b), or (c) to start. A rough head is the "grabbing" Neil expects, and it names who decides: the carrier.

- [x] 1.5 Does the motor replace the engine's friction on supports, or add to it?

  Decision (Neil): (a), so that blocks keep their friction against walls, and for performance. If (a) turns out too complex, (b) is to be tried.

  On a block on a platform, the engine already gives friction 1.

  - (a), chosen: the motor adds only what the engine's combining rule dropped, and is on when the support's engine friction is less than the entity's grip. The engine keeps every contact it handles well. The motor is on only for riders of walkers, and its joint moves less.
  - (b) Every entity's friction with its support is the motor's, and the engine's friction is 0 on every entity. There is one source of friction on supports, and one rule for combining. Costs: a motor on every resting body, and entities lose friction against walls and against each other's sides; for example, a block wedged between two walls slides down.

## 2. Details of the motor

- [~] 2.1 The normal force.

  Decision (Neil): (e), to try first.

  - (a) `Weight`. It is simple. A block carrying another block would grip with its own weight only, while moving both. A block landing on a running player decelerates at only μg relative to the player, so it can slide off.
  - (b) The impulses of the floor contacts with the support, from `_IntegrateForces`, divided by the step's length. This is what the engine's friction would use, and it is right for stacks. On landing (Neil's question), the impact's impulse gives the next tick a large limit, so a landing block settles at once instead of sliding. The figure is as of the last step, so the tick of landing itself has no grip. Bounce is 0 everywhere, so there is no bounce to settle. A walker's traction keeps its limit from tuning, so the landing problem of `001 §2.1` doesn't come back.

  Claude's leaning was (b), if the engine reports the impulses well enough (2.3). It doesn't, so (b) is out. The options left after 2.3 are (a), (c), (d) and (e):

  - (a) `Weight`, as above.
  - (c) The load: the entity's weight plus the loads of the entities whose support it is, from each entity's `Support` as of the last step. It is found from the entity's ceiling contacts with other entities. Neil agreed to this: it could be expensive, but nothing will carry large stacks. A cap on the load can come if it is ever needed, and not before. It is right for stacks at rest, which is what carrying is. It leaves out vertical acceleration, such as a jump's thrust or a landing.
  - (d) (c), plus the impact on the tick after a landing, measured by the entity itself: its mass times the change in its vertical velocity relative to its support over the landing step, plus its weight. 2.3 found the engine's estimate of an impact a third of its size, so that estimate is no use for this. The entity has to keep the last tick's velocity, as history, not as a copy of what the engine holds.
  - (e) (c), with no limit on the tick after a landing, so whatever lands stops slipping at once. It needs no history: the tick after a landing is the tick on which the joint is anchored to a new support.

  What Neil cares about in impacts (2026-10-20) is G1 and G2:

  - G1: a walker that runs off a ledge and keeps driving the same way isn't slowed by landing. Slowing a walker that isn't driving is fine, and may help players stick tough landings.
  - G2: a block that lands on a walker's head stays there about when real physics says it would, or more often.

  G1, for every option: a walker driving the way it is going adds the drive minus F (1.6), so its limit is the drive whatever F is. That needs the controller to read the F that the entity applies in the same tick, which 1.6 already has the entity expose. An idle walker that lands stops dead under (d) and (e), and brakes as now under (a) and (c). A walker that lands while reversing is the catch: its target is top speed the other way, and its limit is the drive plus F, so with an impact in F it reaches full speed backwards in one tick. That walker's controller would have to add less, for example only as much of F as ordinary friction would be, which is controller logic that Neil doesn't mind duplicating (1.3).

  G2: by real physics, the impact's friction can take up to the friction coefficient times the impact's impulse off the slip. A block falling 2.2 tiles hits at 10.9 tiles per second, so with friction 1, the impact alone stops a slip of up to about 10.9, and past that, the rest slides off at μg. A block landing onto a player at top speed (15) slides about 0.3 tiles more and stays on.

  - (a) and (c) fail G2: with no impact term, a slip of 15 slides about 4 tiles, off the head.
  - (d) meets G2 about as physics says, a tick late. In the landing step the walker's contact has no friction, so the block slips for a tick, about 0.25 tiles at 15, before the motor acts.
  - (e) meets G2 by the "or more often" clause: a landing block always stops slipping, however fast the walker runs.

  Between (d) and (e): (d) keeps blocks that land on a sprinting player able to slide off when physics says so, which puzzles could use, while (e) is simpler.

  Neil's decision: try (e) first, and see whether it feels wrong. He expects it won't: when a block lands on a character moving fast and doesn't slip off, players will take it as intended, the character catching it.

- [x] 2.2 Where is the joint, on a body that rotates? (Raised by Neil.)

  Decision (Neil): (c), after (b) (4.3); first, (b) was to be tried. If (c) is easy to add after (b), Neil may try it even if (b) doesn't make blocks misbehave.

  A joint's place in each body is fixed in that body's frame when Godot builds the engine's constraint, which it does when node A changes. The joint is a child of the entity, so its point on the entity turns with the entity: put at a block's base, it is on a side face after a quarter turn.

  How the motor acts was read from the sources on 2026-10-20 (Jolt's `SixDOFConstraint.cpp`, Godot's `jolt_generic_6dof_joint_3d.cpp`):

  - Godot's body A is Jolt's body 1, and Godot's body B is Jolt's body 2. With no node A, body 1 is fixed to the world.
  - The motor's axes turn with body A.
  - The motor's push acts on both bodies at body B's point, where that point is now. So the push back on A is not at a point fixed in A.
  - The linear target velocity is passed on unchanged: it is B's speed relative to A.
  - A change of a motor's settings changes the constraint in place; only limits and their flags rebuild it.

  Accurate friction acts along the surface that is touched, at the point that touches it. So A should be the body whose face is touched, which gives the axis, and B the body whose point touches it, ideally a body that doesn't turn, which gives the point.

  That explains the walker's joint (PR #53, which fixed issue #48). A walker's feet touch its support's face, and a walker doesn't turn, so A is the support and B the walker, with the joint at the feet. On a tipped block, the axis lies along the block's top face, and the push is at the feet, exactly. Before #53, the joint was at the walker's center, a lever arm above the block's surface, which tipped the block.

  Why swapping A and B on the walker's joint didn't work, as far as can be told: the axis would then be the walker's, level while the block tips, and the point would be fixed in the block, turning away from the feet as the block tipped and as the walker walked along it. The target velocity's sign also flips: it is then A's speed relative to B.

  For a block carried by a walker, flat, as it is while carried, every option below is exact. A block tipped by an angle θ rests on its lower corner, on the walker's head, and the options compare as follows:

  - (a) The joint at the block's center, A the walker. The axis is level and right. The push is at the block's center, half its height too high, at any angle. It is the least accurate.
  - (b) The joint at the contact when anchored, A the walker, B the block. The entity moves the joint there before setting node A. The axis is level and right. The point turns with the block, so when the block is tipped the point is above the corner that touches, by the block's half-width times sin θ.
  - (c) As (b), and anchored again when the point has moved off the contact by more than some distance. It is the most accurate, by as much as the threshold allows. The constraint is rebuilt more often (3.3).
  - (d), Neil's, swapped: A the block, B the walker, with the joint at the top of the walker's head. The point is right at any angle, since the walker doesn't turn. The axis turns with the block, so when tipped it is off the surface by θ, and a push of F has a vertical part of F sin θ.

  Neither (b) nor (d) is exact while the block tips. Each is wrong by an amount proportional to the tilt for small angles: (b) in where it pushes, and (d) in which way it pushes. A carried block is flat, and a tipped one leaves soon after, so the difference lasts a short time.

  Claude's leaning: (b). It is as accurate as (d), and it keeps one rule for every joint, traction's included: B is the entity that owns the joint, A is its support, and the joint is at the contact when anchored. (d) would make the rule depend on which of the two is a walker, and would flip the target's sign. If tipped blocks behave badly on heads, try (c).

  Checked on 2026-10-20 with `--probe=joint-placement`, which is new: Godot takes the joint node's current place when node A changes, and not otherwise. In the probe, a motor pushes a weightless block along X, and the block's spin shows where the push is. With the joint at the block's center there was no spin, and still none after moving the joint to the block's base with node A unchanged. Then, after setting node A to another body, the spin was 0.62 radians per second, counterclockwise, as a push below the center gives. It was the same after setting node A back to the world. So (b) works by moving the joint, then setting node A; moving the joint without a new node A does nothing.

  What counts as a change, from Neil: a new value, compared as paths, not as objects. With the joint moved to the center, setting node A to a newly made path to the same body, to the same path object as before, or to its own value, all left the push where it was. Clearing node A and setting it again in the same tick moves the push. So today's `ApplyTraction`, which sets node A only when the support differs, rebuilds only then. (c) would have to clear and set node A to re-anchor on the same support.

- [x] 2.3 Does Godot's Jolt module report contact impulses well enough to limit a motor with?

  Outcome: no.

  It was measured on 2026-10-20 with `--probe=carry`, which is new, in the "Carrying" room. The measure was taken from each body's direct state, as the sum of its floor contacts' impulses along the normal over the tick's length.

  - A block resting on tiles, with a second block stacked on it, read exactly 1.000 weights, steady, where the true figure is 2.
  - The block stacked on it read 0.000 weights.
  - A block landing on the idle player's head read 7.70 weights on the tick of impact, 0.03 on the next, then 0.000 for as long as it rests there, from both bodies' sides. From the block's change in velocity (from -10.855 tiles per second to about 0), the contact really pushed 24.1 weights in that step, so the estimate is a third of it.

  So the figure is an estimate of each contact on its own, not what the solver applied. One body falling for a tick onto a static one gives exactly its weight, two resting bodies falling together give nothing, and an impact gives too little. The figure is right only for one body on tiles, which is the case that doesn't need the motor.

  Also seen, without any motor yet: when the player starts running, the block slides at 6 tiles per second relative to the player within 5 ticks, and is off its head within 10.

  Consequence: 2.1 (b) is out.

## 3. Consequences

- [x] 3.1 Carrying costs the carrier.

  This was decided in 6.4: carrying costs less than physics says, since the drive grows with the load.

  Neil's first leaning was that it should cost roughly what physics says it should. Before the player can phase, the cost can limit puzzles. Phasing lowers the cost greatly, since blocks can then be thrown.

  Claude said that physically, a loaded walker also grips harder, but traction's limit comes from tuning, not from the load (an open question in [movement.md](../designs/movement.md)). As it stands, Claude said, a carried block makes the player accelerate and brake by more than the masses alone would say, and for the cost to be roughly physical, traction's limit may need to grow with the load. Braking would grow with the load under 2.1 (c), (d) or (e), since the walker's friction would come from its load.

  Neil put off the decision: whether loaded walkers should grip harder is decided at the end of this PR, and then whether it stays an open question.

- [x] 3.2 Checked on 2026-10-20 with `--probe=carry-checks`: when the player is moved 3 tiles through entities, as a phase moves it, the player leaves the block where it was. The block falls straight down to the floor, with no jerk from its joints, which are still anchored to the player.

  To be checked: a joint anchored to a walker that phases, and so moves through entities before the engine's step (`015 §5.21`). With every limit off it constrains nothing, so it shouldn't snap.

- [x] 3.3 Checked on 2026-10-20 with `--probe=carry-checks`: a walker freed under a block causes no error. The block's grip is off from the next tick, and the block falls. Building a joint again by changing its node A takes about 17 microseconds.

  To be checked, as for traction (`005 §1.4`): what moving the joint costs for a body that changes support every few ticks, and what happens to the joint when its support is freed.

- [ ] 3.4 What does a motor cost?

  Neil said that if motors are expensive, a block shouldn't always have one. He put it off: 1.5 (a) already keeps motors to the bodies that need them, for friction against walls.

  The cost is not measured. Claude's estimate, from how Jolt solves constraints: a six-degree-of-freedom constraint with every axis free and one motor costs one row in the solver per iteration. A box resting on another has a contact manifold of up to four points, each with a normal row and two friction rows. So one motor is about a twelfth of the work of a resting box's contacts. The cost more likely to matter is moving the joint, since Godot rebuilds the engine's constraint when node A changes (3.3).

  It is to be measured with a probe: many blocks resting and carried, with the motor always on, and with it on only when needed.

## 4. The first draft

Claude built the first draft on 2026-10-20, on the decisions above, before Neil has read it.

- [x] 4.1 The draft as built.

  `Entity` owns the joint. Its node B is set when it is first anchored. Node A is set whenever the support changes, after the joint is moved to the middle of the contacts with what the entity stands on, level (2.2). Each tick, `Step` switches the motor off, applies friction, runs the controller and applies drag.

  Friction is on when the entity is on the ground and the engine's friction, the smaller of the two bodies' coefficients, falls short of the entity's own coefficient. It is then a target of 0 and a limit of the shortfall times the load (1.5 (a), 1.4 for now, 2.1 (c)). On the tick after a landing, `Landed`, friction adds as much force as stops the slip within the tick (2.1 (e)). That force is finite, so that a controller's correction of it stays exact in single precision. The support's coefficient is read from the engine (`PhysicsServer3D.BodyGetParam`), from the collider stood on, so tiles need nothing from Simulation. The load comes from the entities in contact from above whose `Support` is this entity, recursively. `Friction` is the limit applied.

  `WalkerEntity.ApplyTraction(targetSpeed, extraForce)` sets the target and a limit of `Friction` plus the extra (1.6). Both controllers call it only when driving: with an extra of the drive when reversing, and of the drive minus `Friction` otherwise. A walker's coefficient comes from its controller, as the new default interface member `ICharacterController.GroundFriction`, which the player's and the robot's controllers read from their features each tick. Other bodies use their `BodyTuning.EngineFriction`.

- [x] 4.2 Two rules were found while making the tests pass.

  - A walker whose controller doesn't run this tick has no friction, since its friction is part of its control. Tests that switch controllers off to coast a walker need this rule. The walker before also behaved so, since it had no traction then.
  - An entity that has been asked to move through entities has no friction until the engine's next step, since what it stands on is from before the move. The player's controller already skips its run on that tick (`015 §5.21`). Without the rule, friction braked a phase's throw (`PhaseKeepsTheCenterOfMassAndThrowsTheTargetBack`).

- [x] 4.3 2.2 (b) and 2.1 (e) clash.

  Decision (Neil): the proposal below, 2.2 (c), with the catch at the center.

  A block dropped onto a player running at top speed, landing at 5 tiles per second slower than the player, was caught by (e) at its base, which set it spinning: it tipped and fell off. With the joint at the center of a body that rotates, 2.2 (a), the catch is clean: both bodies end at 7.59 tiles per second, which is their momentum shared exactly, and the block turns by under 0.03 radians. The draft has (a) for bodies that rotate and (b) for the rest, which keeps walkers' joints at the feet, until Neil decides.

  - (i) As the draft.
  - (ii) (b), and let a landing catch tip blocks, as real friction would.
  - (iii) (b), with the catch's part of the limit acting at the center, which would need a second joint.

  Found by Neil, playing (2026-10-20): a block carried while running wobbles, and a block that lands partly off the head hangs over the edge and rocks, instead of falling off. Both were reproduced with `--probe=wobble` and `--probe=offset-landing`, which are new, in the "Carrying" room.

  - `offset-landing`: a block is dropped 1.2 tiles onto the idle player's head, its center 0.5 tiles to one side, which is 0.1 past the head's edge. The block tips to 0.76 radians, swings back to flat, and tips again, every half second or so, with its center rising and falling, and its center never moves more than 0.07 tiles further out.
  - `wobble`: the block slips back 0.45 tiles as the player starts running, since friction of 1 can't hold it to the player's acceleration (1.4), which leaves its center past the head's back edge. It tips back by up to 0.2 radians and stays there, held, until the player stops; then it slides forward to 0.23 tiles ahead of the player's center and settles flat.

  Cause: with the joint at the center, the motor holds the center's horizontal speed to the walker's. A block tipping off an edge turns about the corner it rests on, which doesn't slip, while its center moves outward. The motor resists the center's motion, so the block hangs from it like a pendulum. Real friction acts at the corner and doesn't resist tipping. So 2.2 (a) is wrong for ordinary friction, and the contact is right, but only the contact as it is now: (c).

  The catch at the base tipped the block because it stood in for an impact's friction without the impact. In a real landing, the friction's impulse comes with the normal's impulse, whose spread across the face balances the friction's torque. A square block with friction of 1 or less doesn't tip from it. Our catch comes a tick after the impact, against nothing but the block's weight.

  Claude's proposal: (c) for ordinary friction, with the joint anchored again whenever the contact has moved off it by more than some distance, in the entity's frame. On the tick of a landing's catch, the joint is at the center of a body that rotates, which is (iii) with one joint moved twice instead of two joints. Anchoring again on the same support needs node A cleared and set (2.2). Each landing then rebuilds the joint twice, and a body tipping on an edge rebuilds it every few ticks (3.3).

- [x] 4.5 Friction when a walker's controller doesn't run (Neil's question).

  Decision (Neil): (c). Counterintuitive, since `Entity` applies friction.

  The controller doesn't run only when `WorldNode.ControllersEnabled` is off, which only tests and probes use, to coast walkers. Pausing skips `Step` altogether.

  - (a) As the draft: a walker's coefficient is 0 when its controller doesn't run, through a parameter of `GroundFriction`.
  - (b) An entity that isn't controlled has no grip at all, whatever its kind. Only the engine acts on it, as `Step`'s documentation already says ("it only coasts, under drag and gravity"). It is uniform, and `GroundFriction` goes back to a property. A block on a walker then slides while controllers are off, which only tests and probes do.
  - (c), chosen: friction whether or not the controller runs. The tests and probes that coast a walker set its ground friction to 0 through `Features.Set` instead, which says what they mean. `controlled` then means exactly that the controller runs. Tests to change: `Colliding_bodies_share_their_momentum_without_bouncing` and `Driving_does_not_slow_a_body_that_is_over_top_speed`; the seams probe too.

- [x] 4.4 Results.

  - Tests: 105 of 105 pass, with one new one: `A_block_that_lands_on_the_players_head_stays_there_while_the_player_runs`. Another check was dropped from the new test: a block on a player that brakes slides off forward, since the player brakes at up to 4 g and the block grips at 1 g. That is 1.4's question.
  - The probes `player`, `ride-robot` and `push` print what they did before.
  - `landing`: a player that has been idle since take-off now stops on the first tick after landing (2.1 (e)), where it braked over three ticks before. Holding the run, the result is unchanged.
  - `ride-platform`: the idle rider ends 0.141 tiles from where it stood, against 0.171, and is at most 0.283 away, against 0.313.
  - `run-off`: from the fourth tick, the robot under the sprinting player recovers its speed faster, since its friction grows with the player's load on it, so it pushes back on the player less. The player leaves the robot at 9.99 tiles per second, against 9.89.
  - `phase`: the player lands on the robot and stops slipping at once, so the grab comes 2 ticks later, from 0.08 tiles further on. From 50 ticks after the grab, the trace is the same.
  - `carry`: when idle, the block stays on the player's head as before. When the player starts running, the block still slips back, 0.45 tiles, since the player accelerates faster than friction of 1 can hold it, and then the block holds on with its back half over the edge. That is 1.4's question too.

- [x] 4.6 2.2 (c) and 4.5 (c), as built.

  The grip acts where the entity touches what it stands on, except on the tick of a landing's catch on a body that rotates, where it acts at the center. The joint is anchored again when the support changes, or when it is more than 0.05 tiles above or below where it should act. Only height is checked, since the motor pushes only along X: where along X it acts changes neither the torque nor the slip it measures. So a walker, which doesn't turn, is anchored again only when its support changes, even when the contact moves along its feet. Anchoring again clears node B, sets node A, and sets node B again, so that Godot builds the joint even when node A is unchanged (2.2).

  A walker has friction whether or not its controller runs. The tests and the probe that coast a walker with its controller off set its ground friction to 0 too: `Colliding_bodies_share_their_momentum_without_bouncing`, `Driving_does_not_slow_a_body_that_is_over_top_speed`, and `--probe=seams`.

  `Load` is now `ComputeLoad()`, a method, since it walks the stack. Neil said that a property that does a lot of work surprises, and hides the recursion.

- [x] 4.7 Results.

  - Tests: 105 of 105 pass.
  - The probes `player`, `landing`, `ride-robot`, `ride-platform`, `push`, `run-off` and `phase` print what the first draft did.
  - `seams` loses no speed beyond drag.
  - `offset-landing`: the block, landing with its center 0.1 tiles past the head's edge, tips off over 13 ticks, falls, and comes to rest on its side on the floor.
  - `wobble`: the block slips back as the player starts running, as before, but now tips off the back of the head and falls, after about 12 ticks. That is right for friction of 1, which can't hold a block to the player's acceleration. It makes 1.4 the next question: carrying while running needs a walker's head to grip harder.
  - `carry`: the same, when the player starts running.

- [x] 4.8 A walker standing still drives as if reversing on the first tick of a run.

  Decision (Neil): (b), in a commit of its own before 4.10, so that he can see how it changes carrying.

  Its ground speed is about zero, often just below, and the controllers' test for reversing, `speed != 0 && move * speed <= 0`, then holds. So the controllers add the drive to the full friction, with a target of top speed. Since 1.6 the friction is 4 times the load, so when carrying a block of mass 2, the first tick's limit is about 400 against the drive's 67.5, and the player jumps to 6.9 tiles per second in one tick, out from under the block. The same overshoot, without a load, is in the code from before this record (1.3, "Seen in passing"), and in every reversal: friction keeps pushing past zero for the rest of the tick.

  - (a) Count a walker as reversing only above some small speed.
  - (b), chosen: when reversing, the controller adds only as much of the friction as stops the walker within the tick. It is an extra force of the drive plus the smaller of F and the walker's mass times its speed over the tick's length, minus F. It removes the overshoot in every reversal, and so changes the reversal in `--probe=player`. It ignores what the walker carries, which also has to be stopped, so the cap is low by that much.
  - (c) Both (a) and (b).

  Claude, asked by Neil, said (b). It removes the overshoot in every reversal, which gives the player finer control. It covers (a)'s case on its own: standing still, the friction it adds is what stops a speed of about zero, so the first tick of a run gets the drive alone. Better than ignoring what the walker carries is to use the stack's mass, its load over gravity, in place of the walker's own mass.

  As built: both controllers, when reversing, add the drive plus the smaller of `Friction` and the force that stops the stack within the tick (its load over gravity times the speed over the tick's length), minus `Friction`.

  Results (105 of 105 tests pass):

  - `wobble`: when the run starts, the block stays on, tilting by at most 0.05 radians and settling flat within 18 ticks. Stopping still tips it forward off the head (4.10).
  - `carry`: the block stays on the running player.
  - `player`, `landing`, `ride-robot`, `ride-platform`, `phase`: unchanged. The player's reversal from top speed is the same, since the cap binds only below about 1.9 tiles per second, where friction alone would stop the player within a tick.
  - `push`: the robot turns away from the idle player without the overshoot: 0.38 tiles per second back on the second tick, against 1.83.
  - `run-off`: the robot that the sprinting player pushes back no longer springs forward to 3 tiles per second on the fourth tick; it stays near 0 until the player leaves it. Since the robot pushes back on the player less hard, it lets the player leave at 8.43 tiles per second, against 9.07, and land at 9.70, against 9.99.

- [x] 4.9 1.4 (c), as built.

  A walker's head has a coefficient of its own, `CarryFriction`, which wins over the rider's. These are the new features `PlayerCarryFriction` and `RobotCarryFriction`, with the value 6. They come through the controllers, as ground friction does, until the end of this PR (1.4). A walker riding a walker uses `CarryFriction` too. The probes `player`, `landing`, `ride-robot`, `ride-platform`, `push`, `run-off` and `phase` print what they did before it. 105 of 105 tests pass.

- [x] 4.10 Friction can't make a walker grab what it carries: a block that doesn't slide tips.

  Decision (Neil): (a), after 4.8, for the player only.

  A square block on a support that accelerates or decelerates at more than gravity tips over its edge, however hard friction holds it, since the push at its base and its inertia at its center make a torque that its weight can't balance. Seen with a coefficient of 6:

  - The player stopping from 8 tiles per second decelerates at about 5 g, and the block, which no longer slides, tips forward over the front of the head and falls, within 10 ticks. The check that a block stays on when the player stops is out of the new test for now.
  - `wobble`: the first tick of the run (4.8) throws the block back the same way.

  With 4.8 (b), starting a run accelerates at 0.8 g with a block of mass 2, which doesn't tip it; stopping and reversing still would.

  - (a), chosen: the grip holds the rider's rotation as well. It uses the joint's angular motor about Z, with a target of the support's spin and a torque limit of its own, on while the rider is carried. It is the same joint, so there is no new lifetime. It is what a hand does. It is real physics only in the sense that a hand is.
  - (b) Lock a carried body's rotation while it is carried, and unlock it when it leaves. A body's axis lock is engine state that changes, set and cleared by the entity. It is simple, but nothing limits it, so a carried block never tips, even when hit.
  - (c) Accept it, which means that blocks tip off when a walker stops or turns hard, as real ones would on a tray. Carrying then takes care, which puzzles could use. It may just feel bad.
  - (d) Walkers brake and turn more gently while carrying. This changes how the player feels to control, and only moves the limit.

  Claude's leaning: (a). A torque limit keeps it physical enough that a hard hit can still knock a block off, and it extends the grip that is already there.

  Neil said that a grip that complements traction might have solved the original problem on its own. But players and robots are different kinds of critters. The player should grip what it carries, because players expect it to. A robot needn't: being indifferent to whether it carries or drops what the player drops on it fits the story.

- [x] 4.11 4.10 (a), as built.

  While a body that can turn stands on something with a `CarryHold`, its grip's joint also drives its spin about Z, relative to what it stands on, towards 0, with at most the hold times the body's load as torque. The player's hold is the new feature `PlayerCarryHold`, a length in tiles, 3 by default; holding a block of 1 tile through a reversal takes about 2.3. Robots have no hold. The angular motor is released with the linear one at the start of each step, and before a move through entities.

- [ ] 4.12 Results, 2026-10-20.

  - 105 of 105 tests pass.
  - The carrying test now also stops and turns round with the block on the player's head: the block stays on, at most 0.05 tiles from where it landed, tilting by less than 0.1 radians.
  - The probes `player`, `landing`, `ride-robot`, `ride-platform`, `push`, `run-off` and `phase` print what they did before.
  - `wobble`: the block stays flat on the player's head through the run and the stop.
  - Creep, to be looked into: after the stop, the player and the block don't come to rest. The player moves at 0.003 tiles per second and the block at 0.006, steadily, until the probe ends 85 ticks later, so the block is creeping forward over the head, 0.003 tiles in that time. Without the hold, a player that stops comes to rest. The creep is not seen when the player stands idle with the block from the start. It is unknown whether it lasts; perhaps the solver doesn't converge with the angular motor in the chain.
  - `offset-landing`: the block, landing with its center 0.1 tiles past the head's edge, no longer tips off. The hold catches it tilted by 0.15 radians, and it hangs there over the edge, held, creeping outward at 0.008 tiles per second. A hand would do that; it may look glued. Whether a hold should let go of a body whose center is past the edge is open.

## 5. The grip, after playing with it

Neil played with 4.11 on 2026-10-20, and committed it. He expects that something a little hacky may be needed here: grip is complicated.

- [x] 5.1 A held block keeps whatever angle it was caught at, which looks weird even when expected.

  Decision (Neil): (d), the steadying motor at the center, with the leveling torque below. It was tried first with the torque code kept and `PlayerCarryHold` at 0.

  - (a) Level it. The angular motor's target becomes a spin that turns the block towards the nearest angle at which a face is level, a multiple of a quarter turn, in proportion to how far off it is, with the torque limit as now. It is like a hand straightening what it holds. A block caught half off the head is then held level, still over the edge.
  - (b) Let it settle first. The hold switches on only once the block rests flat on the head, within some small angle, or with all of its bottom face's contacts. A block caught tilted then falls flat under its weight, or tips off if its center is past the edge, and only then is held.
  - (c) Both: settle first, and level whatever is left of the angle while held.

  Claude's first leaning: (b). It is the least that a hand does. It lets a block that is mostly off the head fall off, which answers the "glued" look of 4.12. It needs no target of our own, whereas (a) would add a spring-like controller to tune.

  - (d), Neil's: steady the block with a force at its center instead of a torque, like a hand held up behind the head while running. The block is then pushed along with the walker at its center, where its inertia acts, so friction at its base has little left to do and doesn't tip it, and the block settles under its own weight. The walker takes the push back. The force's size is the block's mass times the walker's acceleration over the last step, so a tick late, clamped to the most that the hand pushes with. Neil's first thought was a force proportional to the drive, which would act in the same tick, but leaves out braking and anything else that changes the walker's speed.
  - (e) (d) with a weak torque as well, once the block has settled, or always.

  Where the torque acts (Neil: a real pair of hands wouldn't hold at the point of contact): nowhere in particular. The joint's angular motor applies a pure torque, equal and opposite to the two bodies. A pure torque turns a body the same wherever it is applied; the joint's place matters only to its linear motor. What makes the hold odd is what it aims at: no spin relative to the walker, so it keeps whatever angle the block was caught at, and it acts as long as any corner touches. What makes the hold necessary is that friction at the base is the only thing that accelerates the block, and a push at the base tips it. A hand would push higher, near the center, which is (d).

  Where the steadying force acts (Neil: a central one would be very steadying, but a little unrealistic): at the center. A hand flat on the block's back face, at mid-height, pushes through its center. A hand lower leaves some of the tipping, and a hand higher tips the block the other way. So the center is both the steadiest and plausible, as long as the force is clamped to what a hand could manage.

  Claude's revised leaning: (d) without a torque, first. It removes the cause rather than correcting the effect, lets a block settle and tip off as a real one would, and is one force with one limit to tune. Add a weak torque, (e), only if blocks still tip when they shouldn't, for example on the tick that (d) is late for.

- [x] 5.2 The hold's torque.

  Decision (Neil): it is fixed, not a multiple of the load, so that the player has a harder time steadying heavy things. It is tuned for what the player usually carries, probably blocks. Its name may say "torque": the playtester loves physics. The feature becomes `PlayerCarryTorque`, a torque, with a default that holds a block of mass 2 through a reversal: about 2.3 times its load, 130.

- [ ] 5.3 Blocks are hard to drop now.

  Neil put this off (2026-10-20), to be an open question: he will talk about it with the playtester once they have some experience of the game as it is, and of making puzzles.

  Before the grip, a block slid or tipped off when the player stopped or turned; now nothing makes it leave.

  - (a) The grip's limits are the way to drop. Tune `PlayerCarryFriction` and the torque so that the grip holds through a stop but not through a hard reversal. Stopping decelerates at about 4 g and reversing at about 5.6 g with a block of mass 2, so a coefficient between the two, about 4.5, and a torque between the two, would make turning round sharply flick the block off. It needs no new input, and it is a physical gesture. But heavier blocks would come off differently, and it is tuning that playtesting may break.
  - (b) An input that lets go, for example down while on the ground. Down is the look input when nothing else is held (`PlayerInput.CanLook`), so it would need a rule, such as down with a direction, or down while carrying looks only after a hold.
  - (c) Jumping lets go. The grip switches off while the player rises, so the block is left in the air and lands behind, or on the head again. It is simple, but carrying a block up a ledge would then be impossible, which puzzles may want.
  - (d) Phase is the way to let go of a carried block, once the player has it (3.1). Before then, something else is needed.

  Claude's leaning: (a) to try first, since it needs no new input and is the kind of physical rule that the rest of carrying follows; (b) if it proves too fussy.

- [x] 5.4 The creep of 4.12 is gone with the steadying motor.

  Checked on 2026-10-20 with `--probe=carry-checks`: after a run and a stop, the block, left tilted by 0.15 radians, turns flat within a second, moving 0.1 tiles over the head as it does, and then for 9 seconds neither it nor the player moves at all.

  A force was tried on 2026-10-20, with `PlayerCarryHold` at 0 and `PlayerCarrySteadying` at 320, and was not yet working: a force computed from accelerations measured over the last tick feeds back on itself.

  - First try, the carrier's own acceleration times the stack's mass: unstable. With a block of mass 2 on the idle player, the measured acceleration flips sign and grows by about 2.75 times each tick (0.5, -1.3, 3.6, -10, 27.5, -76 tiles per second squared) until the block is rocking hard. The cause is that the push back on the carrier is in the next tick's measurement, so the loop's gain is about the stack's mass over the carrier's.
  - Second try, with the last push back added back to the measurement (the shared acceleration over both masses): stable at rest and in `wobble`. In its `wobble`, the block, flat through the run, tips forward to 0.37 radians on the stop, the tick that the push is late for, then rocks back and settles flat, with no creep. But a landing's catch, also a force between the two, is in the measurement too: on the running player it set off an oscillation that tipped the block off.
  - Third try, with the pair's center-of-mass acceleration, which no force between the two can change: better, but the player's and the block's speeds still alternate from tick to tick, by about 1 tile per second, for some twenty ticks after a landing, and the block rocks by up to 0.13 radians. The block doesn't come off in the run; the test fails later. Probably the player's own drive, which fades with its speed, closes another loop.

  Claude's proposal: let the engine solve it, with a second joint, anchored at the rider's center to the same support, with a linear motor along X, a target of no speed relative to the carrier, and the steadying as its limit. The engine then solves it in the same tick, together with the contacts and the friction, so nothing is a tick late and nothing feeds back. Its lifetime is the entity's, like the grip's. Its weakness is the pendulum of 4.3: at the center, it resists a block tipping off an edge, so it needs a rule for when the hand lets go, such as only while the rider's center is over the carrier. Neil's weak torque would then be for what is left, on sudden starts and stops.

  Decision (Neil): the motor. Neil, playing the force of the third try, oscillations and all, found that the block settles plausibly, stays on when he stops driving, and falls off when he reverses, which by itself could answer 5.3.

  The rider owns the second joint, in `Entity`, like the grip, so that each entity has one, whatever carries it. 1.1 (c) rejected a joint per rider on the walker. The walker only says how hard it steadies, as now.

  As built:

  - `Entity` has a second free joint, anchored at its center to what it stands on whenever that changes. The joint's X motor targets no speed relative to what the entity stands on, with `CarrySteadying` as its limit. The motor is on only while the entity's center is within the carrier's half-width of the carrier's center.
  - The grip's angular motor stays, with a fixed limit (5.2): `CarryTorque`, which is the player's `PlayerCarryTorque`, 0 by default, so off.
  - The force-based tries are gone.

  Results, 2026-10-20:

  - 105 of 105 tests pass, the carrying test's stop and reversal included, with the block tilting by under 0.1 radians.
  - The probes `player`, `landing`, `ride-robot`, `ride-platform`, `push`, `run-off` and `phase` print what they did before.
  - `wobble`: the block stays flat, within 0.002 tiles of the player's center, through the start, the run and a stop from 7.5 tiles per second in four ticks, and then both are at rest: no creep, no rocking.
  - `offset-landing`: landing with its center 0.1 tiles past the head's edge, the block isn't steadied, tips off over about 20 ticks, and comes to rest on its side on the floor, as before the hold.
  - `carry`: the block stays on the running player, as it did.

  Lost, for 5.3: with the force, the block fell off when Neil reversed; the motor holds it through a reversal, at a limit of 320 against about 315 needed. A lower limit would make reversing a way to drop again.

  Lost, found by Neil (2026-10-20): settling. With the steadying at 320, a block put tilted on the head never seems to turn. At 25, running and stopping tips it, and it stays tipped. Under 20 it settles, but isn't held on. The cause is that a tilted block settles by turning about the corner it rests on, which carries its center sideways, and the motor at the center holds the center's speed to the carrier's. `--probe=tilted` (new, a case of the wobble probe): a block put just above the idle player's head, tilted by 0.1 radians, settles at a steady 0.08 radians per second, flat only after about 45 ticks, while the player and the block creep at 0.02 and 0.05 tiles per second.

  A fix was tried by Claude: Neil's weak torque with a target. While the hand steadies the block, it also turns it towards level (the nearest quarter turn from the carrier's angle) with the steadying joint's angular motor. The motor has a target spin of `LevelingRate`, 10 per second, times the tilt, and `PlayerCarryTorque`, now 50, as its limit. Godot's angular target turned out to have the opposite sign from the one first tried. The engine solves the turn with the steadying, so the block turns about its center, which the steadying doesn't resist.

  Results of the fix:

  - `tilted`: the block goes from 0.1 radians to 0.013 in 19 ticks and is flat by 40, then stays flat through a run and a stop.
  - `wobble`: exactly flat throughout.
  - `offset-landing`: the block tips off as before, since the hand doesn't reach past the head's edge.
  - The walker probes print what they did.
  - 105 of 105 tests pass.
  - Not yet tried: lower steadying, as Neil did at 25, with the torque.

  Tuned by Neil, playing: it takes little torque and force to keep a block in place in ordinary motion. With little, the player can drop the block by reversing or by running into a low wall, 1 tile high, but not by stopping. `PlayerCarrySteadying` 30, `PlayerCarryTorque` 20. The carrying test now checks that the block stays on through a stop and settles flat.

  Seen in the test, not yet answered: reversing from 6 tiles per second, the block tips to 0.55 radians and stays tipped, held, while the player runs the other way. Friction at the contact holds to the head the corner that the block rests on, and the steadying holds the block's center. Turning about the center moves that corner, which friction resists with a lever of about 337 × 0.5 against the torque's 20. Three motors together lock the block's rotation. Perhaps, while the hand steadies the block, friction at its base drops to the block's own coefficient, or is off apart from a landing's catch, since the hand is what carries the block then.

## 6. Closing

- [x] 6.1 Who supplies a walker's ground friction and its carrying values? (Put off in 1.4.)

  Decision (Neil): the body, not the controller. He can't imagine wanting to vary them: they are the kind of tuning that is adjusted rarely, because maps built around them set them in stone. `BodyTuning` gets them, and its presets read the right features for the body.

  As built:

  - `BodyTuning` has `GroundFriction`, `CarryFriction`, `CarrySteadying` and `CarryTorque`. Each is a function of the features, so that it is read from the features in effect when used, as features must be (016 §3.1).
  - The player's preset reads all four from its features, and the robot's preset reads its ground friction and carrying friction.
  - The controllers and their interface no longer have these values.
  - Every probe prints what it did before.

- [x] 6.2 Left as it is: `LevelingRate`, a constant in `Entity` (Neil).

- [ ] 6.3 These are to be open questions in the design docs, as they stand (Neil):

  - dropping (5.3);
  - a block left tipped after a reversal at speed (5.1);
  - the tuning of `RobotCarryFriction`, for puzzles;
  - what a motor costs (3.4).

- [x] 6.4 Loaded walkers gripping harder (3.1).

  Neil asks how hard it would be to try scaling the drive with the load.

  Decision (Neil): keep it, scaled by the load.

  Claude tried it (2026-10-20, uncommitted, marked TRIAL in both controllers). It is one line in each, multiplying the ground drive by the load over the walker's weight.

  - Unloaded, every probe prints what it did.
  - Carrying a block of mass 2, the player reaches 10 tiles per second in 20 ticks, against 5.4 without the trial, so carrying no longer slows its start: it is about as fast as unloaded.
  - Stopping from that speed leaves the block tipped by 0.56 radians, as in 5.1's note on reversals, righting slowly.
  - A robot carrying the player patrols at 2.73 tiles per second, against 2.5 (its top speed is 3), and pushes back a little harder on a player sprinting off it.

  Claude said that physically, the drive is the walker's legs, whose force doesn't grow with load; grip does grow, and friction already scales with it. So scaling the drive removes the cost of carrying that 3.1 leaned towards keeping.

  Neil, playing it, found that the player isn't slowed down as much, and that running through a tunnel 2 tiles high now knocks the block off. He re-tuned the carrying limits for it: `PlayerCarrySteadying` 35, `PlayerCarryTorque` 25. The walk animation is wrong at the very low speed that the block leaves the player at there; this is to be fixed later.

- [x] 6.5 Jump buffering, merged from `main` after the record closed, met the landing's catch (2.1 (e)).

  A buffered jump goes off on the tick after a landing, which is the catch's tick, so a player that had let go of the direction stopped dead and jumped straight up. In `--probe=buffered-landing`, which is new, the speed went from 5.4 tiles per second to 0. Holding the run, nothing was lost, since the drive takes the friction off.

  Decision (Neil): on the tick a walker jumps, its friction is all taken off, whichever way it drives, so a jump leaves with the walker's speed. Landings stay sticky otherwise.

  As built in the player's controller: the speed goes from 6.79 tiles per second in the air to 6.70 on the jump's tick. On the next tick the idle player still brakes once with ordinary friction, by 1.9, since the engine still reports a floor contact on the tick after a jump (PR #53). `main` did the same for every idle jump.
