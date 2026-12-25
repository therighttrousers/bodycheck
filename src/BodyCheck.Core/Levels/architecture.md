# Levels

Relevant decision records:
- [009: The first level loader](../../../docs/decision-records/009-level-loader.md)
- [011: Stitching LDtk levels into one world](../../../docs/decision-records/011-stitched-levels.md)
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [017: The playtesting and puzzle design workflow](../../../docs/decision-records/017-playtesting-workflow.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [024: Playtesting feedback](../../../docs/decision-records/024-playtesting-feedback.md)
- [025: Platforms that move along any line](../../../docs/decision-records/025-platforms-on-any-line.md)
- [037: Resizable platforms, and a first try at the game's style](../../../docs/decision-records/037-resizable-platforms-and-first-style.md)
- [042: The camera clamped by tiles](../../../docs/decision-records/042-camera-clamped-by-tiles.md)
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [044: Dialogue](../../../docs/decision-records/044-dialogue.md)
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
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [088: The interact prompt's button and text](../../../docs/decision-records/088-interact-prompt.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)

## What it is

Levels reads the levels authored in LDtk into a world of rooms, with one room per level. `LdtkReader` does the reading. It checks every value as it reads it, as [the convention for reading data](../../../docs/designs/architecture.md#conventions) asks.

The directory also contains the types that describe LDtk's JSON, in `LdtkJson.cs`.

## What it is not for

- Saving the game's state, or loading it back.
- Deciding what a room means once it has been read.
- Reading file formats other than LDtk's.

## The LDtk project

The game's maps are the worlds of one LDtk project, `levels/main.ldtk` in the game. The project has LDtk's multi-worlds on, so that the maps share the project's layers, enums and entities (`017 §3.1`). `LdtkReader` rejects a project without multi-worlds.

`LdtkReader.ReadWorlds` reads each world into a `World`, named after the LDtk world. Each `World` has a `Room` for each of its levels, named after the level's identifier (`013 §4.5`). The reader accepts LDtk JSON version 1.5 and its patch versions. It rejects other versions, since they may rename or move the fields and names it matches.

Tiles still merge across the edges between levels, because the colliders are built from the world's grid, not from each level's (`011 §2.1`). The reader ignores LDtk's `__neighbours` (`011 §3`).

## Placing levels

A level may be any whole number of tiles in size, and may sit any whole number of tiles from the other levels. Each level must be at depth 0, and no two levels may overlap (`024 §4.1`). Space that no level covers is empty (`020 §1.1`).

The reader moves all of a world's levels together, so that the leftmost edge of any level is at x 0 and the lowest edge of any level is at y 0. Rooms use tiles with y up, but LDtk's y runs down. So the reader flips rows when it reads a level's tiles, and it measures each level's origin from the bottom edge.

## Layers

Each level has exactly one layer of each of five names, given by `LdtkLayerName`: `SolidGeometry`, `BackgroundExceptions` and `CameraBoundary`, which are IntGrid layers, and `Entities` and `Control`, which are entity layers. A layer with any other name fails to read. Each layer must be a grid of cells that covers the level exactly.

A level saved in its own file is read whole from that file: its layers, its fields (`Environment`, `EnvironmentBlend`, `Area` and `MusicVolume`), its identifier and its size. Only the level's place comes from the project.

## Tiles and the camera boundary

Each value in the `SolidGeometry` layer is a tile's kind, a `TileIndex`. The reader rejects a value that isn't a `TileIndex`. The `BackgroundExceptions` layer specifies where the background strip's tiles differ from the foreground's: 0 means the same tile, 1 (`Open`) means an empty tile, and any other value is one more than a `TileIndex`. The reader applies the exceptions, so the `TileGrid` that it creates contains every tile of both strips (`101 §2.1`). LDtk draws the layer with `assets/authoring/ldtk-atlas.png`, which has a cell for each tile kind, so levels in the editor look roughly as they do in the game (`057 §1.1`, `§1.4`, `§3.2`). The reader ignores what LDtk writes for auto-layering.

In the `CameraBoundary` layer, 1 marks a tile the camera keeps out of view, and 0 marks a tile it doesn't. The reader rejects any other value (`042 §5.3`).

## Level fields

Each level's `Environment` field gives its room's `RoomEnvironment`, by name. Its `EnvironmentBlend` field gives the width of the blend, as a float (`061 §2.2`, `§3.4`). Its `Area` field gives its room's `Area`, by name (`090 §3.3`). Its `MusicVolume` field gives the room's music volume, as a float from 0 to 1 (`090 §4.3`). The reader rejects a level without any of the four fields, an `Environment` name that isn't a `RoomEnvironment`, an `Area` name that isn't an `Area`, and a volume outside 0 to 1.

## Entities

Entities sit in two layers. The `Entities` layer contains entities with bodies, and the `Control` layer contains control entities. LDtk keeps the two kinds apart by their tags, and the layers exist only to help the editor show the entities. The reader reads both layers the same way. An entity's kind, not its layer, decides whether it has a body (`045 §2.3`).

The kinds are the names in `LdtkEntityName`. Adding an entity to LDtk needs an entry there and a case in `ReadEntity`.

Each world has exactly one `PlayerStart`, which is a control entity in the `Control` layer. LDtk enforces where an entity may lie, not the reader. Each entity definition in `main.ldtk` has an "allow out of bounds" setting, which lets an entity lie outside its level so that it can be placed out of the way. `Trigger`, `Sequence`, `Fanout`, `Once`, `Dialogue` and `Script` have it on. `PlayerStart`, `SavePoint` and `HazardRespawn` have it off, so they must lie inside their level.

Each entity keeps its `iid` as its id (`045 §1.1`). LDtk keeps an iid the same when the entity moves and when other levels change, so game state keyed by the id survives edits to the levels.

Each entity also keeps the place, size and colour of its box in LDtk (`045 §1.1`). The box must be a whole number of tiles in size and sit on a whole number of tiles from the level's corner. The game starts a body with its anchor at the same spot on that box ([models.md](../../../docs/designs/models.md#how-the-game-places-a-model)), and draws the box on the map markers.

## Entity fields and routes

The reader reads these fields by kind:

- `Platform` reads `RangeA` and `RangeB`, its range (`025 §1.1`).
- `VerticalDoor` reads `OpenStop` and `CloseStop` (`049 §1.1`), and `ProximityTurnsOn` (`099 §3.1`).
- `Lampfly` reads no fields.
- `WideLamp`, `SystemConsole`, `ComputerConsole` and `Chest` read `ProximityTurnsOn`. Each becomes a `BackgroundProp` whose `Model` has the same name, so each model of background prop is an entity of its own in LDtk (`099 §5.1`).
- `Trigger` reads `Target` and `Action`; `StartsOn` and `FiredBy` (`052 §1.2`, `§2.2`); `Prompt`, a value of the LDtk enum `Prompt`, read as text with spaces for its underscores (`088 §2.2`); and `MovesWith`, which may have no value (`063 §2.1`).
- `Once` reads `Target` and `Action`.
- `Sequence` and `Fanout` read `Targets` and `Actions`.
- `Dialogue` reads `DialogueFile`, `DialogueTitle` and `Entities` (`043 §1.1`, `063 §3.1`).
- `Script` reads `ClassName` and `Entities` (`056 §2.2`).

A `Trigger` and a `Once` each contain one step, made from their `Target` and `Action`. A `Sequence` or `Fanout` pairs its `Targets` with its `Actions` as steps, and the pair at each index is one step. So the reader rejects lists of different lengths (`043 §1.5`, `045 §3.1`).

A reference reads as the `iid` of the entity it names. Routes name their targets by iid. The reader reads a `TriggerAction` and a `TriggerFiredBy` by name. How garbled a dialogue line is comes from its dialogue file, not from an LDtk field (`044 §3.7`).

## Names

Any entity may have a `Name`, and it is the only field an entity may leave out. A name can't be blank, and it can't start or end with white space (`065 §1.5`).

No two entities in the project may share a name, across all worlds and not only within one (`065 §1.5`). Dialogue files find entities by name, and they belong to the game, not to any one world, so each name must find one entity across all worlds. The reader validates uniqueness after it has read every world.

## Checks left to the world's data

The world's data checks what doesn't depend on LDtk: a box's size, a platform's shape and the routes. The reader reports a failure of those checks as an error in the file (`045 §4`).

## Reading files

The reader doesn't read files itself. The caller passes a function that returns a file's text, and the reader calls it for the project and for each level file. Level files are found relative to the project's folder. The game passes a function that reads through Godot's `FileAccess`, so `res://` paths work. Tests pass one that reads in memory, or one that reads with `System.IO`.

Every broken rule throws an `InvalidDataException`. Its message starts with the path of the file that breaks the rule. For an error about an entity, the message also names the level and the entity's kind, such as a `Trigger`.

`LdtkJsonContext` is a source-generated JSON context. A new field value type must be added to it, or the reader can't deserialize it. The reader reads enums from their names only, and a name that isn't one of the enum's is an error.
