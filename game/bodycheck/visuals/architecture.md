# `game/bodycheck/visuals/`

Relevant decision records:
- [012: Subsystems in `BodyCheck.Core`](../../../docs/decision-records/012-core-subsystems.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [057: Tile kinds](../../../docs/decision-records/057-tile-kinds.md)
- [061: Environments per room](../../../docs/decision-records/061-room-environments.md)
- [062: Background layers](../../../docs/decision-records/062-background-layers.md)
- [097: Tables in resources](../../../docs/decision-records/097-tables-in-resources.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)

## What it is

This directory contains the code that makes the world's visuals when a world is built: the visuals of entities, rooms' tiles and map markers, the scenes of environments, and the decorations of rooms.

`AssetLibrary` is the game's asset library. It implements Core's `IAssetLibrary`. It makes the visual for each kind of entity that has one, and some kinds have none. It also makes the visual of each room, the map markers, and the scene of each room environment and of the map's environment.

Supplying visuals through `AssetLibrary` means Core has no knowledge of the game's assets (`012 §3.1`, `020 §2.2`).

The decorators are the other half of this directory. A room's visual is what its environment's decorators make, including its tiles. A decorator adds things to every room of an environment, and the things it adds are generated procedurally from the room. `RoomDecorator` is the base of all decorators. It is a `Resource`, and a decorator's settings are its exported properties. `RoomDecorations` is a node in an environment's scene, named `Decorations`. It lists the environment's decorators.

## What it is not for

The assets themselves don't belong here, since they are content, not code. Neither does code that runs in an entity's scene after the scene has been made. Nor does code that runs every frame, such as code that blends environments while the game is running.

## What it makes

The paths below are in the Godot project, `game/`.

### Tables

`AssetLibrary` loads each table when it first needs it, not when it is created, because a top-level scene creates its library before it runs the pending finalizers, which could race the loading (`097 §1.4`). It then stores the table, so the scenes in it stay loaded.

### Entities

The visual of a `Robot`, `Platform`, `Block`, `VerticalDoor`, `Lampfly` or `PowerCell` is that kind's wrapper scene in `assets/entities/`. The player's block has a wrapper scene of its own, `player_block.tscn`, beside the block's. The platform's, the door's and the player's block's scenes contain the shared face display, `assets/entities/shared/face_display.tscn`.
The table `assets/entities/background_prop_scenes.tres`, a `BackgroundPropScenes`, maps each `BackgroundPropModel` to a `BackgroundPropEntry`, which contains the model's wrapper scene and how to stretch it (`099 §5.3`). The visual of a `BackgroundProp` is the scene of its `Model`. A model that isn't in the table is drawn as a plain box with the size and colour of the prop's box in LDtk, so that a level can use a prop before its model is made.

`AssetLibrary` fits a platform, a door, and a prop whose entry has a `StretchMethod` other than `None`, to the size of the entity's box in code. What such a model must look like is in [models.md](../../../docs/designs/models.md#models-that-stretch).

`PlayerStart`, `SavePoint`, `HazardRespawn`, `Trigger`, `Sequence`, `Fanout`, `Once`, `Dialogue` and `Script` get no visual, so `GetEntityVisual` returns null.

### Tiles

The table `assets/tiles/tile_scenes.tres`, a `TileScenes`, maps every kind of tile except `Empty` to a wrapper scene in `assets/tiles/` (`057 §3.1`, `097 §1.1`). `AssetLibrary` builds one mesh for each tile kind in each layer, and reuses it.

The `Tiles` decorator draws a room's tiles. It draws each kind of tile as two layers: the front tiles, which are the foreground strip's, and the back tiles behind them, which are the background strip's. It chooses each tile's box, and `AssetLibrary` makes the multimesh that draws a layer's boxes. Each tile gets a random depth and is turned by a random quarter-turn, to hide repetition in the art (`020 §2.1`, `057 §2.1`, `§2.3`). Spikes get neither, so that they keep the size and orientation of their mesh. The front tiles are on the `FrontTiles` render layer, which the map draws too.

`StripDarkening` darkens the tiles of the strip that the player isn't in, except that the front tiles are never darkened in the map. The back wall is darkened with the background strip (`101 §3.5`). The front tiles, the back tiles and the back walls each share one set of materials, a `TileMaterials`, so the number of materials to change doesn't depend on the number of rooms.

`SeeThrough` cuts away the front tiles around the player while they hide its whole box from the camera. While the player is in the background, it also stops the front tiles from casting shadows from the player's light. `SeeThroughMaterials`, the `TileMaterials` of the front tiles, has two materials for each surface: a `StandardMaterial3D`, and a pair of shaders that render the same surface and can cut it away. The shaders cost more GPU time even where nothing is cut away, so the tiles use them only while there is a cutaway. The two shaders share `front_tile.gdshaderinc` (`101 §3.1`).

Plants that grow on tiles, such as grass, use the `TileMaterials` of the tiles that they grow on, so they are darkened and cut away with them. A plant's material has a shader of its own, which does both itself: `TileMaterials` sets its uniform `darkening`, and `SeeThroughMaterials` sets the uniforms in `cutaway.gdshaderinc`, which the front tiles' shaders include too.

Since tiles are drawn by a decorator, an environment whose `Decorations` doesn't list a `Tiles` has rooms with invisible tiles.

### Map markers

A map marker is a see-through box with the size and colour it is given. It is on the `InMap` render layer.

### Environments

The table `assets/environments/environment_scenes.tres`, an `EnvironmentScenes`, maps every room environment to its scene (`097 §1.1`). `AssetLibrary` makes each environment from its scene. It turns on `SsrEnabled`, `SsaoEnabled`, `SsilEnabled` and `GlowEnabled` for each environment in code, so that no environment has to remember to turn them on (`061 §1.2`). It makes the map's environment the same way.

### Decorations

Each environment's decorators are in its `Decorations` child, and an environment scene with no `Decorations` has no decorators. `AssetLibrary` reads an environment's decorators the first time a room of that environment is built. It reads them from a copy of the environment's scene, then frees that copy.

`AssetLibrary` puts what each decorator makes for a room under a single node, placed at the room's origin, and the world adds that node. It is an error if a scene's `Decorations` isn't a `RoomDecorations`, or if a `RoomDecorations` lists an empty slot (`062 §3.4`).

`Tiles`, `BackWall`, `GrassBlades` and `Fireflies` are decorators: each derives from `RoomDecorator`. `BackWall` adds a back wall. Its growths are `BackWallGrowth` resources, which it lists in its `Growths` property. `GrassBlades` grows grass on top of the `Grass` tiles. It gets the box of each tile from `Tiles`, so that the grass covers exactly the depth that is drawn. `Fireflies` puts fireflies in the air above the same tiles. It instantiates a scene of particles, and gives it the places in the room where they can appear.

For environments, including decorations, `BackWall`, `BackWallGrowth`, `GrassBlades` and `Fireflies`, see [rendering.md](../../../docs/designs/rendering.md#environments).

## Decorator rules

A decorator must be pure and deterministic, with the limits below, so that it could run in the editor to preview a room later (`062 §3.6`, `§3.7`).

- Its only inputs are the room, its settings, and the visuals that `AssetLibrary` makes.
- It never depends on the scene tree, on the game's state, or on anything that changes while the game is running.
- It produces engine nodes, in the room's coordinates.
