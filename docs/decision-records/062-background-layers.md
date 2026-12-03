# 062: Background layers

Status: open. Still to settle: a cave's backdrop (§2.9, put off), the horizon behind a fade (§2.14, an option filed), the back wall's look (§3.1, to tune by eye), previewing decorations in the editor (§3.7), and the leanings in §2.3, §2.5 and §4.

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event, on 2026-11-12, was issue #202, background layers, which follows per-room environments (`061`). An environment's background is either a procedural sky or a colour, and anything fancier was left to background layers (`061 §1.3`). Separately, `RoomNode` used to draw a back wall with holes behind the tiles. That wall has been gone since `057`, and what replaces it is open (`057 §2.2`).

Goals: Artists control the background art and make it in the Godot editor. Under this goal, nobody sets LDtk fields or paints tiles in LDtk for background art (Neil), because fields are abstract and tiles are a poor fit for visuals that aren't tiles. Also, a team of one, plus kids working very part-time, must be able to keep up with the art effort (Neil). A procedural background, like the back wall was, may be the better trade.

Tensions:

- Levels are authored in LDtk and read at runtime (`000 §1.2`), so the Godot editor shows nothing of a room. Art placed by hand therefore needs a guide to where the tiles are, which may mean a build step, or reading LDtk in the editor.
- The camera is a perspective camera. At `b` tiles behind the tiles' front faces, a screen shows about `15 (16.1 + b) / 16.1` tiles of height, and a layer at that depth moves at `16.1 / (16.1 + b)` of the tiles' speed. For example, at `b = 16`, the screen shows 30 by 40 tiles, and the layer moves at half speed.
- The camera boundary keeps outside space out of view only at the front faces (`042 §5.3`), so a deep layer shows past the edges of its room, and shows from neighbouring rooms.
- Dithering in the colour pass may end up on or off; Neil hasn't decided (2026-11-12).

## 1. Two kinds of background

- [x] 1.1 What does "background layers" cover? Claude said it covers two different things, and depth decides between them:
  - **Backdrop:** far away, about the mood of the place rather than particular tiles, such as sky, distant machinery, mountains or haze. It belongs to an environment.
  - **Set dressing:** close behind particular tiles, such as a pipe run behind this corridor or a window there. It belongs to a room.

  Deep layers placed per room would be visible from neighbouring rooms, shifted by parallax, and would have to cover about twice the area of a room at `b = 16`. Shallow layers stay about inside their own room. What shows of a neighbouring room's shallow layers through an opening is really there, so shallow layers need no fade.

  Decision (Neil): treat the two separately.

## 2. Backdrops

- [x] 2.1 Where do backdrops live? Decision (Neil): in the environment's scene. That scene already brings along anything it contains besides its `WorldEnvironment` and `Lighting` (`061 §1.1`), so a backdrop is made and tuned in the editor. Also, the amount of art scales with the number of environments, not of rooms.
- [x] 2.2 How do backdrops move? Decision (Neil, with Claude): a backdrop follows the camera with a parallax factor instead of being placed in the world, so that it has no edges to hide and needs no guide. A node script on each layer does the parallax movement, so that the artist sets the factor in the editor.
- [~] 2.3 Render layer. Leaning: `Background`, as listed by `041 §4.1`, so that the map's zoom and the debug views can leave backdrops out.
- [x] 2.4 Fading backdrops as environments blend. Each environment's scene stays in the tree while it has weight (`061 §4.1`), so its backdrop shows along with it, and has to fade according to the weight.

  Decision (Neil): the fade is not done by a dissolve in the Bayer pattern of the colour pass (`061 §5.1`), because fading mustn't need dither, or require changing `mode_x.gdshader`, while it is undecided whether dither stays on.

  Options:
  - A. Transparency. Each layer's material receives the weight as its alpha. Where backdrops of two environments overlap, they sort by depth, or by a render priority set per layer. It is cheap. The colour pass then quantises the mix.
  - B. Fade into the mixed sky. Each layer's colour moves toward the sky's colour according to its weight, and the layer stays opaque. It needs no sorting and reads as haze. But the opaque layer of a heavier environment still hides that of a lighter one, so the two backdrops pop where they overlap.
  - C. A wipe by position. Each backdrop is cut off where its rooms end, with a soft edge, like the weights themselves (`061 §3.1` E). Parallax makes "where its rooms end" hard to define for a layer at depth.
  - D. A swap where the weights cross a half. It is free, but it is a pop.

  Claude leaned to A, which fades most like a crossfade and has no sorting problems among layers that are flat and parallel.

  Decision (Neil): A, transparency.
