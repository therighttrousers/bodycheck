# 078: Tile colliders as one surface mesh

Status: closed.

## Context

The inciting event (2026-12-12) was Neil's report, ahead of a new round of playtesting, that the player still meets ghost collisions. They happen when the player slides up or down against a wall, usually after a jump. `001 §1.2` saw the same thing, a landing on a seam partway down a wall, and left it open, with one concave mesh made of the exposed tile faces as the candidate fix.

The tiles were boxes, merged along rows first, all shapes of one static body. So every seam that the merge leaves is horizontal and ends on a wall.

Goal: no ghost collisions on the tiles' surfaces, with nothing else about how bodies meet tiles changed.

## 1. Tile colliders

- [x] 1.1 Is the cause the seams between tile boxes?

  Measured (Claude, 2026-12-12): the player ran at a wall for 0 to 12 ticks and jumped, holding jump for 1 to 24 ticks, then slid along the wall until it landed, 240 jumps in all. Each tile row of the wall was its own box. A ghost collision was counted when the player touched a floor or ceiling while in the air. With boxes, 12 of the 240 jumps caught: 4 on a floor and 8 on a ceiling, every one on a seam, and mostly in the tick when the player met the wall. The player then overlaps the wall by one tick's closing distance, which reaches past the corner of the next box along the wall.

  No body uses continuous collision detection (`028`), so the engine's continuous detection plays no part.

- [x] 1.2 What do the tile colliders become?

  Options:

  - (a) Boxes, merged differently. Splitting an L-shaped region into boxes always leaves a seam that ends on a flat face (`001 §1.2`).
  - (b) Overlapping boxes, chosen so that each straight run of a wall, floor or ceiling is one box's face. A box that covers one run still ends partway along another run that meets it at a corner, so seams remain.
  - (c) One concave mesh, made of the exposed tile faces, with each straight run of faces that point the same way as one rectangle. A flat surface then has no seams.

  Decision (Claude, during implementation): (c), which `001 §1.2` proposed. With the mesh, none of the 240 jumps caught. The seam, corner, drop and landing probes print the same numbers with the mesh as with boxes, and every test passes.

- [x] 1.3 What about a body inside the tiles?

  A mesh is a surface with no inside. The engine collides with each triangle from the outside only, so a body that starts wholly inside tiles isn't pushed out, and a body that starts partly inside is pushed out only through the face that it crosses. With boxes, the engine pushed such a body out through the nearest face.

  Decision (Claude, during implementation): accept it. Nothing in play places a body inside tiles: the player's block is placed where `RoomToMove` finds room, and doors, which hide in tiles, don't collide with them (`049 §1.1`). One test room placed the two-tile-tall player in a one-tile-tall room, so the player started half in the ceiling, and the room is now two tiles tall.
