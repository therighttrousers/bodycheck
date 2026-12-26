# 102: Restoring the game state in `Ready`

Status: closed. What to build when lowest first isn't enough (2.2) went to the open questions of [Simulation's architecture doc](../../src/BodyCheck.Core/Simulation/architecture.md#open-questions).

## Context

The inciting event (2026-12-25) was issue #383. Controllers restored their entities from the game state in `RestoreGameState`, in the world's first tick. The world called `Ready` earlier, in its constructor. That caused two races:

- An entity's animation tree could advance before the first tick, and read values that weren't restored yet. So controllers also set those values in `Ready`, with comments explaining why.
- An entity that moved while restoring could miss another that had just moved. In `MurderHole`, a sleeping lampfly fell through the sleeping robot below it, to the floor.

Goals:

- Initialization that depends on the game state has one place, so that nobody duplicates it or chooses where to put it.
- The first frame shows every entity at rest.

## 1. When to restore

- [x] 1.1 Is there a good reason to wait for the first tick?

  `065 §5.1` gave the reason that `MoveAndCollide` needs the world in the engine's space. Claude tested it in a small Godot 4.8 project with Jolt. In the constructor, `MoveAndCollide` raises errors, finds nothing, and moves the body to the origin. In the world's `_Ready`, it works, before any step of the engine, whether the world is added at startup, in a frame or in a tick.

  Options:

  - (a) Restore in the first tick, and deactivate the animation trees until then.
  - (b) Restore in the world's `_Ready`, before any animation tree advances.

  Decision (Neil): (b), and `RestoreGameState` is merged into `Ready`. This supersedes the time in `065 §5.1`, and the reason in `081 §2.3` for restoring `IsOn` separately.

  Rationale (Claude): (a) isn't enough, because `AnimationStepper` calls `Advance`, which advances even an inactive tree. It would also show unanimated models until the first tick.

- [x] 1.2 A model could be drawn in a T-pose before the stepper first advanced its tree, and pausing then left the T-pose on the screen.

  Decision (Claude, agreed by Neil): the world advances each entity's tree by no time, once every controller is ready.

  Found while building (Claude): nothing has contacts then, so the player and the robots began to fade to their falling pose. They start with `IsGrounded` set to true.

## 2. In what order

- [x] 2.1 In what order are controllers readied?

  Neil's reasoning is that transforms cause most of the dependence on order, because entities interact mainly through the physics engine. Other things can wait for a tick, but transforms can't, because the first frame must show entities at rest. Most of these transforms drop something that is turned off.

  Options:

  - (a) By a priority for each kind of entity, or for each controller.
  - (b) By increasing Y.

  Decision (Neil): (b), until there is a reason for something more elaborate. Godot passes a new transform to the physics engine only later in the frame, so the world calls `ForceUpdateTransform` on each entity after readying it.

  Rationale (Claude): a falling box can be stopped only by something below it, so whatever could stop it is already in place. A closing door is a fall of limited length. A door that opens rises, and anything above it blocks it in any order, so no entity should start above such a door.

- [~] 2.2 What do we do when lowest first isn't enough?

  It fails where the game state decides where an entity ends up, and that isn't near where it starts. An example is a rotating entity with an arm that is lower than its pivot: a lampfly that starts between the two heights falls before the arm is in place. No order helps an entity with nothing to restore, such as a block that starts on something that moves away.

  Options:

  - (a) Two stages. In `Ready`, a controller places its entity where the game state says, and may request a drop. The world then does the drops, lowest first.
  - (b) Place entities in `Ready`, then run the physics forward, hidden from the player, until everything rests. Controllers get a step method of their own for it.

  Neil likes placing before falling, and suggested (b). It needs no order, it settles stacks and overlaps, and it gives entities contacts before the first tick. Its costs are that Godot 4.8 has no way to step 3D physics by hand, so the whole game loop would have to run faster; that every controller needs a third mode; that a fixed time may be too short; and that it can disturb what a level's maker placed.

  Leaning: (b) once something needs it, such as a block that starts on something that moves.
