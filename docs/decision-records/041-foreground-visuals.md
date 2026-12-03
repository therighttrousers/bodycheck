# 041: Foreground visuals

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-03, issue #120, random refractive details in the foreground, prompted this. The removal of the vertex snap (`040`) took away what blocked that, because refraction works on any `StandardMaterial3D` again.

Goals: try foreground visuals in play, with a key to turn them off, or to cycle through variants, for comparison; and find out whether they are worth having at all. Neil often finds them annoying as a player, especially when they hide the ground.

Tensions: a foreground layer works well in a game of separate rooms joined by doors, because the view there is always limited, and columns that reach far enough down look as if they connect to something offscreen. In a 2.5D open world, the player may see the same visuals from the room below, where they also have to look plausible. Procedural placement is cheap but may not give plausible results. Placement by artists may give them, with good positioning and enough margin around rooms, but costs more art work.

## 1. Geometry

- [~] 1.1 What the player sees of a room's foreground.

  Superseded in part: Neil prefers a camera clamped by the static tiles to one clamped to rooms. `042` deliberates that camera, with what it means for the foreground (`042 §2.1`). That waits on `042`, which is parked with the camera still clamped to the world's bounding box (`042 §5.2`).

  The camera is 16.1 tiles from the tiles' front faces, with a 50° field of view, 15 tiles high. The view narrows toward the camera: at `f` tiles in front of the front faces, it is smaller by `7.5 f / 16.1` tiles above and below, and by `10 f / 16.1` tiles to each side. Those are about 1.9 and 2.5 tiles at `f = 4`, and 3.7 and 5 at `f = 8`.

  Suppose the camera is clamped to the player's room. Then foreground kept inside that room's rectangle never shows its edges, and never shows from another room. Today the camera is clamped to the world's bounding box, not to the room (rendering's open questions), so this needs that question settled. It also leaves the moment the camera passes from one room to the next.

  Parallax: the foreground moves 1.33 times as fast as the tiles at `f = 4`, and twice as fast at `f = 8`.

## 2. What and where

- [ ] 2.1 Which kinds of visual?

  Options:

  - Refractive details, such as glass, crystals, drops of water and bubbles. These hide less of what is behind them.
  - Solid silhouettes, such as columns, pipes and vines.
  - Both.
- [ ] 2.2 Procedural or authored?

  Options:

  - Procedural, as `RoomNode` already makes the back tiles and the back wall.
  - Authored, from the LDtk room data.
  - Procedural with an authored seed or density per room.
- [ ] 2.3 How to keep the ground visible?

  Options:

  - Keep foreground visuals away from the band the player plays in.
  - Fade what comes between the camera and the player.
  - Rely on refraction to leave what is behind the visuals visible.

## 3. Comparing

- [~] 3.1 The switch.

  Key 2, unused since `040`, turns the foreground off and on, or cycles through variants. Leaning (Neil, with Claude): the switch works through the camera's cull mask, with the foreground on render layers of its own (§4), so that `LookSwitches` needs nothing from `RoomNode`, and so that the switch survives a change of world. Each variant is built up front on a layer of its own, and the key steps through the bits.

  To check: whether a layer hidden from the camera still casts shadows. If it does, the switch changes the light's shadow caster mask too.

## 4. Render layers

- [x] 4.1 Layers by role.

  Decision (Neil): render layers for at least these roles:

  - `Background`: the back tiles and the back wall.
  - `Tiles`: the solid, playable tiles.
  - `Entities`.
  - `Foreground`, perhaps several layers.
  - `Markers`: for the map markers that F2 shows.

  Besides the foreground switch, the layers let the map's zoom show only some layers, and let lights treat layers differently.
- [~] 4.2 Are layers assigned in the editor or at runtime?

  Claude's position: at runtime, by the code that builds each visual, which knows its role. `RoomNode` sets the layers of its multimeshes, and the asset library sets every `VisualInstance3D` in an entity's visual. In the editor, every mesh node in every imported model would need setting, because a node's layers aren't inherited by its children. The tiles are multimeshes built in code anyway.

  Claude also proposes a `RenderLayer` enum in Core's root, like `PhysicsLayer`, with the same names in `project.godot` so that the editor shows them, and a test that checks that they agree.