- [~] 2.5 What is a layer? Leaning: for 2D art, a textured quad at some depth behind the tiles; for 3D, a model. The quad suits pixel art and the placeholders (§2.6).
- [x] 2.6 Placeholder backdrops. They must have licences that allow us to use them, and must be credited in `ACKNOWLEDGEMENTS.md`. Candidate sources (Claude):
  - Kenney's background packs (CC0).
  - OpenGameArt's parallax backgrounds, many of which are CC0 or CC-BY.
  - Free packs on itch.io, whose licences vary from pack to pack.
  - Poly Haven's skies (CC0), which are panoramas and would need a sky layer rather than a quad.
  - Simple shapes made in Blender, which suit the look and need no credit.

  Decision (Neil, 2026-11-13): two packs from OpenGameArt, mountains and clouds for the outside, and a cave pack for later. They are credited in `ACKNOWLEDGEMENTS.md`.
- [x] 2.7 Parallax by depth (2026-11-13), refining §2.2. Each layer is a flat picture at a real depth behind the tiles, instead of being moved by a factor set by hand. So the perspective camera provides the parallax, `16.1 / (16.1 + b)` of the tiles' speed at depth `b`, and layers receive the environment's fog.

  A layer is a quad whose material maps the picture using world triplanar mapping, so the picture stays fixed in the world. A script, `BackdropLayer`, moves the quad with the camera so that it stays in view: across, up and down, or both. A horizon, such as mountains, follows only across. The layers sit under a `Node3D` named `Backdrop` in the environment's scene.

  Decision (Neil): he built the mountains of the outside this way.
- [x] 2.8 Sorting. Claude had expected parallel layers to sort by depth, because the camera never turns. But with a perspective camera, Godot sorts transparent things by their straight-line distance from the camera (`render_forward_clustered.cpp`, `_fill_render_list`), so a near layer far above or below the view sorts behind a deeper layer on the view's axis. Sorting by the transform's origin instead of the AABB's centre makes no difference for a quad.

  Options were render priorities set by hand on the materials, or having each layer offset its sort, each frame, by the difference between its distance and its depth along the view.

  Decision: the offset. `BackdropLayer` sets it, so nobody sets anything by hand.
- [ ] 2.9 What does a cave's backdrop show? Many parallax backgrounds, such as the dungeon placeholder with its stalactites and stalagmites, are drawn only for scrolling across, with a ceiling and a floor. But the camera can also go any distance up or down, so nothing can hang from a ceiling or stand on a floor (Neil). Options (Claude):
  - Mostly darkness and fog, with a few faint features, seen through the holes of the back wall; the back wall (§3) carries the shapes of the cave.
  - Art that tiles both ways and has no up or down, such as rock, veins, roots and crystals.
  - A strip repeated up and down, so that each repeat reads as another gallery.
  - Ceilings and floors as room dressing (§4).

  Put off (Neil, 2026-11-15): it needs art, either found or made.
- [x] 2.10 Filtering. Decision (Neil): linear, the material's default, for now, without lining up texels with screen pixels.
- [x] 2.11 Repeating rather than following (2026-11-15), superseding the axes of §2.7. Following the camera on an axis doesn't change what is seen, because the picture is fixed in the world; it only keeps the quad in view. What does make a difference is whether the picture repeats along the axis. Neil found that he wanted to follow on both axes, and that he couldn't place the mountains well in y.

  Decision (Neil): a layer states with `RepeatX` and `RepeatY` whether its picture repeats across and up and down. On a repeating axis, the quad covers the view, is sized from the camera's field of view, and moves with the camera. On a non-repeating axis, it retains its authored place and size. A layer that repeats on neither axis, such as a single cloud, is an ordinary quad.
- [x] 2.12 Local UVs. World triplanar mapping needed very small UV scales, which the inspector rounds to two significant digits (Neil). Also, the scale and offset had to be worked out again, or found by eye, every time a quad was moved or resized (Neil).

  Decision (Neil): a layer is authored as an ordinary quad, using the mesh's UVs, placed and sized so that it shows one copy of the picture. In the game, `BackdropLayer` copies the layer's mesh and material, turns triplanar mapping off, and sets the UVs' scale and offset each frame. So the picture's copy stays where it was authored, and is repeated along the repeating axes. Quads that don't cover the view are retained, for clouds. Repeating the quads themselves instead of the texture, perhaps using models, is left until it is needed.
- [x] 2.13 The backdrop's anchor. The scene's origin was the world's origin, which is at the edges of the lowest and leftmost rooms, so adding a room far below moved the outside's horizon (Neil). Options:
  - The centre of the box around all of the environment's rooms, set once at load.
  - An anchor per room, blended by the rooms' weights; this slides the backdrop across the blend band.
  - A crossfade between copies.
  - Moving the anchor only on entering the environment; this keeps state from frame to frame, which goes against `061 §3.1`.

  Leaning (Neil, with Claude): the centre of the shared box, to start with. Rooms of one environment that are far apart, such as outside rooms near the top of the map, can use an environment of their own, which is an inherited scene.

  Decision (Neil, 2026-11-15): the centre of the shared box is good enough for now. Whether anything more elaborate is wanted is an open question.
