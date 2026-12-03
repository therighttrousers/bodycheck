# 035: One shape for actions

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event, on 2026-10-29, was issue #107, which moves state and logic out of controllers into action classes that other controllers can use. First are the robot's laser, which turrets will need, and the player's jump, so that other things can jump by the same rules.

Two shapes of action exist already: `RunAction`, a static function with no state, and `PhaseAction`, an object that exists only while a phase is aimed. The laser and the jump would add a third shape: state that lasts as long as the entity, such as timers and cooldowns. Neil: reduce the number of shapes first, starting with phasing.

Goals:
- Every action has the same shape, so that any controller can use one by building it and wiring it up.
- What an action does to the others stays visible in each controller, such as which one takes precedence on a tick and which timers one clears.

## 1. The shape

- [x] 1.1 An action is an object built with the entity it acts on, as the kind of body it needs, and with the fixed things it works with, such as the player's block. It lives as long as the entity's controller and keeps its own state. A controller builds the actions it uses, and calls each one on every tick it applies.

  Decision (Neil): yes, for every action, even one with no state, such as running, so that all are alike.
- [x] 1.2 An action receives intent, not input. Intent is what the controller wants, such as whether phase is held and the direction. An action never receives a `PlayerInput`, which an NPC has none of. Reading input, such as the stick's dead zone, stays in the player's controller.

  Decision (Neil): yes.
- [x] 1.3 There is no interface common to every action (Claude), because each action receives a different intent, so an interface would be empty or the lowest common signature. The shape is a convention.

  Decision (Neil): agreed.
- [x] 1.4 Rejected options (Claude, Neil agreeing):
  - A framework of actions, which a controller runs as a list with priorities or arbitration, as in behaviour trees or subsumption. The interactions are few and particular to each controller, and a framework would hide them.
  - Actions owned by the entity. Actions are behaviour, and the entities subsystem doesn't depend on behaviour (`034 §1.5`).

## 2. How actions interact

- [x] 2.1 Interactions are each controller's (Neil): the controller decides which action takes precedence on a tick, and what an action's outcome does to the others' timers. An action returns enough for the controller to do that, and exposes as little of itself as it can.

  Decision (Neil), as in these points (Claude):
  - An action returns an outcome, which is an enum where a bool would hide a case. Phasing has such an outcome: a cancel lets running and jumping apply that tick, whereas a phase doesn't, but both a cancel and a phase end the jump.
  - An action that another action's outcome changes offers a verb for the change, such as ending a jump, instead of offering its timers. The rule stays the controller's, and how the action carries it out stays the action's.
  - Exposing state to read, such as the phase being aimed, is fine.

## 3. Tuning

- [x] 3.1 Features are read when used. So an action can't keep features from when it was built (`016 §3.1`), and a shared action can't read one entity's features, such as the player's, itself.

  Options:
  - (a) The action is built with a function that picks its tuning (a record of the values it needs) out of the features, and calls that function with `Features.Current` on each tick. This was first built this way.
  - (b) The action is built with its tuning, a record whose values are functions, each of which reads its feature from `Features.Current` when called. It is like `BodyTuning`, so there is one convention for both. It reads only the values it uses, when it uses them. A test can change one value with `with`, without the features, as `BodyTuning.Player with { Drag = 0 }` does.

  Decision (Neil): (b), with functions of no arguments, because every call passes `Features.Current`, so a parameter would only suggest another source.

  Each kind of thing that uses an action has one tuning instance, such as `PhaseTuning.Player`. `BodyTuning`'s functions, which took the features, moved to no arguments in a change of their own, once the controllers were refactored. An action in progress, such as a phase being aimed, still goes on with the values it started with.

## 4. Phasing

- [x] 4.1 `PhaseAction` becomes `PhaseAim`, which is what exists while a phase is aimed, with the grab, the direction, and the phase itself. A new `PhaseAction` contains what lasts:
  - the cooldown;
  - how long the last direction held still counts;
  - choosing the target;
  - starting the aim;
  - the aim's release, which phases or cancels.

  The new `PhaseAction` raises the phase's cues.

  Decision (Neil): yes.

  The outcome of `PhaseAction` is idle, aiming, phased, or cancelled. `PhaseAim` is nested in `PhaseAction`, so that the logic of phasing is in one file (Neil).

## 5. Running

- [x] 5.1 `RunAction` becomes an object, built with its walker and a `RunTuning`. It has nothing to keep between ticks (§1.1). Its tuning has forces for the ground and for the air, and `Apply` receives whether to use the ground's forces. The player's controller says to use them for a moment after the player leaves the ground, as before. The robot's controller says to use them while the robot is on the ground. A robot's forces in the air are 0, which takes the place of the robot's controller not running the action in the air (Claude).

  Decision (Neil): yes, for running too.
