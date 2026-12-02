# `game/bodycheck/decoration/`

Relevant decision records:
- [062: Background layers](../../../docs/decision-records/062-background-layers.md)

## What it is

This directory contains the decorators. A decorator adds things to every room of an environment, and the things it adds are generated procedurally from the room. `RoomDecorator` is the base of all decorators. It is a `Resource`, and a decorator's settings are its exported properties.

`BackWall` is one example: a decorator that derives from `RoomDecorator` and adds a back wall. Its growths are `BackWallGrowth` resources, which it lists in its `Growths` property, so `BackWallGrowth` belongs with `BackWall` in this directory.

`RoomDecorations` is a node in an environment's scene, named `Decorations`. It lists the environment's decorators.

For environments, including decorations, `BackWall` and `BackWallGrowth`, see [rendering.md](../../../docs/designs/rendering.md#environments).

## What it is not for

Things that depend on the scene tree don't belong here. Nor do things that depend on the game's state, or things that change while the game is running.

## Decorator rules

A decorator must be pure and deterministic, with the limits below, so that it could run in the editor to preview a room later (`062 §3.6`, `§3.7`).

- Its only inputs are the room, its settings, and the meshes of Core's `IAssetLibrary`.
- It never depends on the scene tree or on the game's state.
- It produces engine nodes, in the room's coordinates.