- [ ] 2.14 The horizon behind a fading backdrop. While a backdrop fades, the sky's horizon shows through it. It is to be fixed last in the PR (Neil). Options were to render each environment to a texture and combine the textures, or to fade only the lighter environment's backdrop, with the heavier one's opaque behind it.

  Tried (2026-11-15): each backdrop being as opaque as its weight relative to the heaviest environment's weight, so that the heaviest one is opaque. Rejected (Neil): the horizon shows when the departing environment's weight is low, not the arriving one's. With opacity relative to the lightest's weight instead, the lightest pops out rather than fading. Softer minimums and maximums aren't worth pursuing. Neil also rejected an opaque deepest layer in each backdrop, which wouldn't help, and a sky without a horizon.

  Filed as an option (Neil, 2026-11-15), too complicated for now: render each environment's backdrop, in front of that environment's own sky, into its own viewport, with a camera that copies the game's camera. Draw the resulting images behind the world, mixed according to the weights, such as with a sky shader. Each environment could then have any sky, because skies would no longer be mixed property by property (`061 §1.3`). Also rendering depth, written by the compositing shader, would keep features that read depth, such as fog, working, with the fog settings mixed as they are now. The run-time cost is an extra pass at low resolution for each environment in a blend. The cost to build is keeping the cameras in step within a frame, following the resolution switch, and the compositing.

  Meanwhile (Neil): use transitional environments, or geometry that hides the sky and the backdrops between environments.
- [x] 2.15 A line along an edge that doesn't repeat (2026-11-15). The texture must repeat, and the mountains picture's bottom row is opaque. So, with nearest filtering, a line popped in and out along the quad's top edge: pixels on the edge whose V lands a hair below 0 wrap around to the bottom row. Options:
  - Pull the UVs in by half a texel on the axes that don't repeat.
  - Shrink the quad by part of a pixel.
  - A shader that repeats on one axis and clamps on the other; it would replace `StandardMaterial3D`.
  - Fix it in the art, with a transparent row below the opaque one.

  Decision (Neil): the half-texel inset. It fixes the problem for every picture, at the cost of a stretch of one texel across the quad. Also decided (Neil): `RepeatY` is on by default, because layers usually repeat both ways.

## 3. The back wall

- [~] 3.1 What replaces the back wall (`057 §2.2`)? Decision (Neil): it is procedural, as the old one was, spreading out from the solid tiles and having holes in it, so that no room needs art of its own. Still to decide are its parameters, such as its mesh or material, its density and its depth.

  Refined (Neil, 2026-11-15): it spreads only from `Ground` tiles, because a back wall of grass makes no sense. It is not in every environment: there is none outside (but see §3.8), and perhaps none with holes in an industrial one.

  The wall's parameters are those of §3.5. Their values are the old wall's, to be tuned by eye:
  - It starts as the `Ground` tiles and grows 3 times.
  - In each growth, each tile grows into each neighbour with a chance of 0.4.
  - It stays within the room.
  - It is drawn with the ground's mesh, darkened by 0.6.
  - Each tile is 1 deep.
  - Each tile is from 1 to 1.75 behind the tiles' front layer, in four steps.
  - Each tile is turned by a random quarter-turn.

  The old wall's 0.45 was not a chance: it was a threshold on a sum of sines, which isn't uniform.
- [x] 3.2 Where do the back wall's parameters live? Decision (Neil): in each environment's scene, so that an artist tunes them in the editor, and so that a cave's wall can differ from a facility's.
- [x] 3.3 When to do it? Decision (Neil, 2026-11-15): now, issue #208.
- [x] 3.4 Decorations per environment (Neil, 2026-11-15). The back wall is one case of something an environment adds, procedurally, to each of its rooms. For example, a cave could add stalactites and stalagmites, in front of the tiles as well as behind them; these don't belong outside.

  Decision (Neil): the generators live in the game, not in Core, in a directory of their own, for now `game/decoration/`, until issue #210 reorganizes `game/`. `RoomNode` gets what the generators make through `IAssetLibrary`, for each room, from the room's environment.

  Claude said that a generator is a decorator: a `Resource` whose exported properties are its settings. An environment's scene lists its decorators in a node named `Decorations`, which only contains them. The asset library reads each environment's list once, and requests from each decorator the decoration of its room.
