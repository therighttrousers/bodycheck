# Simulation

Relevant decision records:

- [012: Subsystems in `BodyCheck.Core`](../../../docs/decision-records/012-core-subsystems.md)
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [022: Actions at the end of a tick](../../../docs/decision-records/022-end-of-tick-actions.md)
- [023: The player's spawned block](../../../docs/decision-records/023-spawned-block.md)
- [029: Tunable bodies](../../../docs/decision-records/029-tunable-bodies.md)
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [044: Dialogue](../../../docs/decision-records/044-dialogue.md)
- [045: Control entities in the world](../../../docs/decision-records/045-control-entities-in-the-world.md)
- [046: Actions as async methods](../../../docs/decision-records/046-async-actions.md)
- [047: `Once`, and routing actions](../../../docs/decision-records/047-once-and-routing.md)
- [048: Triggers set off by touch](../../../docs/decision-records/048-touch.md)
- [049: Doors and their stops](../../../docs/decision-records/049-doors-and-stops.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [052: The talking door](../../../docs/decision-records/052-talking-door.md)
- [053: Cancelling tasks](../../../docs/decision-records/053-cancelling-tasks.md)
- [055: Unhandled task failures](../../../docs/decision-records/055-unhandled-task-failures.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [057: Tile kinds](../../../docs/decision-records/057-tile-kinds.md)
- [062: Background layers](../../../docs/decision-records/062-background-layers.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [070: Resetting entities](../../../docs/decision-records/070-resetting-entities.md)
- [078: Tile colliders as one surface mesh](../../../docs/decision-records/078-tile-surface-mesh.md)
- [080: Hazard respawns and save points](../../../docs/decision-records/080-hazard-respawns-and-save-points.md)
- [084: Blocks in tunnels, and spike leniency](../../../docs/decision-records/084-blocks-in-tunnels-and-spike-leniency.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)
- [102: Restoring the game state in `Ready`](../../../docs/decision-records/102-restoring-in-ready.md)
- [105: Creating entities while the game runs](../../../docs/decision-records/105-creating-entities.md)
- [108: Entities that take part in a cutscene](../../../docs/decision-records/108-cutscene-participants.md)

## What it is

Simulation brings a world to life. `WorldNode` is one world, simulated. It contains the world's tiles and entities. It builds colliders from the tiles, creates the entities where they start, gives each entity its controller, and steps every entity each physics tick. The asset library draws the rooms.

Simulation has no camera, no lights for the scene and no input device of its own, because tests use it as it is. It knows no assets and no devices, because the game supplies visuals through `IAssetLibrary` and supplies the game's mode through `GameModeSource`.

The world builds the player's controller. The game gives that controller the source of the user's input, so that input doesn't pass through the world (`050 §2.3`).

## What it is not for

- Presentation: the camera, the scene's lighting, overlays and the rendering pipeline.
- Choosing or switching worlds.
- The rules of a single entity or controller.

## Building a world

`WorldNode.Build` makes a world. It checks the world's dialogues and scripts before it calls the private constructor, so that a world that fails makes no nodes, because nothing would free the nodes it had made. So a wrong name fails when the world is built. A test that builds every world makes such a failure a failure in CI (`044 §5.2`, `051 §2.3`).

The first check confirms that each dialogue's file exists and contains the dialogue's title. The second confirms that the script library contains each named script class as a script that receives the script's entities, typed as the classes that `EntityClassOf` says the world builds for those entities' kinds. `WorldNode.Build` fails if a check fails.

## Tiles and rooms

The world builds the tile collider from the non-empty tiles of both strips. It is one static body with one concave mesh, made of the faces where a solid tile borders an empty tile of its strip or the world's edge, and of the faces between the strips where only one of the two tiles is solid. The faces between the strips stop a body from crossing into a tile (`101 §2.2`). Each straight run of faces that point the same way becomes one rectangle, so a flat wall, floor or ceiling has no seam for a body to catch on (`020 §3.1`, `078 §1.2`). The mesh is solid only from outside the tiles, so a body inside tiles isn't pushed out (`078 §1.3`).

The doors' stops are another static body, on the `DoorStop` layer. Only doors collide with the `DoorStop` layer, because a door passes through tiles to hide in them (`049 §1.1`).

The colliders of the door stops and the triggers span both strips. An entity's tuning specifies the Z that it starts at. The player's light follows the player along X and Y, but its Z is fixed, in front of the foreground's tiles (`101 §3.2`).

The world adds a visual for each room, which the asset library makes. The visual contains the room's tiles and whatever else the room's environment adds, such as a back wall. Simulation doesn't know how tiles look, so that the game can change how they are drawn without changing Core (`012 §3.1`, `062 §3.4`).

## Entities

The world builds an entity from each of its `Bodies`. Each entity gets its looks and its controller. The world keeps the entities and their configurations by id. `EntitiesOf` finds entities by their configurations, and `Entities` finds them by id.

The world steps every entity each physics tick, in this order: the player, the world's bodies in the order of `Bodies`, the entities that scripts created in the order they were created, then the player's block.

The world skips an entity that can't process, so that its controller stops with whatever pauses or disables its body. What pauses or disables a body is the tree's pause, or the `ProcessMode` of the entity or of an ancestor (`013 §1.2`).

The world runs the actions that controllers defer at the points that [Core's doc](../architecture.md#how-a-tick-runs) describes (`022 §2.1`).

A vertical door is frozen where it starts. It starts closed if it is against its close stop, and open otherwise. Its controller unfreezes it to move it (`049`).

### Creating entities

`EntityFactory` creates the player, the player's block, and the entity that a `BodyConfig` describes, each with its visual and its controller. One switch over the kinds gives both the class that a kind is built as and the method that builds it.

`CreateEntity`, which is part of `IScriptWorld`, adds an entity while the world runs. It refuses an id that is in the world or in the world's data. It creates the entity's state in the game state, adds the entity to the tree, readies its controller, and records its `InitialTransform`, so that the entity is ready when the script receives it (`105 §1`). A created entity has no map marker, and no route can target it.

The world creates states through `IGameStateStore`, which extends `IGameState` for the world alone. So controllers and scripts can't create states, and `Entities` needn't use `WorldData` (`105 §1.4`).

### Removing entities

`RemoveEntity`, which is part of `IWorldView`, marks an entity as removed. A controller or a script can call it at any point in a tick. From then on the entity isn't `IsLive`, so it isn't stepped, and the scopes about it end.

At the end of each tick, played or paused, the world removes what has been marked. First its scheduler ends the scopes that ended, so that what ran in them unwinds while the entity is still whole and in the tree. Then the world removes each entity from its list and from the tree at once, so that the entity's body leaves the engine before the next step. It then has every other entity unlink (?) the removed entity, and queues the removed entity to be freed. What unwinds may remove more entities, and those are removed in turn. `EntitiesOf` doesn't return removed entities, because the world keeps each entity's configuration beside it and drops it with that entity. The player and the player's block can't be removed, because the world always has them (`056 §3.5`).

### The player

The world builds the player. No configuration describes the player. Its id is `player`, which is `Constants.PlayerId`, so it is the same player in every world. Its look comes from the asset library. It starts at the save point that the world is built at, or else at the world's `PlayerStart`. It is the first of the world's entities, so it is stepped first, and `EntitiesOf` leaves it out (`065 §1.3`).

### Hazards

The world applies hazards to the player in each played tick while controllers are enabled, except the first, which has no contacts. It applies them before the entities step, so that the player's controller acts on the outcome in the same tick. Spike tiles and robots' lasers are the hazards. The player stands on spikes when it is on the ground and any tile directly under its box is a spike tile: the bottom of the box must be within 0.05 tiles of the tops of a row of tiles. So only a spike tile's top is a hazard, and one foot on a spike counts, unless it overlaps the spike tile by no more than `SpikeLeniency` and also stands on a body or on a solid tile that isn't spikes (`084 §2.3`). The test needs no colliders of its own (`080 §3.2`).

Spikes damage the player by `SpikeDamage`. If its health reaches 0, the world raises `PlayerDied` once, and the game replaces the world (`080 §3.6`). Otherwise the world calls the controller's `Respawned`, then moves the player to `CurrentHazardRespawn` after the entities have stepped, with its velocity cleared. A carried block isn't moved, so it falls where the player was. An invulnerable player is moved too, so that it can't cross spikes, but it takes no damage (`080 §3.3`, `§3.7`, `§3.8`).

A live robot's laser that is firing, and whose beam hits the player, damages the player continuously through `Health.DamageContinuously`, with the robot as the source, so that each beam takes its own units. The world reads the laser as the robot's last step left it. Continuous damage doesn't move the player, and it doesn't raise `PlayerDamaged`, which is for hits: the game reads the player's `Health.ContinuousDamageTime` instead, because what lasts as long as the damage is driven by the damage's state (`083 §2.17`, `§5.2`). If it brings the player's health to 0, the world raises `PlayerDied`, as for spikes.

### The player's block

The world also builds the block that the player spawns. No configuration describes the block. The world builds it disabled and hidden, with its own look from the asset library. It gives the block to the player's controller through `IWorldView`, and the controller enables and shows the block to spawn it. The block is the last of the world's entities, and `EntitiesOf` leaves it out (`023 §1.1`, `§1.4`).

## Scheduler and ticks

Each world has a `TickScheduler`. The world gives the scheduler's tick, as its `Tick`, to what runs in it. The world runs the scheduler once in each played tick, except the world's first. It runs after the deferred actions of the entity steps, and only while controllers are enabled. It runs with the tick's game time, so that waits count game time. Paused ticks don't run the scheduler (`046 §1.2`).

The engine steps the world after each tick. So in the first tick no body has contacts and no area contains anything, and a script that looked then would see wrong state. A world built during a physics tick may already have been stepped before its first tick. A world built before the game's first physics tick has not been stepped. Neither kind runs the scheduler in its first tick (`056 §1.3`).

### Stopping and failures

`StopAndQueueFree` stops the scheduler first. That lets what runs in the world, such as scripts and dialogues, unwind and clean up while the world is still whole and in the tree. Then it stops the world's processing, which takes its bodies out of the engine's space at once, and queues the world to be freed. Whatever replaces a world calls `StopAndQueueFree` rather than freeing the world (`053 §2.3`, `§3.3`). It does so before it adds the new world to the tree, because both worlds share the engine's space, and the new world's entities would collide with the old world's as their controllers place them.

A failure that nothing in the world handles goes to `GD.PushError`, with its stack trace, whether it happens in a tick or while stopping. The world plays on after such a failure (`055 §2.2`). A run that a scope's ending cut short, with nothing awaiting it, goes to `GD.PushWarning` (`056 §3.6`).

## Triggers

### Trigger areas

The world builds an `Area3D` for each trigger. The area is the trigger's box in LDtk. It is on the `Trigger` layer and masked to the player's layer. A trigger that moves with an entity has its area as the entity's child. The area is placed relative to the entity as the trigger's box is, from where the entity starts, so the area goes wherever the entity goes. The area goes with the entity when the entity is removed, and after that the trigger is never fired (`063 §2.1`, `§2.5`).

An area finds what it contains at the end of each step. So a body is missed if, in one tick, it moves more than its width and the trigger's width together (`048 §1.7`).

### Firing triggers

The world fires triggers in each played tick that runs its scheduler, just before it runs the scheduler, so that what a trigger starts runs on in that tick's run. It asks each trigger, in the order of the world's controls, whether its area contains the player. The answer is as of the engine's last step (`048 §1.1`, `§1.2`, `§1.4`). Only the player fires a trigger for now (`048 §1.3`), and only a trigger that is on is fired (`052 §1.1`). `TriggerFired` is raised each time a trigger is fired.

A touch trigger is fired when its area contains the player and didn't when last asked. A trigger has contained nothing before it is first asked, so a player that starts in a touch trigger fires it (`048 §1.5`). A trigger tracks whether its area contained the player whether it is on or off. So a trigger turned on with the player already inside it waits for the player to enter again (`052 §1.4`).

A start trigger, `TriggerFiredBy.WorldStart`, is fired in the first tick that fires triggers, if it is on then. A start trigger that is off then is never fired, even if it is turned on later (`056 §1.2`). `WorldNode.Started` is true once that first check has run, so that something outside the world, such as the music, can wait for the scripts that the world's start sets off (`091 §3.4`).

An interact trigger is fired when its area contains the player, the player is on the ground, and the player's controller's `InteractJustPressed` reports that interact was just pressed in this tick. Interact is the up input. This happens only while the game is playing (`052 §2.3`, `§2.4`).

Only one interact trigger is fired at a time: the world's `InteractTrigger`, as of the last tick of play. If several could be fired, the world prefers one that moves with an entity. Among those, it prefers the one whose entity's box is nearest the player's box. Otherwise it takes the first in the order of the world's controls (`052 §3.1`, `063 §2.3`). `InteractTriggerTop` is the top middle of the interact trigger's area, in global coordinates, for the game's prompt (`063 §2.4`).

## Routes and runners

Routes are built once every entity has its controller. The world builds a runner for each control entity that runs others or responds to actions. Each runner is built from its control entity's configuration, because a control entity has no body and so no controller to respond to actions (`043 §2.1`). Each step of a runner leads to what runs it: a control entity's runner, or a body's controller.

Each step finds its target when it runs, so runners are built in any order, and a route may lead back to where it started by an action other than `Run`. For example, a trigger's route can turn the trigger off, so that its prompt no longer shows (`099 §4.1`). `Triggers` contains the triggers' runners by id. The other runners are reached through their routes, or by id with `GetActionTarget`, as dialogue does (`045 §3.3`, `047 §2.3`).

A `Dialogue`'s runner presents the dialogue through the `IDialoguePresenter` that the world receives. A world needs an `IDialoguePresenter` only if it has dialogues. A `Script`'s runner makes its script with the `IScriptLibrary` that the world receives, and a world needs an `IScriptLibrary` only if it has scripts. A script runs among the world's `RunningScripts`, and it receives the world as its `IScriptWorld`.

The target of a `SavePoint` or a `HazardRespawn` is an `Activation`, which responds only to `Activate` and finishes at once. Activating a save point makes it `CurrentSavePoint` and raises `SavePointActivated`, even if it was current already, so that the game saves each time (`080 §2.4`). Activating a hazard respawn makes it `CurrentHazardRespawn`. What they change is the world's, so their targets are part of the world rather than runners in Scripts.

`CurrentHazardRespawn` starts as where the player starts: the save point that the world is built at, or the `PlayerStart`. So a level with a hazard respawn missing can send the player no farther back than that. The world contains it, and nothing saves it, because a load, a death and a restart all build the world again (`080 §1.4`, `§1.5`). A player that starts at a save point starts within its trigger, so it activates the save point in the world's first tick of triggers. Whether that saves is the game's decision (`080 §2.6`).

## What scripts and controllers see

The world is the `IScriptWorld` that scripts receive. It keeps the cutscene requests that scripts and dialogue runners make with `RequestCutscene`, each request once, even when two requests share options. `WorldNode.CutsceneOptions` joins the options of the open requests, and it is null when no request is open. It joins them only when a request opens or closes, so that the game can compare the options to find whether they changed. The world also answers `IsCutsceneParticipant` from them (`108 §1.1`). The game reads `CutsceneOptions` after the tick (`051 §3.1`, `§3.6`).

The world is the `IWorldView` that controllers receive. It gives the view through each controller's `Ready`, which it calls in its own `_Ready`, once everything is built and in the engine's space.

The game supplies its mode through a function, `GameModeSource`. The world reads it when asked, so the world keeps no copy of the mode. With no `GameModeSource`, the game is always playing, as in tests and probes.

Before it steps its controllers, on either path (played or paused), the world calls each controller's `GameModeChanged` if the mode differs from the one it last stepped them in (`050 §4.3`).

In `Ready`, each controller makes its entity agree with the game's state, which outlives the world (`065 §2.3`). The world can't call `Ready` in its constructor, because bodies can't collide until they are in the engine's space. It doesn't wait for its first tick, because a frame can come before that tick, and would show entities that aren't restored (`102 §1.1`).

The world readies the controllers in order of their entities' height, the lowest first, so that an entity that drops lands on what is below it. It passes each entity's new transform to the physics engine at once, with `ForceUpdateTransform`, so that the next entity collides with it where it is now (`102 §2.1`). Entities at the same height are readied in the order they step.

The world then restores what finished scripts did, by calling `ScriptRunner.Restore` for each `Script` in the order of the world's controls. It does this after the controllers are ready, so that a script sees every other entity where the game state puts it. It takes out what the scripts removed at once, so that the first frame doesn't show it. An entity from a level can't come to rest on one that a script restores, because the level's entities are already in place (`105 §2.3`). A script that fails is logged, and the rest are still restored.

Once every controller is ready, and before it restores scripts, the world records each entity's `InitialTransform`, so that a script can put an entity back where the world started it, as restored. It also poses each entity's model, so that no frame shows an unanimated one (`102 §1.2`).

## Features

Each entity has some features in the engine, such as its mass. The world puts those features into the engine at the start of the tick after the features change, and before any entity steps. It listens to `Features.Changed` only while it is in the tree, so that the event doesn't keep the world alive (`029 §2`, `§2.1`, `§2.5`).

## Assets

The world receives an `IAssetLibrary`. The library makes each kind of entity's visual, each room's visual, and the map markers. Core doesn't know the game's assets, so the game supplies them through this interface (`012 §3.1`, `020 §2.2`, `062 §3.4`).

## Map markers

`WorldNode.MapMarkers` draws a box where each entity starts. Each box has the size and colour of the entity's box in LDtk. The markers are for comparing the world with its map. They show in the map. They also show entities with no body, such as save points and the other control entities, including the triggers that the world's data adds. A trigger's marker is its area (`048 §1.8`).

## Open questions

How to restore entities once readying the lowest first isn't enough is undecided. It fails for an entity that the game state puts far from where it starts, such as a rotating entity with an arm lower than its pivot, and for a block that starts on something that moves away. The leaning is to place entities in `Ready`, and then run the physics forward, hidden from the player, until everything rests (`102 §2.2`).

Who owns what crosses a room's edge is undecided. Examples are a block pushed through an opening, or a robot riding a platform across a room's edge. The question waits for the design of respawn, caching and pausing. A node per room would let Godot's `ProcessMode` pause a room, but then entities would belong to a room's node, which needs a rule for who owns what crosses an edge. Colliders built per room would also stop tiles merging at rooms' edges (`013 §1.1`).
