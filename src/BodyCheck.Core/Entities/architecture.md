# Entities

Relevant decision records:
- [005: Jolt's joint motors for traction](../../../docs/decision-records/005-jolt-motors-for-traction.md)
- [006: Models, their base point, and animation](../../../docs/decision-records/006-models-and-animation.md)
- [015: The phase ability](../../../docs/decision-records/015-phase.md)
- [019: Carrying blocks on walkers](../../../docs/decision-records/019-carrying-blocks.md)
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [027: Engine friction for walkers and carrying](../../../docs/decision-records/027-engine-friction.md)
- [029: Tunable bodies](../../../docs/decision-records/029-tunable-bodies.md)
- [032: Player-only situational friction](../../../docs/decision-records/032-player-only-situational-friction.md)
- [034: A controller is built with its entity](../../../docs/decision-records/034-controller-built-with-its-entity.md)
- [035: One shape for actions](../../../docs/decision-records/035-one-shape-for-actions.md)
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [046: Actions as async methods](../../../docs/decision-records/046-async-actions.md)
- [047: `Once`, and routing actions](../../../docs/decision-records/047-once-and-routing.md)
- [049: Doors and their stops](../../../docs/decision-records/049-doors-and-stops.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)
- [080: Hazard respawns and save points](../../../docs/decision-records/080-hazard-respawns-and-save-points.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [100: Sleeping robots](../../../docs/decision-records/100-sleeping-robots.md)
- [102: Restoring the game state in `Ready`](../../../docs/decision-records/102-restoring-in-ready.md)
- [108: Entities that take part in a cutscene](../../../docs/decision-records/108-cutscene-participants.md)

## What it is

This directory covers the things in a room that have a body. Each body is the engine's own rigid body, and the directory covers its shape, mass and contacts. It also covers how a body grips what it stands on and what it carries, through the engine's friction and joint motors.

The directory defines what a body's controller is, but no particular controller. It also names the cues that an entity raises, so that presentation, such as a sound, can react to them.

## What it is not for

- Behaviour, meaning what the player's input or an NPC makes a body do.
- Where entities start in a room.
- Which entities a room has.
- Saving and loading.
- The game's state itself, which the game owns.

## Bodies

An `Entity` is one thing in a room that has a body, such as the player, a robot, a platform or a block. An `Entity` is itself the engine's `RigidBody3D`, so whatever the engine reports about bodies is a report about entities.

An entity receives an `Id`, which should be unique within its world, and optionally a visual to show it. For most entities the `Id` is the id in its configuration, and a controller uses it to find its entity's state (`063 §1.3`). The player and the player's block get `Constants.PlayerId` and `Constants.PlayerBlockId` (`065 §1.3`).

An entity's body values are contained in a `BodyTuning`. A `BodyTuning` contains the body's physics layer and mask, how the body grips what it stands on and what it carries, whether the player can phase through the body, and whether the body is locked on X. A door is locked on X so that nothing pushes it sideways (`043 §6.3`).

The `BodyTuning` presets read mass, engine friction, ground friction, carry steadying and carry torque from features (`019 §6.1`, `029 §1.1`, `035 §3.1`). They do so through functions of no arguments that read `Features.Current`, so each value is read when it is used, the same way an action's tuning is read. The layer, mask, phasing flag and X lock are plain values.

The engine stores a body's mass. So when the features change, the world writes each entity's mass into the engine before any entity steps (`029 §2.1`, `§2.5`).

An entity's origin is the centre of its body, and its collision box is centred on that origin (`006 §2.1`).

The visual's origin sits at the tuning's `Anchor`, so the entity offsets the visual to put it there. The default anchor is the bottom centre, which lowers the visual by half the body's height (`006 §2.1`). Platforms and vertical doors anchor at the centre.

Subclasses are kinds of body. Each one adds to what can move it or what it shows:

- `WalkerEntity`: its controller drives it with `ApplyTraction` (`005 §3.8`, `032 §3.1`, `§3.3`). It also has a `WakeState` for its animation, which its controller sets.
- `PlayerEntity`: a `WalkerEntity` whose controller can make it slip with `SlipAfterEntitySteps`, and whose friction changes with what it touches and does (`005 §3.8`, `032 §3.1`, `§3.3`).
- `RobotEntity`: a `WalkerEntity` with a laser, described below.
- `SwitchEntity`: adds a value, which its controller sets, for its animation: whether it is on. Lampflies and background props are `SwitchEntity` objects.
- `StrainingEntity`: a `SwitchEntity` that also shows how hard it is working, for its face. Its controller sets both values. Platforms and vertical doors are `StrainingEntity` objects.
- A block is a plain `Entity` object, with no subclass.

## Motors and friction

An entity owns its motors, so they live exactly as long as the entity. Each motor is a joint to what the entity stands on. `Joints` makes these joints and anchors them. Every entity has the steadying motor, which its carrier uses to hold it. A walker also has the grip motor, which it uses for its traction.

An entity anchors a motor's joint again when it next uses the motor, if what it stands on has changed. A walker's grip is also anchored again when the ground contact drifts vertically.

Each tick, an entity first switches its motors off, then applies its carrier's steadying. Both happen before its controller runs.

An entity's friction is the engine's friction, with the coefficient from its tuning. It writes that coefficient into the engine when the features change. Only the player sets its own friction, after it steps (`019 §1.2`, `§5.1`, `027`, `032 §3.1`). For more, see [movement.md](../../../docs/designs/movement.md#ground-contact-friction-and-traction).

## Removal

When the world removes an entity, every other entity drops its references to it, through `EntityRemoved`, so that no entity acts on a freed entity (`056 §3.5`). An entity drops the removed one wherever it referred to it at the engine's last step: as its support, as a body above it, or as the anchor of a motor.

An entity that remembered the removed one as its support, as a body above it, or as the anchor of a motor is woken (`056 §3.5`). Waking lets its next step find what it touches now. The one exception is a walker that remembered the removed one only as its grip's anchor, which it drops without being woken.

A controller can remove an entity with `IWorldView.RemoveEntity`. `Entity.IsLive()` says whether an entity is still in its world. It returns false from the moment removal is requested, so check it before using a body the world may have removed (`056 §3.5`).

## Moving and querying

An entity can move through other entities, but not through tiles, immediately (`015 §4.1`, `§5.20`, `§5.21`). It can also move straight to a place that has been found clear of tiles.

Entities query the world through methods that answer as of the engine's last step (`015 §4.1`, `§5.20`, `§5.21`):

- `Overlapping` finds the colliders that overlap a sphere.
- `RoomToMove` finds how far a box can move before it meets colliders.

Every entity can also cast a ray with `Entity.CastRay`, so that any kind of body can aim a laser (`035 §6.1`).

Each entity creates the objects that its queries use when it first needs them, and reuses them, so that a query leaves no garbage for a finalizer (`076 §2.1`).

## Controllers

Any entity may have a controller, but a block has none. A controller moves its entity with forces, impulses, a walker's traction, and actions it defers, such as moving the body to a new place (`005 §3.6`, `034 §1.3`).

The vertical door's controller also freezes and unfreezes its entity, and moves it directly when restoring its state. The player's controller freezes the player for a time after a load or a hazard, with a `FreezeAction`. It freezes the player as a kinematic body, not a static one as a door does, so that the player keeps its contacts with the tiles (`080 §3.9`).

The player and the NPCs use the same interface, `IController<TEntity>`. A controller is built with its entity, typed as the kind of body it needs, so giving a controller the wrong kind of body doesn't compile. A controller controls only the entity it was built with, and setting `Entity.Controller` to a controller built for another entity throws (`034 §1.1`, `§1.4`).

`TEntity` is the body type of the controller's `Entity` property. The interface is covariant in `TEntity`, so `Entity.Controller`, typed `IController<Entity>`, accepts any kind of controller (`034 §1.6`). The interface refers only to the `Entity` type, so entities depend on no controller (`034 §1.5`). [How a tick runs](../architecture.md#how-a-tick-runs) describes the interface's `Apply` and `ApplyPaused`, `IDefer`, and the pause request.

### Controller lifecycle

`IController.Ready` is a default member that does nothing. The simulation calls it once the world is built and in the scene tree, or at once for an entity added to a world in the tree, and always before the controller runs or an animation tree advances (`102 §1.1`). It receives the `IWorldView`, which the simulation implements (`050 §2.3`). So a controller never sees a partly built world, and needn't know the order in which the world is built.

`IWorldView` is the part of the world that a controller reads and changes beyond its own entity. It gives the player, the player's block and the game's mode, and each controller decides what a mode means for it. It also says whether an entity takes part in the current cutscene, with `IsCutsceneParticipant`, and each controller decides what that means too (`108 §1.1`). A controller stores the world view and reads from it each time it needs something, rather than reading once and keeping the result. That lets an action that waits across ticks see current values. `IWorldView` grows when a controller needs more from it (`050 §2.3`).

A controller also uses `Ready` to make its entity match the game state, such as a door that was opened before the world was rebuilt. The game state outlives the world, and a rebuilt world starts from its data, so the saved state is put back rather than replayed (`065 §2.3`).

### Game mode changes

`IController.GameModeChanged(from, to)` is a default member that does nothing. The world calls it during the tick, before the controllers step, when the game mode differs from the mode in which the world last stepped its controllers, whether that step was played or paused. Going to the menu or the map and back counts as no change, because no controller runs in between (`050 §4.3`).

It is called for every change, including a phase's slowdown and pause, so a controller must test for the modes it cares about. A controller uses it to change state that would mean something different in the new mode, such as remembered input. It is not an event, because an event would change a controller's state outside the tick (`050 §4.3`).

### The game's state

`IWorldView.GameState` is an `IGameState`, which is Core's view of the state that the game owns. It contains only what the rules read or change (`063 §1.1`, `§1.2`). Examples are the player's abilities, which the player's controller checks, each door's `LastAction` and `IsOn`, the `IsOn` of each lampfly and background prop, and the `RobotDisposition` of the facility, which every robot's controller reads (`100 §1.1`). A door's controller sets `LastAction` when it starts opening or closing, and it toggles based on `LastAction`. It sets `IsOn` when an action turns the door on or off, or when the player comes near a door that turns on by proximity (`099 §3.1`).

The game populates the state before the world is built, so Core only looks up an entity's state by id, with `GetEntity` as the state type for its kind, such as `IDoorState` or `ISwitchState`, and never creates one (`063 §1.4`, `§1.9`). A controller reads the game state when it needs it, as it does with the world.

Each piece of state that Core writes has one writer: the controller or runner of its entity, which sets it through Core's view. A door's controller writes its `LastAction` and `IsOn`, the controller of a lampfly or a background prop writes its `IsOn`, and the runner of a trigger or `Once` writes its switch. `IDoorState` extends `ISwitchState`, so a door's `IsOn` is a switch. Core's view only reads the player's abilities and the facility's state. The game's view reads a door's and a switch's state only, but it can set the player's abilities and the facility's state (`063 §1.6`).

### Actions

`IActionTarget` is something that a route can run an action on. It has one method for each `TriggerAction`, such as `Close`. Each method receives the `ITick` of whatever is running it, and returns a `TickTask` that finishes when the action finishes. Each method is a default member that throws, so a target implements only the actions it responds to (`047 §2.2`). Targets often implement them as `async` methods.

A controller runs its action on the `ITick` it receives, scoped to its entity being live (`056 §3.4`). A controller is meaningless without its entity, so removing the entity cancels the action. Actions routed to an entity with a body go to its controller, because behaviour belongs to controllers, so `IController` extends `IActionTarget` (`043 §2.1`, `§3.2`). The world checks every route when it is built, so no target is asked for an action it doesn't respond to.

## The robot's laser

`RobotEntity.Laser` contains the laser's state for each tick: the stage in the firing timeline, the progress through that stage, where the beam starts and ends, and the entity it hits, if any. The robot's controller sets it, the robot's scene uses it to draw the laser, and the world reads it to apply the laser's damage.

The beam starts at `RobotEntity.LaserOrigin`. The robot reads that origin from its visual only once, similar to how `Entity` finds its `AnimationTree`. The origin is the position of a node named `LaserOrigin` in the model's rest pose, with any bone it is attached to also at rest. It is stored as a height and a distance forward in the direction the robot faces. Because it is read at rest, animation never moves the origin (`035 §6.1`).

## Cues

`EntityCue` is an enum declared alongside `Entity` (`021 §1.3`). It names the things that can happen to an entity. A controller raises a cue by calling `RaiseCue`. `RaiseCue` passes the cue to each `ICuePresenter` in the entity's visual, then raises the entity's `CueRaised` event for listeners outside the visual.

The entity finds its presenters once, when it is created, as it finds its `AnimationTree`. The entity owns its visual, so its presenters receive cues exactly as long as they exist, with no subscription to manage. The search includes nodes with no owner, so that it finds presenters that code adds to a visual.

## Naming for timing

Entity methods follow [the naming convention for timing](../../../docs/designs/architecture.md#conventions). Examples are `Entity.SetFrictionAfterEntitySteps`, `PlayerEntity.SlipAfterEntitySteps` and `Entity.SetGravityScaleAfterPhysicsStep`. An entity's `_Process` changes only what is drawn or heard.
