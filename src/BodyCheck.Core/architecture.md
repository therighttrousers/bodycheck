# `BodyCheck.Core`

Relevant decision records:
- [002: `BodyCheck.Core` depends on GodotSharp](../../docs/decision-records/002-core-depends-on-godotsharp.md)
- [005: Jolt's joint motors for traction](../../docs/decision-records/005-jolt-motors-for-traction.md)
- [008: Telemetry, and a debug overlay drawn at the window's resolution](../../docs/decision-records/008-telemetry-and-overlay.md)
- [009: The first level loader](../../docs/decision-records/009-level-loader.md)
- [012: Subsystems in `BodyCheck.Core`](../../docs/decision-records/012-core-subsystems.md)
- [015: The phase ability](../../docs/decision-records/015-phase.md)
- [016: Features](../../docs/decision-records/016-features.md)
- [017: The playtesting and puzzle design workflow](../../docs/decision-records/017-playtesting-workflow.md)
- [018: Game time and real time](../../docs/decision-records/018-game-and-real-time.md)
- [021: Sound](../../docs/decision-records/021-sound.md)
- [022: Actions at the end of a tick](../../docs/decision-records/022-end-of-tick-actions.md)
- [025: Platforms that move along any line](../../docs/decision-records/025-platforms-on-any-line.md)
- [029: Tunable bodies](../../docs/decision-records/029-tunable-bodies.md)
- [030: Gameplay speed](../../docs/decision-records/030-gameplay-speed.md)
- [036: Telemetry keeps the values reported to it](../../docs/decision-records/036-telemetry-keeps-original-values.md)
- [043: Triggers, actions and scripts](../../docs/decision-records/043-triggers-and-scripts.md)
- [045: Control entities in the world](../../docs/decision-records/045-control-entities-in-the-world.md)
- [046: Actions as async methods](../../docs/decision-records/046-async-actions.md)
- [047: `Once`, and routing actions](../../docs/decision-records/047-once-and-routing.md)
- [048: Triggers set off by touch](../../docs/decision-records/048-touch.md)
- [049: Doors and their stops](../../docs/decision-records/049-doors-and-stops.md)
- [050: The cutscene mode](../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [052: The talking door](../../docs/decision-records/052-talking-door.md)
- [055: Unhandled task failures](../../docs/decision-records/055-unhandled-task-failures.md)
- [056: Scripts for entities](../../docs/decision-records/056-scripts-for-entities.md)
- [057: Tile kinds](../../docs/decision-records/057-tile-kinds.md)
- [061: Environments per room](../../docs/decision-records/061-room-environments.md)
- [064: Starting again at a respawn](../../docs/decision-records/064-starting-again-at-a-respawn.md)
- [068: What the map draws, and how it looks](../../docs/decision-records/068-map-rendering.md)
- [101: A second strip to play in](../../docs/decision-records/101-two-strips.md)
- [105: Creating entities while the game runs](../../docs/decision-records/105-creating-entities.md)

## What it is

`BodyCheck.Core` is a class library that contains the game's rules. Those rules cover entities, character controllers, tuning, the world, its rooms and the rooms' tiles.

Core defines node classes, so its rules need a running engine (`005 §3`).

Core references the GodotSharp assembly of the installed engine, so `scripts/dev-setup.ps1` must be run before Core is built (`002`).

Core also references Godot's source generators. Without them, the engine never calls the overrides of a node class. Core's classes have no `res://` path, so instances must be created in code, and they can't be attached to a scene in the editor.

## What it is not for

- Code that knows the Godot project's scenes or asset paths. That belongs to the game.
- Code that reads input devices. That also belongs to the game, which passes Core the player's input as `PlayerInput`.

## Its parts and how they relate

Core is divided into subsystems. Each subsystem is its own subdirectory and namespace (`012`). The repository's `AGENTS.md` gives the rules for adding code to subsystems. The parts are:

- [**`Entities`**](Entities/architecture.md) contains the things in the world that have a body and defines the interface for body controllers.
- [**`Controllers`**](Controllers/architecture.md) decides the actions of each entity on each tick.
- [**`WorldData`**](WorldData/architecture.md) contains the world and its rooms as plain data.
- [**`Levels`**](Levels/architecture.md) reads LDtk levels into world data.
- [**`Simulation`**](Simulation/architecture.md) defines nodes that simulate the world and step its entities each tick.
- [**`Tasks`**](Tasks/architecture.md) defines tasks that resume only on a tick, and a scheduler for them.
- [**`Scripts`**](Scripts/architecture.md) contains what runs the control entities, which route actions to their targets, and defines what a script is and sees, but not what a body does when an action reaches it or the scripts themselves.
- [**`Maths`**](Maths/architecture.md) contains standard mathematics, such as springs and ray casts through a grid, with each piece self-contained.

An arrow goes from a subsystem to a subsystem that it uses. The subsystems have no cycles. Any subsystem may use the root, and the root uses no subsystem, so the root sits at the bottom of every chain of uses. The arrows to the root are left out of the graph.

```mermaid
graph BT
    Controllers --> Entities
    Controllers --> Maths
    Controllers --> Tasks
    Entities --> Tasks
    Levels --> WorldData
    WorldData --> Maths
    Scripts --> Controllers
    Scripts --> Entities
    Scripts --> Tasks
    Scripts --> WorldData
    Simulation --> WorldData
    Simulation --> Entities
    Simulation --> Controllers
    Simulation --> Scripts
    Simulation --> Tasks
    Simulation --> Maths
```

- `Controllers` to `Entities`: controllers use what a body offers, which is forces, impulses, motors and queries. They also use `IWorldView`, which is what a controller can see of the world beyond its own entity. Entities know about controllers only through the interfaces that entities define, so a controller doesn't know where its entity is in a room or how it got there.
- `Controllers` to `Maths`: a spring that holds a platform on its line, the distance to a box that `PhaseAction` uses to choose a phase's target, and smoothing of a platform's strain.
- `Controllers` to `Tasks`: a door's controller runs its actions as async methods that return a `TickTask` and receive an `ITick`.
- `Entities` to `Tasks`: entities use tasks to run an action (`047 §2.2`). The interface that a route's target implements returns a `TickTask`, and its methods receive the `ITick` to run on.
- `Levels` to `WorldData`: levels produce the world's data. The world's data knows nothing about its source.
- `WorldData` to `Maths`: the distance to a box, which `WorldData` uses to find the rooms near a point (`061 §2.3`).
- `Scripts` to `Controllers`: scripts use controllers for the sake of the player's controller. In a cutscene, a script drives the player by giving input to the player's controller (`051 §2.4`, `§3.3`). A script reaches that controller through `IScriptWorld`, which is a script's view of the world and extends what controllers can see.
- `Scripts` to `Entities`: scripts use entities to run actions on targets (`043 §3.2`). Scripts run those actions only through the target interface, so a runner can't go around it to reach a controller or a body.
- `Scripts` to `Tasks`: scripts use tasks to run actions on targets (`043 §3.2`).
- `Scripts` to `WorldData`: a script describes an entity that it creates with a `BodyConfig` (`105 §1.1`). Scripts use nothing else of the world's data.
- `Simulation` to `WorldData`: simulation builds each entity from the world's data.
- `Simulation` to `Entities`: simulation steps each entity each tick.
- `Simulation` to `Controllers`: simulation gives each entity its controller, and gives controllers the world itself as an `IWorldView`.
- `Simulation` to `Scripts`: simulation gives scripts the world as an `IScriptWorld`. It builds the routes (`047 §2.3`). It builds a runner from its configuration for each control entity that is a trigger or responds to actions, and `PlayerStart` gets none. It connects each step of a route to the target's runner or to the target body's controller. As a result, runners know nothing about the world's data.
- `Simulation` to `Tasks`: simulation runs the world's tasks on its own scheduler, at a point in the tick that simulation chooses.
- `Simulation` to `Maths`: simulation uses the distance to a box to choose among interact triggers (`WorldNode`).

`Maths` uses no other subsystem.

## What belongs to this level itself

Two things belong to Core as a whole: how a tick runs, which spans its subsystems, and the root, which is the code outside them. `Simulation` joins the other subsystems together, and none of the subsystems that it uses know about it.

### How a tick runs

The order of a tick is set out in the [conventions](../../docs/designs/architecture.md#conventions) of the design docs. `WorldNode` steps each entity in turn. Stepping an entity first turns its motors off, then applies the steadying from its carrier, then runs its controller's `Apply`, which receives an `IDefer` (`022 §2.1`).

A controller can put off an action until later in the tick, by handing it to its `IDefer` for one of two points. `IDefer` offers only those two points, so a controller can't run deferred actions itself (`022 §2.1`). If the entity steps of a tick fail partway, `WorldNode` discards the tick's deferred actions, so that they don't run against the world of a later tick.

`RunAfterEntitySteps` is for an action that changes the world immediately, such as moving a body. No controller should see such a change in the same tick, so `WorldNode` runs those actions after it has stepped all entities and before the engine's step, on both the played path and the paused path (`022 §2.1`).

`RunAfterPhysicsStep` is for an action whose effect this tick's controllers must not see, even in the engine's step. A change of gravity that controllers have already reckoned with is an example. `WorldNode` runs those actions at the start of the next tick, before any entity steps, whether that tick is played or paused (`022 §2.1`).

A controller can request a game pause in order to decide something while everything else stays still. The player's controller requests one while a phase is being aimed. A controller requests the pause through `RequestsPause`, its entity passes the request on, and `WorldNode.PauseRequested` reports whether any entity requests a pause. During a pause that a controller requested, controllers run on a second path beside the normal one. Pauses for other reasons, such as the menu or the map, don't use that path. The game calls `WorldNode.StepPaused`, which calls `Entity.StepPaused` on each entity, which calls the controller's `ApplyPaused`. `RequestsPause` and `ApplyPaused` are default interface members that do nothing, so only controllers that pause define them. The game decides whether each tick is played or paused. The engine doesn't step on the paused path, so the only movement there comes from actions that controllers defer until after the entity steps (`015 §5.10`).

Controllers receive both game time and real time. `Apply` receives the length of the tick in game time and in real time. The engine's time scale shortens game time. In real time, a tick is always one physics tick long, whatever the time scale. `ApplyPaused` receives only real time, because no game time passes.

A timer that governs the world uses game time, and a timer that concerns the player's input uses real time (`018 §1.1`, `§1.2`).

A feature that is a duration in game time is expressed in game seconds (`030 §2.6`). A feature that is a duration in real time is expressed in ticks at `Features.TuningTicksPerSecond`, and `Features.TicksToTime` converts those ticks to time. So the unit of a feature shows which clock it uses.

Running an action can be awaited, so that its caller can wait for it to finish. What is awaited is a `TickTask` (`046 §1.2`).

`WorldNode` resumes tasks once in each played tick, except on the first physics tick (`056 §1.3`) and while `ControllersEnabled` is false (`046 §1.2`). Tasks resume after the entity steps and the actions deferred to follow them, and before the engine's step. Waits in these tasks count game time.

A `NextTick` call from `Apply` resumes after the current tick's entity steps and after the actions deferred with `RunAfterEntitySteps`, but before those deferred with `RunAfterPhysicsStep`. That resumption happens only on played ticks (`046 §1.7`). There is no `ITick` equivalent of `RunAfterPhysicsStep`, because the world never runs its tasks before the entity steps.

Core's `Tasks` subsystem has its own task type, `TickTask`, instead of .NET's `Task` or Godot's `ToSignal` (`043 §2.4`). The continuations of those two run outside the world's tick. Outside the tick, the engine's queries fail, some changes to bodies are refused, and forces would be applied as often as frames occur. Outside the tick, an exception wouldn't make the tick fail, and continuations that run while the tree is paused would advance actions behind the menu.

A task failure that no awaiter handles goes to the world's sink (`055`). The sink shows the failure in Godot's debugger, and the rest of the world keeps playing.

Triggers are fired just before the tasks run, so that whatever a trigger starts continues in the same tick. A trigger is fired by touch (`048 §1.4`), by the player pressing up inside it (`052 §2.3`), or at the world's start, `TriggerFiredBy.WorldStart` (`056 §1.1`–`§1.3`, `064 §2.8`).

A controller may respond to an action with an `async` method that returns a `TickTask` and receives the world's `ITick` to wait on (`046 §1.1`, `§1.2`). A door's `Close` is an example. It thrusts the door down until the door stops or `DoorMaxOpenOrCloseTime` runs out, and then it freezes the door. Such a method runs at the point where the world resumes tasks, after the entity steps and their deferred actions. So it changes bodies immediately and needs no `IDefer`.

A controller whose `Apply` drives its entity records the action and runs it from `Apply` (`046 §1.8`). Work that a controller does on every tick stays in `Apply`.

A controller reports that something happened to its entity by raising a cue on the entity. The entity passes the cue on as an event (`021 §1.3`). Core's rules and controllers know nothing of sounds or effects, so whatever draws the entity reacts to its cues. A cue is named for what happened, not for the reaction to it. So particles, one-shot animations and similar things can react to the same cues later.

Things in the world can request a cutscene, much as a controller requests a pause (`051 §3.1`, `§3.2`, `§3.6`). A script, or a dialogue's runner, requests a cutscene through `IScriptWorld.RequestCutscene`. Each request carries a `CutsceneOptions` that says how the cutscene should be shown. `WorldNode.CutsceneOptions` is the join of the options of all open requests, and it is null when there is no request. The game plays a cutscene while `WorldNode.CutsceneOptions` is not null, and shows it in the way the options ask. The cutscene starts after the tick, so controllers first see it on the next tick.

### The root

The root is for what several subsystems or the game share. It contains telemetry, `Constants`, `Features`, `PhysicsLayer`, `GameMode`, `PlayerInput`, `TriggerAction` and extension members on Godot's vector types. It also contains `JsonFiles`.

Something that belongs to a single subsystem doesn't go in the root, however small it is. A feature is the exception. A value that shapes gameplay goes in the features even if only one subsystem reads it. The root is also not for anything derived from a feature or cached from one, and not for settings that belong to a machine rather than to gameplay, such as graphics settings.

`GameMode` says what the game is doing. The game holds the `GameMode`, and controllers can see it. `PlayerInput` says what the player is pressing, and includes whether the player is interacting. `TriggerAction` contains the actions that a route can ask of an entity (`045 §4.3`).

`JsonFiles` sets how the configurations and the saves are read and written. LDtk level files are also JSON, but the level reader reads them with its own options. `JsonFiles` comes with a converter that reads enums only by name.

#### Telemetry

Game code pushes measurements into `Telemetry`. Each measurement is identified by a `Metric`, which is an enum. Each metric retains its last value exactly as reported, until it is reported again or the telemetry is reset (`036 §1.1`).

Anything that wants the measurements reads them from `Telemetry`, such as the debug overlay and the tests. A typed read, `Get<T>`, throws if the value has a different type. It also throws if nothing has been reported, unless the caller gives a fallback for that case. The untyped `Get` returns null instead of throwing (`036 §2`).

Code that reports doesn't know what reads, so telemetry places no limit on how the game's code is divided (`008 §1`).

#### Constants

`Constants` contains the constants that more than one subsystem or the game needs. Other constants move into it as we come across them (`012 §2.3`).

`Strip` names the two strips of a world, the foreground and the background, and converts between a strip and its Z. A body's Z is the only record of which strip it is in (`101 §1.1`).

`TilePixels` is the size in pixels of a tile's face (`009 §5.1`).

`ForegroundZ` and `BackgroundZ` are the Z of the middle of each strip, and `StripBoundaryZ` is the Z where the strips meet (`100 §2.5`, `101 §2.3`).

`Gravity` is read from the project setting (`025 §2.2`). It is for code that needs gravity without an entity's gravity scale applied.

#### Features

`Features` is a record containing the values that shape gameplay. It includes the tuning of the player's running, jumping, phasing, carrying and spawning, including the choices `PhaseThrow` and `SpawnMotion`. It also includes the tuning of the robots' controllers and the platforms' controllers, the friction of the walkers, and the mass of each kind of body. Further features include the player's corner correction, its health, healing and the freeze and invulnerability after a hazard, the spikes' damage, the doors' thrust and time limit, the tiles' friction, `GameplaySpeed` and the camera values.

The engine friction of the bodies that have one is a feature (`029 §1.1`). Doors and the player have none, and `PlayerGroundFriction` is the walker's ground friction.

A feature's name begins with what it tunes: `Player`, `Robot`, `Platform`, `PlayerBlock`, `Block`, `Door` or `Camera` (`016 §3.6`). `GameplaySpeed` and `TileDefaultFriction` are the exceptions.

The camera values whose names begin with `Camera`, such as `CameraLift`, are features. Graphics settings and debug toggles are not features (`016 §3.2`). Other camera values, such as the look delay and map move time in `CameraRig`, are not features (`016 §3.4`).

A feature is a simple value. `Features.Current` is the sole source of every feature. Code that uses a feature reads it from `Features.Current` at the time of use, and nothing derives from a feature or caches it, apart from an action in progress (`016 §3.1`). `Features.Set` replaces `Features.Current` and raises `Features.Changed`. `Features.Reset` restores the defaults, which are the initializers of the properties. A test that changes features resets them. `Features.Read` reads a configuration (`017 §2`).

An action in progress may keep the values it started with (`016 §3.1`). A phase being aimed keeps its gap, throw and speed, and a jump keeps its thrust time. Some values are still read live during an action, such as `PlayerJumpThrustFrac` during a jump's thrust and `DoorThrustFrac` while a door moves. A change to a value that an action has kept takes effect at the next action. So changes are eventually consistent, and that is the bound on the delay.

Some features are held by the engine, such as a body's mass or the friction of the tiles (`029 §2`). The owner of whatever holds such a feature puts the value there at the start of the tick after `Features.Changed`. So the change takes effect at the next tick.

`GameplaySpeed` sets how fast the game plays, and ranges from 0.5 to 1 (`030 §1.1`, `§1.3`). The game sets the engine's time scale to `GameplaySpeed` multiplied by any slowdown. All other features are tuned at a speed of 1. Everything that runs on game time scales with the speed: all forces, speeds and world timers. What runs on real time doesn't scale with it.

#### Physics layers

`PhysicsLayer` names the engine's physics layers, and its values are flags. There is a layer for static tiles, one for liquids, one for triggers, one for props such as blocks, and one for characters. Platforms and doors are on the character layer. There is also a layer for door stops, and only doors collide with door stops. The game's project settings give the layers the same names, and a test checks that the names in the code and the settings agree.

An entity's collision layer and mask are part of its tuning. The default mask includes every layer that has a collider, except door stops, so it covers tiles and both kinds of entity (`049 §1.1`). A door's mask omits tiles, so that the door can hide inside them, and includes door stops. Queries should try to select by layer instead of filtering their results.

## Open questions

- It is open whether the two points of `IDefer` should become points that can be awaited on `ITick`, should a second async action need one (`046 §1.7`).
- Guidance is still needed on the implicit concurrency of async actions and scripts (`046 §1.9`). The guidance would cover what can change while one of them waits, and how to guard against that. It is to be written after the routing, the door and scripts have used async actions.
- It is open whether the Godot editor can attach a script to a scene only if the script is inside the Godot project (`005 §3.2`). The belief is that this is so, and Core doesn't need that ability, because its node classes are created in code.
