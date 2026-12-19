# Environments

Relevant decision records:
- [061: Environments per room](../../../docs/decision-records/061-room-environments.md)
- [062: Background layers](../../../docs/decision-records/062-background-layers.md)
- [068: What the map draws, and how it looks](../../../docs/decision-records/068-map-rendering.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)

## What it is

This directory contains `EnvironmentMixer`, which draws the environments of a world. It also contains `BackdropLayer`, which is one layer of the backdrop of an environment. What an environment is, is explained in [rendering.md](../../../docs/designs/rendering.md#environments).

## What it is not for

The scenes of the environments are content, so they do not belong here.

What each room of an environment is decorated with does not belong here, because decorators add it to each room.

## The mixer

`EnvironmentMixer` contains every environment that the rooms of a world use, and the map's environment. It gets the scene of each environment from the asset library. It leaves the `Decorations` of a scene where they are, because `Decorations` contains only data.

The mixer blends these environments according to where the play view is, and how far the view is into the map, so that the look changes smoothly across the edges of rooms and into the map. Going back undoes a change of look exactly (`061 §3.1`).

## Weights

The mixer works out the weights each frame, from the centre of the play view in the plane of the world (`061 §3.2`). The mixer's caller reports that centre. It stays put while the camera shows the map, so that zooming out and in doesn't cross the edges of rooms (`068 §3.1`).

Each room's weight at that point comes from the world's `RoomWeights`, which WorldData's doc describes, because the music blends by the same weights (`091 §1.1`). The weight of an environment is the sum of the weights of its rooms, so the environments' weights add up to 1 (`061 §3.3`, `§3.4`).

A level sets the width of each of its rooms. The default width is 6 tiles. `Outside` and `OutsideToEntrance` use 10 tiles, `TestingOutside` uses 0, and the other levels use the default.

The map's environment has the weight that the mixer's caller reports as the map amount, and the rooms' environments are scaled to share the rest (`068 §1.2`).

## Scenes, lights and visibility

The scene of every environment stays in the scene tree. The energy of each light in a scene's `Lighting` is scaled by the weight of that environment. A scene whose weight is zero is hidden (`061 §4.1`).

## The mixed environment

The mixer frees the `WorldEnvironment` of each scene, so the mixer's own `WorldEnvironment` is the only one. The mixer has its own `Environment`, which is copied from the first environment. The sky of that `Environment` is a `ProceduralSkyMaterial` that also belongs to the mixer. The mixer blends both the `Environment` and the sky material one property at a time, and only the properties whose values differ between the environments. Floats, colours and vectors are blended according to the weights. Every other kind of value is taken from the environment with the most weight. The mixer sets these properties only when the weights change (`061 §4.2`).

## Backdrops

A `Backdrop` is optional in the scene of an environment. Before the backdrop enters the scene tree, the mixer shifts it in x and y by the centre of the box around the environment's rooms, or around all the rooms for the map's environment, adding this to the position the scene gives it (`062 §2.13`).

The mixer sets the `Transparency` of every `GeometryInstance3D` under a `Backdrop` to 1 minus the weight of its environment. `Transparency` is used because it fades the geometry whatever its material is (`062 §2.4`).

Each layer of a backdrop is a `BackdropLayer`. It moves with the camera to cover the view only along the axes on which its picture repeats, `RepeatX` and `RepeatY`. Along any other axis it keeps its authored place and size. How a `BackdropLayer` behaves is described in [rendering.md](../../../docs/designs/rendering.md#environments).

The mixer's sky updates the light it casts every frame, because the sky changes during a blend (`068 §3.2`). The mixer puts every light and piece of geometry of every environment on the `InMap` render layer, so that the map draws them while it fades (`068 §2.2`).

## Pausing

The mixer keeps processing while the tree is paused, as the camera does, so that the look still blends while the map zooms. The layers of the backdrops also process while the tree is paused, because they inherit this from the mixer.

## Open questions

The default width of 6 tiles was chosen without any play. It is still to be tuned by eye (`061 §3.3`).
