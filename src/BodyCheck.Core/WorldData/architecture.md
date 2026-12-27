# WorldData

Relevant decision records:
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [042: The camera clamped by tiles](../../../docs/decision-records/042-camera-clamped-by-tiles.md)
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [045: Control entities in the world](../../../docs/decision-records/045-control-entities-in-the-world.md)
- [047: `Once`, and routing actions](../../../docs/decision-records/047-once-and-routing.md)
- [049: Doors and their stops](../../../docs/decision-records/049-doors-and-stops.md)
- [052: The talking door](../../../docs/decision-records/052-talking-door.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [057: Tile kinds](../../../docs/decision-records/057-tile-kinds.md)
- [061: Environments per room](../../../docs/decision-records/061-room-environments.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [064: Starting again at a respawn](../../../docs/decision-records/064-starting-again-at-a-respawn.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [066: Actions that name what they do](../../../docs/decision-records/066-actions-that-name-what-they-do.md)
- [080: Hazard respawns and save points](../../../docs/decision-records/080-hazard-respawns-and-save-points.md)
- [088: The interact prompt's button and text](../../../docs/decision-records/088-interact-prompt.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)
- [105: Creating entities while the game runs](../../../docs/decision-records/105-creating-entities.md)

## What it is

This subsystem is the world as data. It contains the `World` and `Room` types, and the tiles and entity configurations of those rooms. The world's data is its rooms, and each room is a grid of tiles at a place in the world. The world's data also says which kinds of entity start where (`013 §4.2`).

It also contains `TestRoomLibrary`, a library of rooms described as text, which tests and probes use. The subsystem knows nothing of entities as bodies. It knows only the entities' kinds.

## What it is not for

It is not for anything that runs, such as engine nodes, bodies or colliders. It is not for reading files in an editor's format. It does not track which room an entity is in once the entity moves, because that is a simulation question.

## Worlds and rooms

A `World` is a name and its `Room`s, and its rooms don't overlap. A world is data only, and nothing at run time knows which room a tile or an entity is in (`013 §1.1`). A world's tiles are the union of its rooms' tiles, and they cover the rooms' bounding box. Everything in the world outside a room is empty (`020 §1.1`).

Worlds come from two sources. The worlds of an LDtk project come with each level as one room. A text room makes a world of one room.

A world has exactly one `PlayerStart` among its rooms (`013 §2.3`, `§3.2`). A `PlayerStart` is a control entity, and it is where the player starts a new game. The player is not any entity's configuration. The world that runs builds the player, as the same player in every world, with the id `player`, which is `Constants.PlayerId` (`065 §1.3`).

A world can say which rooms are near a point. `RoomsNear` gives the rooms within a distance of a point, each with its signed distance from the point (`061 §2.3`). The signed distance is below 0 inside the room. There, its size is how far the point is from the room's nearest edge.

`RoomWeights` gives each room's weight at a point, for blending what rooms have, such as their environments and their music, so that it changes smoothly between rooms (`091 §1.1`). A room weighs `clamp(0.5 - d / w, 0, 1)`, where `d` is its signed distance and `w` is its `EnvironmentBlend`, and the weights are scaled so that they add up to 1. Two rooms that meet each weigh a half on their shared edge, whatever their blends. A room with a blend of 0 weighs 1 inside, 0 outside and a half on its edge, so its weight steps there, which shows any mistake in the weights. A point that no room's blend reaches gives the nearest room all the weight (`061 §3.3`, `§3.4`).

A `Room` has a name, an origin in world coordinates, a tile grid and a configuration for each entity that starts in it. The room's tiles and entity starts are in its own coordinates (`013 §2.1`, `§2.2`). A `Room` also has an environment, a `RoomEnvironment`, which is the lighting and sky the game draws the room with (`061 §2.1`, `§3.4`). The room's `EnvironmentBlend` is the (nonnegative) width, in tiles, of the band across its edges in which its environment blends with its neighbours'. A `Room` is also in an `Area`, the named place that contains it, which is independent of its environment. `Area.None` means that the room is in no area yet (`090 §3.1`, `§3.3`). The room's `MusicVolume`, from 0 to 1, is how loud it plays its area's music (`090 §4.3`). A text room's volume is 1.

## Entity configurations

A world contains its rooms' entity configurations, in world coordinates (`013 §4.4`, `045 §2.1`, `§2.2`). It keeps them in two lists. `Bodies` lists the entities with bodies, in the order they are built and stepped. `Controls` lists the control entities. Each list follows the order of the rooms, then each room's own order, so that whatever goes through a list does so in a known order. `ConfigsById` finds a configuration of either kind by its id.

An entity's configuration is an `EntityConfig`, which is either a `BodyConfig`, for an entity with a body, or a `ControlConfig`, for a control entity (`105 §3.1`). It has its kind, as a `BodyKind` or a `ControlKind`, its id and, if it has one, its name. It also has its box and whatever else a level says about the entity. The id and the box, with the colour that debug views show the box in, are an `EntityPlacement`, which every kind of configuration contains. The id is unique in the world. The name is untranslated. Each kind has its own type of configuration, a nested record of `BodyConfig` or `ControlConfig`, and an entity of a kind is built from that kind's configuration. An entity's box may lie outside its room.

## Tiles and camera boundaries

Each tile has a kind, a `TileIndex` (`057 §1.1`, `§1.2`). `Empty` means no tile, and every other kind is solid. For now the kinds differ only in how they look. The values are those of the LDtk project's `SolidGeometry` layer. `Count` is the last value, so that code can loop over the kinds below it. A text room's `#` is `Ground`.

A room and a world each contain the tiles of two strips, the foreground and the background, in one `TileGrid` (`101 §2.1`).

A room may mark tiles as its camera boundary, which the camera keeps out of view (`042 §5.3`). A text room marks none. A world merges the marks the same way it merges tiles. Outside the rooms, the marks are false, because what the camera does there is for the camera to decide (`042 §5.3`).

## Control entities

The control entities are a small language for wiring story beats (`043 §1`). The code that runs them is described in [Scripts](../Scripts/architecture.md). Each step is a `Step`, which contains an action and the id of its target (`045 §3.1`, `§3.2`). The action is a `TriggerAction`, defined in Core's root. A route is a chain of steps, from a control entity through its steps' targets and on through theirs.

Each control kind does one thing:

- `Trigger` runs its step when the player fires it. Its `FiredBy` says what fires it: the player touching it, the player interacting with it, or the world's start (`052 §2.2`). A trigger runs its step only while it is on, and its `StartsOn` says whether it starts on. It responds to being turned on and off (`066`, `047 §1.1`, `052 §1.1`). Its `Prompt` is the untranslated text of the prompt shown over it while the player can fire it by interacting, such as "Talk" (`088 §2.2`). Its `MovesWith` names the body it moves with, if it names one.
- `Sequence` runs its steps in turn, and `Fanout` runs all its steps at once (`066`).
- `Once` runs its step while it is on. When its step finishes, it turns itself off (`047 §1.2`). It responds to being turned on and off, and turning it on, off or toggling it doesn't run the step (`066`).
- `Dialogue` presents the dialogue titled `Title` from the file `File`. The dialogue is about the entities in its `Entities` (`066`).
- `Script` runs a script, given the entities in its `Entities` (`066`).
- `PlayerStart` is where the player starts a new game (`013 §2.3`, `§3.2`).
- `SavePoint` saves the game when it is activated. A loaded game, a death and a restart start the player at the save point last activated (`080 §1.1`).
- `HazardRespawn` is where a hazard moves the player back to, once it is activated (`080 §1.1`).

Save points and hazard respawns respond to `Activate`, and routes are the only way to activate them. `World` adds a `Trigger` for each one that no route activates, with the entity's id followed by `_trigger` as its id, placed just after the entity in `Controls`. It is set off by touch, starts on, and activates the entity. Its box is the entity's box grown by `World.ActivationReach`, 2 tiles, to the left, the right and above, and it has the entity's colour, so the map markers show where the player activates each one. Its bottom is the entity's bottom, so the player can't activate a save point or a hazard respawn from below it. A route that activates one turns off activation by reach, because the trigger isn't added (`080 §2.1`, `§2.3`, `§2.5`, `§2.9`). Adding the triggers to the world's data, before anything runs it, means that the simulation and the game's state treat them as they treat every other trigger.

A beat that should happen once in a game is a trigger where the beat happens, through a `Once`. No `FiredBy` value fires a trigger once per game, only once per build of a world, because a trigger whose work runs far from the player would be left half done if the world were built again while it ran. A `Once` turns itself off only when its step finishes, so a rebuild replays the whole beat instead. A trigger fired at the world's start is fired every time the world is built, a new game's included (`064 §2.8`).

## What each kind responds to

`EntityConfig.Responses` gives the actions that an entity responds to. `BodyConfig` and `ControlConfig` each implement it as a switch over every one of their kinds. Every action names what it does, so that a route says what it asks for (`066`).

`Script`, `Sequence`, `Fanout` and `Once` respond to `Run`. `SavePoint` and `HazardRespawn` respond to `Activate` (`080 §2.2`). `Once` also responds to the switches (`ToggleOnOff`, `TurnOn` and `TurnOff`). `Trigger` responds to the switches. `Dialogue` responds to `Show`. `VerticalDoor` responds to the switches, and to opening and closing (`099 §3.1`). `BackgroundProp` responds to the switches (`099 §5.1`). The other kinds respond to no action (`066`).

## Checks

`Room` checks what is true of one room, and `World` checks what spans rooms. Both throw an `ArgumentException` when a check fails, so that the checks hold whatever the source of the room or world.

`Room` checks that every box has a positive size. A platform is one tile high, and its two ends are different cells. A door's stops are in its columns, its open stop is above it, its close stop is below it, and it doesn't touch both stops (`049 §1.4`). A `Sequence` and a `Fanout` each have at least one step (`045 §4.2`). A trigger fired at the world's start starts on, because one that starts off is never fired (`056 §1.4`).

`World` checks that no hazard respawn stands on spikes, since a hazard would send the player back onto them again and again (`080 §3.8`). It checks that ids are unique, including the ids of the triggers it adds, that every step's target is in the world and responds to the step's action, that no route leads back to where it started through `Run` steps alone, and that every entity a script or dialogue is given is in the world and has a body (`043 §1.3`, `§1.6`, `045 §4.1`, `056 §2.2`, `063 §3.1`). Only `Run` makes a control entity run its steps, so only `Run` steps can loop without end. A route may lead back to its own trigger to turn it off (`099 §4.1`). It also checks that every entity a trigger moves with is in the world and has a body (`063 §2.2`). So a trigger can't move with the player, because the player is in no world's data. A route may lead into any of the world's rooms.

## Text rooms

Test rooms are a library of named rooms in `TestRoomLibrary`, described as text. Each test room is a world of one room (`013 §2.4`). Tests and probes measure in the test rooms, and design docs and tests refer to them by name.

A text room's environment is `Default`, and its `EnvironmentBlend` is `Room.DefaultEnvironmentBlend`, 6 tiles (`061 §2.1`, `§3.4`). Its area is `None`.

The game plays only the LDtk project's worlds, so that one game state serves them all (`065 §1.7`). The one exception is a fallback. If the LDtk project can't be read and no worlds were read before, `Play` plays a world of one empty room, `TestRoomLibrary.EmptyFrame(20, 15)`.

## Open questions

Nothing outside the rooms is solid (`020 §1.1`). So a world's rooms must close the map with their own tiles, and nothing checks that they do.

It is not yet decided whether tile kinds will differ in play, such as in friction or as one-way platforms (`057 §1.3`).
