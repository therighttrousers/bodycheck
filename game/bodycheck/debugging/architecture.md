# `game/bodycheck/debugging/`

Relevant decision records:
- [008: Telemetry, and a debug overlay drawn at the window's resolution](../../../docs/decision-records/008-telemetry-and-overlay.md)
- [058: A map of where the camera may be](../../../docs/decision-records/058-camera-map.md)
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)

## What it is

The directory contains tools that draw over the game. The tools are for debugging, tuning and playtesting. They are `DebugOverlay`, `CollisionDebug`, `CameraDebug` and `ErrorOverlay`.

## What it is not for

Tools for judging the rendering don't belong here. Nothing that a player sees in a release build belongs here.

## The tools

### Keys and pausing

`CameraDebug`, `DebugOverlay` and `CollisionDebug` set themselves to process while the tree is paused. `ErrorOverlay` sets no process mode and has no per-frame processing. The rendering switches also process while the tree is paused.

Every key is an action of the debug input context, which is enabled in every mode. The top-level scene handles F1, F2 and the 2 key, and these keys do nothing while the tree is paused. `CollisionDebug` handles F4 itself and `DebugOverlay` handles F3 itself, so those two keys work while paused.

The top-level scene keeps whether `CameraDebug` and the map markers show as it loads worlds. `DebugOverlay` and `CollisionDebug` are children of that scene rather than of a world, so each keeps its own visibility.

### `CameraDebug`

F1 shows `CameraDebug`, which shows how the player's camera is framed. It is used to debug and tune the framing, and the painting. It draws the world's `CameraMap` on a quad behind the front layer of the tiles.

It draws three points: the wanted point, the view's centre as framed (the target), and the goal that the framing moves that centre toward. The camera rig reports these points to telemetry every frame. The points are drawn through the tiles.

Each world gets its own `CameraDebug`, and each one is given the map of the camera rig's framing. The map's texture is made the first time the view shows (`058 §2.3`).

### Map markers

F2 shows the world's map markers.

### The debug dialogue

The 2 key shows the debug dialogue, `assets/dialogue/debug.dialogue`, starting from the title `start`. It is shown through Core's `DialogueRunner`, the same way a level's `Dialogue` entity shows dialogue. Because of this, it plays in a cutscene and queues behind any dialogue already presented.

A message is printed once the code awaiting the dialogue has resumed. The dialogue's lines include a wait, a change of speed, two garble tags, and responses whose branches join again.

### `DebugOverlay`

F3 shows `DebugOverlay`, which shows the frame rate, the frame times and the telemetry values. It explicitly excludes frequently changing values that are hard for humans to interpret (such as `PredictedVelocity`), and values that are visualized in other overlays (such as `CornerCorrection*` and `Camera*` values). It is drawn at the window's resolution (`008 §2.3`).

### `CollisionDebug`

F4 shows `CollisionDebug`, which shows the game's collisions the way Godot does when visible collision shapes are turned on. Every enabled collision shape is shown as Godot's own debug wireframe, a mesh added to the shape, so that bodies can be compared with their models.

Every contact point is shown as a small diamond, in Godot's colour for contacts, drawn through the bodies. The contacts shown are those of all bodies that report contacts. Every entity reports its contacts, so a contact between two entities appears as one point on each. Godot's own drawing of contact points can't be used, because the engine doesn't expose its API for those points to scripts.

While showing, it reads the shapes and contacts from the engine every frame. While not showing, it doesn't process.

### `ErrorOverlay`

`ErrorOverlay` shows errors in files that the playtester edits, such as maps and configurations. The error appears at the bottom of the window. It too is drawn at the window's resolution.
