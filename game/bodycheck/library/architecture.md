# `game/bodycheck/library/`

Relevant decision records:
- [012: Subsystems in `BodyCheck.Core`](../../../docs/decision-records/012-core-subsystems.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [057: Tile kinds](../../../docs/decision-records/057-tile-kinds.md)
- [061: Environments per room](../../../docs/decision-records/061-room-environments.md)
- [062: Background layers](../../../docs/decision-records/062-background-layers.md)

## What it is

This directory contains `AssetLibrary`, the game's asset library. `AssetLibrary` implements Core's `IAssetLibrary`. It makes the visual for each kind of entity that has one, and some kinds have none. It also makes the visuals of rooms' tiles and the map markers, and supplies the mesh for each kind of tile, the scene of each room environment and of the map's, and the decoration of each room.

Supplying visuals and tile meshes through `AssetLibrary` means Core has no knowledge of the game's assets (`012 §3.1`, `020 §2.2`).

## What it is not for

The assets themselves don't belong here, since they are content, not code. Neither does code that runs in an entity's scene after the scene has been made.

## What it makes

The paths below are in the Godot project, `game/`.

### Entities

The visual of a `Robot`, `Platform` or `Block` is that kind's wrapper scene in `assets/entities/`. The visual of a `VerticalDoor` is a box the size of the door's body. The door's look is built in code, and its sounds are a `CueSounds` with placeholder sounds.

`PlayerStart`, `Respawn`, `Trigger`, `Sequence`, `Fanout`, `Once`, `Dialogue` and `Script` get no visual, so `GetEntityVisual` returns null.

### Tiles

`AssetLibrary` maps every kind of tile to a wrapper scene in `assets/tiles/` (`057 §3.1`). It builds the mesh for each combination of tile kind and darkening once, and reuses it.

Each layer of a room's tiles of one kind is one multimesh. The back tiles use a darkened mesh, so that they look set back behind the front tiles. The front tiles are on the `InMap` render layer.

### Map markers

A map marker is a see-through box with the size and colour it is given. It is on the `InMap` render layer.

### Environments

`AssetLibrary` makes the scene of each room environment from `assets/environments/`. It turns on `SsrEnabled`, `SsaoEnabled`, `SsilEnabled` and `GlowEnabled` for each environment in code, so that no environment has to remember to turn them on (`061 §1.2`). It makes the map's environment the same way.

### Decorations

Each environment's decorators are in its `Decorations` child, and an environment scene with no `Decorations` has no decorators. `AssetLibrary` reads an environment's decorators the first time a room of that environment is built. It reads them from a copy of the environment's scene, then frees that copy.

`AssetLibrary` puts what each decorator makes for a room under a single node, and `RoomNode` adds that node. It is an error if a scene's `Decorations` isn't a `RoomDecorations`, or if a `RoomDecorations` lists an empty slot (`062 §3.4`).