- [x] 5.2 Neil asked whether the robot's `_move` should move into the action.

  Decision (Neil): no, for these reasons (Claude). Making `_move` pluggable, with something the action queries for where to go, would invert control for what a controller does just as well. `_move` is where the robot decides to go, from its stalls, its contacts, and overheating. It also sets the way the robot faces, what its stall detector measures, and `IsMoving`. That is intent, which an action receives and doesn't keep (§1.2). The player's intent is the same, without state: its stick on each tick.

## 6. The laser

- [x] 6.1 `LaserAction` contains the laser's timeline and what the entity sees. These are moved out of the robot's controller, so that turrets can fire a laser too (Neil, issue #107).

  Decision (Neil): extract it, as laid out here (Claude). `LaserAction` is built with a plain `Entity` and a `LaserTuning`, since a turret won't be a `RobotEntity`. On each tick it is given where the beam starts, the way the entity faces, and its target. It returns the `Laser`, which the robot's controller puts on the robot. It doesn't write on the entity. It exposes the laser's stage and what it sees, which the robot's movement reads. Nothing else changes its timers.
- [ ] 6.2 The footing rule: an entity that can move doesn't start aiming in the air, and gives up when off the ground too long (characters.md). A turret can't move, so the rule shouldn't hold for it. This is left until there is a turret. The likely answer is a value in `LaserTuning` that turns the rule off (Claude).
- [x] 6.3 The laser's place in its timeline was its phase, `LaserPhase`. That name clashes with the player's phasing, now that the robot's controller reads the laser's phase beside code about phasing.

  Decision (Neil): the laser's place in its timeline is its stage: `LaserStage`, and `Laser.Stage`.

  Claude weighed other names and found nothing better:
  - state (too general: it sounds like all of the laser's data);
  - step (a tick's word);
  - mode (something switched, not a sequence);
  - beat (unclear without explaining).

## 7. Jumping

- [x] 7.1 `JumpAction` contains the jump: the impulse relative to how the ground last moved, the thrust while jump is held, ending the thrust at a ceiling, and the `Jumped` cue. It has a `JumpTuning`.

  Decision (Neil): extract it, as laid out here (Claude). When to jump is the controller's, so the action receives whether the entity jumps on the tick. The player's coyote time and buffered press stay in the player's controller, because they are leniency for the player's fingers, on real time. Coyote time also picks the run's forces and the animation's `IsGrounded`. An NPC would just say when to jump. A jump uses up the coyote time and the buffered press, which the controller clears on the tick it jumps. A phase ends the jump through its verb, `Interrupt` (§2.1).

  The action exposes how much thrust time is left after the tick, and whether any is (Neil: whether any is gets computed from the time left, for one source). The controller reads this to keep a jump from beginning during another jump's thrust, the animation's `IsJumping` reads it, and so does the take-off point for telemetry. They read it after it counts down, whereas they read it before the countdown previously. So `IsJumping` ends a tick sooner.

  Jump heights are the same as on `main` to five decimals, for taps and holds of 1, 2, 5, and 600 ticks. There are two small differences, neither seen in play:
  - The overlay's thrust time shows what is left after the tick, which is one tick's worth less than before.
  - While a phase is aimed the action isn't run, so the thrust time doesn't count down, whereas before it did count down, slowly, as the game slowed. The release ends the thrust either way.
- [x] 7.2 Decision (Neil): remove the player's leniency telemetry, `CoyoteTime`, `ThrustTime`, and `JumpBufferTime`, and the overlay's line for them. Nobody read them, since they go by too fast to see.

  Besides the check that a jump can't begin during another's thrust, the thrust time was exposed only for its metric. `Thrusting` answers that check. So the thrust time is private, and the action exposes only `Thrusting` and `Interrupt`. This supersedes the part of `008 §1.3` that has the controller report coyote and thrust time.

## 8. Spawning

- [x] 8.1 `SpawnAction` contains spawning the player's block: the cooldown, finding where the block fits under the entity and how far the entity rises onto it, and the moves. It has a `SpawnTuning`, and is built with the block, one of the fixed things an action works with (§1.1). The controller says when the entity spawns, from a press of spawn, which is input.

  Decision (Neil): extract it.

  Nothing reads an outcome, so `Apply` returns none. As for the jump (§7.1), there is a small difference: while a phase is aimed, and on the tick the phase is made, the action isn't run, so its cooldown doesn't count down, whereas before it did.

## 9. Corner correction

- [x] 9.1 The static functions of `CornerCorrection` become `CornerCorrectionAction`, which is built with its entity and a `CornerCorrectionTuning`. It is an action because it acts (Neil, §10.3). Trying the upward nudge first, and the forward nudge only if there was no upward one, is the action's own rule, so it moves into the action. `Apply` receives the predicted velocity. Predicting the velocity stays the controller's, since the controller knows what it applied this tick. Nothing reads an outcome, so `Apply` returns none (Claude).

  Decision (Neil): extract it.

## 10. Later

- [x] 10.1 Patrolling as an action (Neil), since many robot-like things might patrol (Neil). It is to be taken up at the end of these refactorings. Patrolling would decide intent, such as the robot's `_move` (§5.2), rather than act on the body, so it may be a different kind of thing from the actions so far. Neil agrees it is more like a behaviour, and suggests conventions for defining behaviours that are often used.

  Decision (Neil): a behaviour, `PatrolBehaviour`, shaped like an action (§1.1). It is built with its walker and a `PatrolTuning`, and is called on each tick. Its `Apply` receives whether it patrols on the tick and the way the walker faces, and returns a `PatrolIntent` (where to go and which way to face) for the controller to act on. The name uses British spelling, as elsewhere in the repo (Neil: for fun).

  `PatrolBehaviour` owns the stall and overheat detectors. It also owns where the robot goes (`_move`), which moves out of the controller: §5.2 kept `_move` out of the run action, as intent, and deciding intent is what a behaviour does. The rules of patrolling move with it:
  - only on tiles, looking both ways off them;
  - turning round when stalled;
  - resting when overheated.

  Facing stays the controller's, since tracking a seen target sets it too. Standing still for something else is the behaviour's intent `patrols` being false (Claude), not a verb, because the behaviour must still cool down on every tick, so it is called on every tick.

  Tracking a seen target is not a behaviour yet (Neil): once patrolling is in, tracking is to be extracted in its own commit, and kept if it reads better. Turrets won't track: they always face the camera, unmoving. Extracting tracking was tried after patrolling (Claude), and discarded (Neil). The rule that matters, not turning once the beam has locked, is the laser's, so that rule stays in the controller. The controller then had to pass no target to mean 'don't turn'. Also, the behaviour had no state or tuning to own, only a sign. A tracking behaviour would be worth having if tracking gained state, such as turning at a limited rate or losing interest after a while.
- [ ] 10.2 How to swap abilities (Neil), such as between robots that shoot a laser, shoot missiles, or don't shoot at all. To be discussed. Neil: one way is a wrapper action that contains the laser and the rocket actions, and a way to have neither (for benign robots), swappable on the fly by a state variable that game progression sets.

  Decision (Neil): left until something needs it, because there are several ways to divide the logic and state, and which works best will depend on that need.
- [x] 10.3 A taxonomy of what controllers are made of (Neil, Claude). Neil proposed sorting by what each thing does with its entity:
  - it updates the entity (actions);
  - it only reads the entity (behaviours, such as patrolling);
  - it is independent of entities (such as `StallDetector` and `OverheatDetector`).

  Neil's sorting puts corner correction among the actions. Claude: the laser blurs that sorting, since `LaserAction` no longer writes on its entity, but it is plainly an action.

  Decision (Neil): sort by role in a controller's tick instead: sense, decide, and act. This explains the access rather than defining by the access.
  - Act: actions. They turn intent into effects, forces, impulses, moves, and cues, on the entity or anything else. They are phasing, running, jumping, spawning, the laser, and corner correction.
  - Decide: behaviours, such as patrolling, which decides where a robot goes and which way it faces. They turn what the entity senses into intent for actions. They don't act on the body, so they only read it. Conventions for behaviours are in §10.1.
  - Sense: detectors. They turn a stream of readings into a condition, such as stalled or overheated. They are given numbers, so they are independent of entities. Some sensing, such as what the laser sees and what a phase can reach, lives in actions. Such sensing moves out into something shared when a behaviour needs it too.

  The controller wires behaviours to actions, and settles precedence, as §2.1 has it.
- [x] 10.4 Detectors receive their tuning on each call. Giving detectors a tuning record when they are built, as actions have, would make the robot's controller as uniform as the player's (Claude). This is to be done with patrolling, which owns the robot's detectors (§10.1).

  Decision (Neil): a detector is built with a tuning record, `StallTuning` or `OverheatTuning`, like an action.

  The detectors' tuning records have no static instances (Claude, at Neil's question), because a detector belongs to whatever owns it, and the owner builds its tuning. `PatrolBehaviour` builds it from its own `PatrolTuning`, sharing its functions, and the platform's controller builds it from the platform's features. A static such as `StallTuning.Robot` would put which kind of entity uses a detector in the detector's file, and would also invite using it apart from its owner. An action's or behaviour's statics, such as `RunTuning.Robot`, are different: a controller uses one directly, as how that kind of entity runs.

  The heat each event (such as a stall) adds is `OverheatTuning.HeatPerEvent`, beside `CooldownRate` (Neil), because one heat addition comes with each event, whereas the other value is shed continuously.
