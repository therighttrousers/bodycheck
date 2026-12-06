# `game/bodycheck/shroud/`

Relevant decision records:
- [069: The map shroud](../../../docs/decision-records/069-map-shroud.md)

## What it is

This directory contains `MapShroud`, the shroud over the unvisited rooms of the map. It is one black sheet over the whole world, which the map draws, with a clear patch over each room that the player has visited. How it looks and when a room is visited are in [rendering.md](../../../docs/designs/rendering.md#the-map-shroud).

`MapShroud` is a node that the top-level scene adds to each world. It draws the sheet with `map_shroud.gdshader`, and it is given the play view's area and the map's zoom as functions, so it doesn't depend on the camera. It watches the room that the player's centre is in. The first time a room contains the centre, the node records the visit in the game's state and clears the shroud over the room.

## What it is not for

Lights don't belong here. The shroud doesn't depend on them, and they show in play, which the shroud never does.

What counts as a visit, when it is saved and which rooms the game starts with visited belong to the game's state.

The map's camera and its layers belong to the camera.
