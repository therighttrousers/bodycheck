# 068: What the map draws, and how it looks

Status: closed. What is left is in the open questions of [rendering](../designs/rendering.md#open-questions).

## Context

The inciting event (2026-12-04) was issue #212, "Improve map rendering". The map was the play camera's view, zoomed out over the whole world, with everything in it. The issue asked for two changes:

- Draw the map in an environment of its own, with a backdrop close enough behind the tiles to be lit by the map lights that will make up the anti-shroud (issue #157).
- Draw only the playable layer, which needs render layers.

The map lights don't exist yet.

## 1. The map's look

- [x] 1.1 What does the map draw?

  Options:

  - (a) The front tiles and all entities.
  - (b) The front tiles, the doors and the player.
  - (c) The front tiles only.

  Decision (Neil): (c).

- [x] 1.2 How is the map's own look made?

  Decision (Neil): the map has an environment with a backdrop, and its backdrop cross-fades like any other backdrop while the camera zooms out and in.

  The map's environment is a scene with the same parts as a room's. `EnvironmentMixer` blends it with the weight of how far the view is into the map, so its lights, sky and settings fade with its backdrop (Claude).

- [x] 1.3 What lights the map until the map lights exist?

  Options:

  - (a) Even light everywhere.
  - (b) A placeholder light in every room.
  - (c) Placeholder lights at chosen points.

  Decision (Neil): (a).

## 2. Render layers

- [x] 2.1 When do the camera's render layers switch?

  A layer can't fade.

  Options:

  - (a) At the key press, both ways.
  - (b) When the zoom ends.

  Decision (Neil): the map's layers apply from the key press that opens the map until the zoom back ends.

  Rationale: switching back at the key press made the entities reappear at the start of the zoom in.

- [x] 2.2 Which layers are there, and does something have to be put on a layer to show in the map, or to stay out of it?

  Options:

  - (a) Opt in: `Default`, which the map leaves out, and `InMap`.
  - (b) Opt out: the map draws `Default`, and what it shouldn't show is put on layers such as `Entity` and `Background`.

  Decision (Neil): (a).

  Rationale (Claude): with (a), code assigns the layer to a few kinds of thing, and artists never deal with layers. Forgetting to assign it leaves something out of the map instead of leaking something into it. With (b), every entity, light, effect and decoration has to be assigned.

- [x] 2.3 Where does the code that names and assigns the layers belong?

  Options:

  - (a) In Core, which builds the front tiles and the map markers and assigns their layer.
  - (b) In the game. Core's asset library interface supplies the visuals of the tiles and of the map markers, and the game's library assigns their layer.

  Decision (Neil): (b).

  Rationale (Claude): layers only choose what is drawn, and Core's part in drawing is to say where things are. It also leaves the game free to draw the tiles differently in each environment.

## 3. Blending

- [x] 3.1 Where are the rooms' weights measured?

  The camera travels to the middle of the world as it zooms out, so weights measured at the camera cross rooms' edges. A room with a blend of 0 then switched suddenly halfway through the zoom.

  Decision (Neil): at the centre of the play view.

- [x] 3.2 The sky's light on surfaces lagged behind the blend, which showed as a flash at the end of the zoom out and a darkening just after it. What fixes it?

  Options:

  - (a) Update the sky's light every frame (`Sky.ProcessModeEnum.Realtime`).
  - (b) Stop the map's wall taking ambient and specular light.

  Decision (Neil): (a). It shows no loss of quality, and it fixes everything that the sky lights, not only the wall.