- [x] 3.5 The back wall's settings, as a decorator's settings (§3.4). Decision (Claude, with Neil), the settings are:
  - the kind of tile it spreads from;
  - the kind of tile whose mesh draws it;
  - how many times it grows;
  - the chance of growing;
  - how much darker it is;
  - its depth and unevenness.

  A chance of 1 leaves no holes near the tiles, for an industrial wall.
- [x] 3.6 What may a decorator depend on (Neil, with Claude, 2026-11-15)? These rules are so that a decorator can later run in the editor (§3.7), at little cost now.

  A decorator is pure and deterministic: it depends only on the room, its own settings and the asset library's meshes, never on the scene tree or the game's state. It receives Core's `IAssetLibrary`, or a smaller interface extracted from it, then or now, rather than the game's library. What it makes is in the room's coordinates, and is built out of the engine's own nodes. Its random numbers are seeded by the room's name and the tile's place within the room, not within the world, so that moving a level in LDtk keeps its decoration, and keeps anything placed by hand around the decoration (§4.2).
- [~] 3.7 Previewing decorations in the editor. Decision (Neil) on what "tweaking the output" means: tuning the decorators' settings, and adding models on top in a room's scene (§4.2). It never means editing what a decorator makes, which would need baking it into the scene, and then regenerating would fight against hand edits. There is little decorating that can't be done by tuning settings and adding models (Neil).

  Leaning (Neil): the decorators become `[Tool]` scripts, and a room's scene shows a preview of its decorations beside the guide of §4.3 B.

  Not now: decorating comes near the end of development, when changing a room's layout a lot is hard, even if no work is lost (Neil).
- [x] 3.8 A back wall outside (Neil, 2026-11-15), refining §3.1. The wall grows only into empty tiles, so a wall spreading from `Ground` stays out from behind the grass. And the outside has a wall too, which grows up and down only, with a chance of 0.8 (§3.9). Rationale (Neil): to cover the transition between the outside and the dark cave, so that most of the environments' crossfade happens while the player can't see the sky.
- [x] 3.9 Growing further in one direction than another (Neil, 2026-11-15). At the cave's entrance, the outside's wall must grow up and down, or further up and down than across.

  Decision (Neil): a wall has a list of growths. Each growth has the kind of tile it spreads from, its directions, how many times it grows, its chance, and its own random numbers. The wall is whatever any of the growths covers. A growth's directions are bit flags (up, left, down and right), which Godot exports from a C# `[Flags]` enum as a checkbox for each one. The mesh, the darkening and the depth remain properties of the wall, so that a tile covered by two growths is drawn once.
- [x] 3.10 The transition into the dark cave (Neil, 2026-11-15), refining §3.8. After tuning by eye, the outside's wall grows up and down with a chance of 1, so that it has no holes near the ground. A new environment, `OutsideToDarkCave`, is the dark cave with the outside's wall. It is for the room between the two, so that the sky doesn't show through the room's wall while the environments crossfade.

## 4. Set dressing placed by hand

- [x] 4.1 When to do hand-placed set dressing? Decision (Neil): later, when a particular room needs more than the back wall gives, such as for a story beat. Until then, the background consists of backdrops (§2) and the back wall (§3).
- [~] 4.2 Where does set dressing live? Leaning (Neil agrees, 2026-11-15): an optional scene per room, such as `assets/rooms/<world>/<level>.tscn`. The game adds it at the room's anchor, so that moving a level in LDtk moves its dressing along with it. With the anchor at the room's bottom-left, growing a level to the right or up leaves the dressing in place. But growing it to the left or down shifts the dressing, and nothing detects this. A room's scene could also turn off the back wall for that room.
- [~] 4.3 The guide in the editor. Options:
  - A. LDtk's own image export. LDtk writes a PNG of each level when it saves. A small GDScript tool node in the room's scene shows the PNG on a quad that is at the tiles' plane, is the level's size, and is at the room's origin. There is no build step, and no Core in the editor. It is flat, but the silhouette of the solid tiles is most of what placement needs. To check: LDtk's image export setting and what it writes.
  - B. A C# tool node. It reads `main.ldtk` with `LdtkReader`, draws the tiles as `RoomNode` does, at their real depth, with a preview camera at the game camera's distance, and reads the file again when it changes. To check, with a spike: whether the editor unloads the game's assembly cleanly after a build. Libraries that cache types, possibly `System.Text.Json`, can stop the unloading, and the editor then needs to be restarted.
  - C. A build step. An MSBuild target, after the build, writes the rooms as Godot scenes, so that the editor's build button rebuilds them. It means writing Godot's scene format by hand, running Core outside the engine, and having generated files that either come out the same on every build (for CI's no-changes check) or are ignored by Git.

  Leaning (Claude): A first; B if placement needs the tiles' depth; C only if both A and B fall short.

  Leaning (Neil, 2026-11-15): B, which can also show the room's decorations (§3.7).
