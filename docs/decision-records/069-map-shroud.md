# 069: The map shroud

Status: closed. What is left is in the open questions of [rendering](../designs/rendering.md#open-questions).

## Context

The inciting event (2026-12-05) was issue #157, "Investigate: map shroud": hide the unexplored parts of the map. [068](068-map-rendering.md) had given the map an environment of its own, and [061 §4.3](061-room-environments.md) had recorded that the world's own lights would reveal the map.

Goals (Neil):

- Level designers don't have to place lights, or triggers that turn them on.
- Players don't have to jump around a room to reveal it.

Further goals (suggested by Claude, agreed in principle by Neil):

- The shroud doesn't reveal what the player couldn't have seen.
- A revealed area stays revealed, as far as the last save point.
- The map can later show three states: unknown, mapped (dim) and visited.
- A save survives edits to the levels.
- The shroud reads when the world is tiny on the map (the expected worst case is a world of 640x480 tiles, about half a pixel per tile), and survives the colour pass.
- Little cost in play, and code that is small and testable.

The first design was lights: each room had lights that flickered on when the player entered it, the map had no other light, and a lit room was a revealed one. Neil tried it, and found that the lights lifted the shroud almost perfectly. He then separated the two, for two reasons:

- A room in the outdoor environment shouldn't have lights, but needs its shroud lifted.
- Neil imagines small robots with spotlights that flicker on, rise and hover near the ceiling when the player comes near. They would show that the player brings light and life wherever they go. They couldn't light the map.

## 1. The shroud

- [x] 1.1 How is the map shrouded?

  Options:

  - (a) The lights of rooms light the map, which has no other light.
  - (b) The lights in play, and on the map the same lights' pools painted into a texture.
  - (c) Godot's lightmap baking.
  - (d) A texture over the whole world, with an alpha channel that the game writes to as the player enters rooms.

  Decision (Neil): (d). The shroud and the lighting are separate things.

  Rationale: (a) tied the shroud to lights that some rooms shouldn't have, and to a limit of clustered elements that a large world would pass. (c) can't bake while the game runs. (d) has no limit, can't leak and costs one texture upload for each room entered (Claude).

  The texture has one texel for each tile, with linear filtering, and is black or clear. It is on a render layer that only the map draws.

- [x] 1.2 What clears a room's shroud?

  Options: the player entering the room; the player coming near it; the room's tiles having been on screen.

  Decision (Neil): the player entering the room.

  Claude took "entering" to be the player's centre being inside the room.

- [x] 1.3 What does the game's state record?

  Decision (Claude): the names of the visited rooms. LDtk keeps level names unique in a project, and a name survives moving or resizing a room.

  A save is written only at a save point ([065 §2.1](065-persisted-game-state.md)), so a save keeps the rooms that were visited then (Neil).

- [x] 1.4 A visit clears the whole room. What about a secret area that the camera boundary walls off?

  Options: a secret is a room of its own; the shroud skips what the boundary walls off.

  Decision (Neil): a secret is a room of its own, to start with.

- [x] 1.5 Does the shroud fade in and out with the map's zoom, and so can it be part of the map's environment?

  The question came from the shroud appearing at once when the map opens, over the part of an unvisited room that the player was looking at.

  Options:

  - (a) No fade. The shroud covers the unvisited rooms from the first frame of the zoom.
  - (b) The shroud's opacity follows the zoom, the way the environments fade. The map's environment could then hold it.
  - (c) The shroud fades with the zoom only inside the area that the play view shows, and is opaque elsewhere.

  Decision (Neil): not (b). Claude built (c). Neil found that the play view disappearing entirely looked wrong, so the shroud only dims the play view, to half opacity at most. This also tells the player that what is unshrouded there is provisional. Whether it reads that way to someone else is for playtesting.

  Rationale: Claude built (b) first, and Neil tried it. While the zoom is under way the shroud is partly clear, so opening the map and closing it again shows parts of unvisited rooms that the player has never seen. Pressing Tab repeatedly shows more. Raising the opacity to a power below 1 so that it fills in earlier lessened this without ending it. The environment mixer fades its environments with the zoom in this way, so the shroud can't be part of the map's environment. It is a node of its own, for as long as it must be opaque from the start.

- [x] 1.6 Does the map need antialiasing?

  Decision (Neil): no.

  Rationale: it was thought that antialiasing would be needed to show a world of 640x480 tiles, at about half a pixel per tile. Rendering that many tiles at 320x240 left the rooms too small to make out, even with antialiasing, and 320x240 tiles is as far out as the map should go. At that size a tile is one pixel.

- [x] 1.7 The play view dims the shroud over the rectangle that the play camera shows at the plane of the tiles' front faces. A camera that looks in perspective sees more of what is farther away, so at the screen's edges it also draws parts of back tiles and backdrops outside the rectangle, and the shroud over them stays fully opaque. Does that matter?

  Decision (Neil): no. He judged it in play, and it makes no difference. The map draws only front tiles.

## 2. Left open

- [ ] 2.1 The shroud's edge. Neil found the entrances to unvisited rooms easy to spot with a hard edge, and wanted to try a blur for its look. The shroud blurs the edge across about 1.5 tiles, by shrinking its image to two thirds with a cubic kernel and stretching it back with linear filtering. Neil set the amount by eye, and found it good at every size that the map zooms to.

- [ ] 2.2 A bought map that shows an area dimly.

- [ ] 2.3 Lights that the player brings, such as the robots with spotlights. They need models, a placement algorithm and controllers, and they show in play and not on the map.
