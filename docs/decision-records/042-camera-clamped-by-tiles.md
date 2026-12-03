# 042: The camera clamped by tiles

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The deliberation of foreground visuals (`041 §1.1`) incited this on 2026-11-03. The camera is clamped to the bounding box of the world. The leaning answer was to clamp it to the player's LDtk level (`010 §2.3`). Neil prefers a camera clamped by the static tiles; then there are no rooms for the camera to pan between.

Goals:

- When the player moves a little, the camera's target should move only a little.
- The player can't see far past a wall, floor or ceiling into the area beyond it, unless there is an opening.
- Both axes are treated the same way.
- Today, the framing that the clamp starts from is a fixed offset above the player. Later, it may have offsets of either axis that come from areas laid out in LDtk. The clamp shouldn't care where the framing comes from.

One tension is space that is narrower than the view: a corridor 4 tiles high shows about 5 tiles past its floor and its ceiling, whatever the clamp does.

## 1. The algorithm

- [x] 1.1 What counts as solid for the camera?
  - (a) The tiles as they are. A one-tile hole in a ceiling then lets the view through.
  - (b) Blurred and thresholded, proposed by Neil. Each tile's value is a weighted average of its neighbourhood, rounded to solid or empty with a bias, and stored as a grid of booleans.
  - (c) A density, proposed by Neil. Each tile's centre is a kernel with finite support, and the density at a point is the sum of the nearby kernels, so it varies smoothly between tiles.
  - (d) A morphological closing (a dilation followed by an erosion), proposed by Claude. It fills holes and gaps up to a chosen size without moving the edges of large shapes. Blurring and thresholding does much the same, but its bias moves the edges and rounds corners.

- [x] 1.2 What limits the view?

  Option (a), proposed by Neil with 1.1 b or c: march from the player toward the intended target and stop where it is solid. This limits the centre of the view, not the view's edges. With a ceiling 5 tiles above and the target 3 tiles up, nothing stops the march, and the top edge of the view, 7.5 tiles above its centre, is 5.5 tiles past the ceiling. The march works if it tests the view's edges instead of its centre.

  Option (b), proposed by Claude: bounds on each edge. From each empty tile, a line goes up, down, left and right to the first solid tile. Each edge of the view may reach at most a margin, such as one tile, past that solid tile, so that the face of the wall shows. On each axis, the target is the intended framing clamped to the bounds. Where the bounds are closer together than the view, the target is centred between them.

- [x] 1.3 Smoothness.
  - (a) No smoothness of its own; the camera's damping smooths the target in time. With a binary grid, the point where a march stops can jump by a tile when the player moves a pixel, and can flicker when the player stands at the boundary.
  - (b) A density (1.1 c). The stopping point moves smoothly most of the time, but still jumps where a march only grazes a bump in the density. A fixed step of 0.5 tiles quantises the stopping point, unless the crossing is found between the last two samples.
  - (c) A Lipschitz envelope of the bounds, proposed by Claude and computed once, when the world loads. Each upper bound becomes `min over y of (bound(y) + k d(x, y))`, the largest function under the bound that changes by at most `k` per tile. Lower bounds are treated the reverse way. `d` is the distance through empty tiles, so that the two sides of a thin floor don't affect each other. It requires one pass, like Dijkstra's. The target can't change faster than `k` times the player's movement, the view never passes the raw bounds, and the camera starts to rise before the player is under a shaft.

- [x] 1.4 Combining the options.

  Claude said the options for 1.1 and 1.3 aren't exclusive: a closing or a blur decides what counts as solid, edge bounds limit what is seen, and an envelope makes the bounds smooth. Comparing them in play could use a switch that cycles between variants.

  Decision (Neil): a closing (1.1 d), edge bounds (1.2 b) and an envelope (1.3 c), with no switch.

  It was built in `CameraBounds` as follows. The area outside the world's rooms is solid too, so the view stays out of the space between rooms as well as outside the world. The closing's radius is 1 tile, which fills gaps up to 2 tiles wide. The margin is 1 tile. The slope `k` is 1, so where a bound limits the view, the view moves no faster than the player. All three (radius, margin, slope) are to be tuned in play.

  The bounds are sampled by bilinear interpolation between the centres of tiles, so that the target moves smoothly within a tile too. For the interpolation near walls, solid tiles next to empty ones get values from their empty neighbours. In a passage up to 2 tiles wide, the closing can have filled the player's tile. Where it has, the walls are the edges of that tile itself, so the view is centred on the player there.

  Claude found while testing that the envelope by itself already limits what a hole shows: a hole `w` tiles wide lets the view up by at most about `k w / 2` tiles. The closing therefore adds less than expected: one tile, for a hole one tile wide.

## 2. Foreground

- [ ] 2.1 With bounds that have a margin `m` past walls, and a view `f` tiles in front of the front faces of the tiles, the view stops `7.5 f / 16.1 - m` tiles short of the wall's surface vertically, wherever the clamp holds. With `m = 1`, foreground more than about 2.2 tiles in front is never seen over rock, from either side, so its ends can run into walls. The exceptions: the bounds come from straight lines from the player, so rock in the corners of an L-shaped cave can be in view; and space narrower than the view shows past its walls.

## 3. Where it lives

- [x] 3.1 The rig's clamp is in `CameraRig`, in the game. The precomputed field needs only the world's tile grid and isn't simulation. The options were to put it in the game, beside the rig, or in a new Core subsystem, if tests need it there.

  Decision (Neil): the game, beside the rig. The game's tests can reach it.

## 4. Playtesting the first version

Neil reported these from play (2026-11-03), each with Claude's diagnosis from the code.

- 4.1 There is nowhere to look up or down and see more. Diagnosis: the look moves the wanted framing, but the same bounds clamp it, and most places have a floor or ceiling within reach of the view.

- 4.2 Gaps should open the view, not close it. Near a hole in a ceiling, the player should see the other side. Over a floor with repeated one-tile gaps, the player should be able to look down to see below them.

- 4.3 Walking right, the camera moves up and down a lot with variations in the floor and ceiling. Diagnosis: each vertical bound comes from the single column straight above or below the player, so each step in the floor or ceiling moves the bound. The envelope lets the bound move a tile for each tile walked.

- 4.4 The view reaches through the walls of rooms, although outside the rooms was already solid for the camera. One cause found: a solid tile next to an empty one gets its neighbour's value plus `k`, which loosens the bound by up to a tile near walls, so the view can reach 2 tiles past a wall. Another: a room lower than the view has to show past its floor and ceiling; an example is `Clot`, which is 12 tiles high.

- 4.5 Distant features move the camera too much. Standing 4 tiles from an overhang and jumping shifts the camera almost a tile away from the overhang. Standing 15 tiles away, where the overhang can't be seen, does the same. Diagnosis: the envelope carries a low bound across empty space at a slope of 1, so an overhang 15 tiles away still caps the bound 15 tiles higher than the overhang, whether or not it would show.

- [x] 4.6 What to do next?
  - (a) Patch the first version: an opening of the empty space in place of the closing; the fix of 4.4; a gentler slope and a cap on how far the envelope reaches; and a looser bound while looking. Claude said that 4.3 and 4.5 come from bounds taken from single lines and spread by the envelope, so patches only make those problems smaller.
  - (b) Base it on what the view shows, proposed by Claude. Each frame, find which tiles near the player the player can see: empty tiles in a line of sight from the player, through empty tiles, and the solid tiles next to those, which are wall faces. Everything else is hidden, including everything outside the rooms. Then choose the centre of the view by trading the hidden area it would show against its distance from the wanted framing: `hidden(c) + λ |c - wanted|²`. The hidden area in a rectangle is exact and cheap to get from a summed-area table of the hidden tiles, interpolated bilinearly. A soft minimum over candidate centres, which is the average weighted by `exp(-cost / T)`, moves smoothly as its inputs change. There is nothing to precompute. The costs are that there is no hard limit on what the view shows, and that there are two new constants, `λ` and `T`, to tune.
  - (c) In addition to (b), hide what the player can't see when drawing, such as by darkening hidden tiles. It is the only option that stops a room lower than the view from showing its neighbours (4.4).

  Option (b) answers the reports as follows:

  - 4.1: looking moves the wanted framing, or raises `λ`, and the view follows as far as it shows little that is hidden.
  - 4.2: a hole or gaps let the line of sight through when the player is near them, so what is beyond them isn't hidden.
  - 4.3: a step in the ceiling changes the hidden area by one column out of 20, so it moves the view a little.
  - 4.4: the view avoids showing what is behind walls, though a room lower than the view still shows past them.
  - 4.5: features count only by how much of them would be in view, so an overhang that wouldn't show has no effect.

  Decision (Neil): (b), with (c) as a follow-up if (b) works out. Computing (c) could also give the shroud over the parts of the map that the player hasn't seen yet. This decision supersedes 1.1, 1.2, 1.3 and 1.4. `CameraFraming` replaces `CameraBounds`.

- [x] 4.7 How hidden is a tile?

  Claude built it by detour, not by line of sight: how much longer the shortest path from the player to the tile, through empty tiles, is than a straight line. By line of sight, a hole one tile wide shows only a narrow cone, so the view, which can only show whole rows, would hardly rise under the hole. By detour, the space beyond a nearby hole or gap is only a little hidden, while the space beyond a wall, reached only the long way round or not at all, is fully hidden.

  As built, paths go into solid tiles but not out of them. Each step from one solid tile to the next counts 6 tiles, so rock behind a face is hidden after a tile or two. A solid tile next to an empty one is a face of that space and is no more hidden than the least hidden of its empty neighbours, so the far side of a ceiling shows when the space above it shows. Outside the rooms is fully hidden, and no path goes through it. Paths start from the empty tiles around the player, each at its straight-line distance, and use the grid's straight and diagonal steps, so distances change smoothly as the player moves, and open space has no detour.

  A detour under 4 tiles hides nothing, one over 14 hides fully, and between them the hiding is linear. `λ` is 0.5 and `T` is 1. Candidate centres are 0.5 tiles apart, up to 8 tiles from the wanted framing. All of these are to be tuned in play.

  Measured in a 40x40 room split by a ceiling two tiles thick with a hole one tile wide, looking up, with the wanted centre at 15: under the hole, the centre of the view reaches 14.8, through to the room above; 4 tiles from the hole, 12.5; 8 tiles from it, 12.2; and 20 tiles from it, 12.1, with the top of the view just past the face of the ceiling. It costs about 0.76 ms a frame in Debug.

  Tests check the goals of 4.2, 4.3 and 4.5, and that the view doesn't go far past a ceiling that has no opening. In the tests, over a bumpy floor under a bumpy ceiling, the view moves up and down less than a quarter of a tile.

## 5. Playtesting the second version

- 5.1 Neil reported these from play (2026-11-03), with Claude's diagnosis.

  The view pans prettily, but too fast. Raising the follow damping isn't an option, because much above 0.15 seconds, the camera can't keep up with the player in the fall in `Drop_1`. Raising `λ` to 2 makes the pans shorter, and so slower in all, and Neil likes that. But then the view shows about 5 tiles past the outer wall of a room. Diagnosis of the trade-off: each tile the view moves away from a wall hides one less column of 15 hidden tiles, or row of 20, against `2 λ` times its distance from the wanted framing. So the view stops `15 / 2λ` tiles from the wanted framing sideways and `20 / 2λ` up and down, and one constant sets both how far reveals pan and how much shows past walls. At `λ = 0.5`, that stopping distance is past the reach of 8 tiles, so the default tuning goes as far as it can.

  With the default tuning, a player at the bottom of a pit 4 tiles deep is out of view, and at 3 tiles deep, only the player's head shows. Diagnosis: the rock round the pit is hidden and the air above it isn't, so the view rises. Nothing in the cost is about where the player is, and a higher `λ` hides the problem only by accident.

  Claude considered two fixes: a pull that is quadratic up to a knee and linear past it, so that small reveals move the view a little and walls move it a lot; and a steep cost on views that bring the player within a margin of their edges.

- [x] 5.2 Neil decided to back up, because the algorithm is hard to understand, and the fixes make it more so; and because however intuitive it becomes, it will have edge cases that level designers have to work around, and the workarounds are likely to be arcane and brittle.

  Decision: park the second version on the branch `camera-framing`, and go back to the camera clamped to the bounding box of the world until the camera is taken up again.

- [x] 5.3 What can a level designer give that limits the view easily?

  Neil proposed a layer in LDtk where designers paint outside tiles. Painted tiles count the way outside the rooms does. The camera trades how much of them its view shows against its distance from the wanted framing, as in the second version, but with no paths. The field doesn't change while playing, so a summed-area table of it is computed once, when the world loads.

  Claude said most of the second version's problems came from hiddenness that changes as the player moves, so this proposal removes those problems rather than simplifying them. The view depends only on where the wanted framing is, as with a soft clamp, so reveals don't pan. `λ` can stay low, so painted tiles act nearly as a hard limit. Rock round a pit isn't painted, so it doesn't push the view. The soft minimum and the bilinear reads of the table, which make it smooth, carry over.

  Claude also gave points to watch for: space narrower than the view still shows painted tiles on both sides, which drawing could hide (4.6 c); and where two painted areas leave a gap between them, the view may lean one way and then the other as the player passes. Claude suggested where the table would live: beside the rig, as in 3.1, unless the map's zoom or its shroud needs it too.

  Decision (Neil, 2026-11-07): the painted layer, `CameraBoundary`. It is an IntGrid in which 1 marks a tile for the camera to keep out of view. It is read into each `Room` and merged into the `World`, as the tiles are. The camera counts the painted tiles and everything outside the rooms alike. The view may show a margin of 1 tile of them at each edge, so that the face of a painted wall shows, given that designers paint it, in `Testing`, on the walls' own tiles. Painted tiles act almost as a hard limit. Neil expects to tune both the constants and the painting, and hopes the natural way to lay out levels sets the constants more than the reverse.

## 6. The painted boundary, as built

- 6.1 Claude built this in `CameraFraming`.

  The cost of a candidate centre is the area of boundary in its view, with the view shrunk by the margin on each side, plus `λ` times the candidate's squared distance from the wanted framing. The soft minimum weights each candidate by `exp(-cost / T)`. `λ` is 0.25 and `T` is 0.5, so that the pull alone weights candidates like a Gaussian of width `sqrt(T / 2λ)`, which is 1 tile. So away from the boundary, the centre is the wanted framing; near it, the view eases away over about 2 tiles. Each row or column of boundary in view costs 13 to 18 tiles of area, many times `T`, so the view stops at the margin. Measured with the wanted framing up to 14 tiles past a painted ceiling: the top of the view is at most at the margin.

  The candidates are on a lattice fixed in the world, 0.5 tiles apart. On a lattice centred on the wanted framing, as in the second version, a wall's sharp edge sweeps across the candidates as the framing moves, and switches each off almost at once, so the view moved in small steps, up to 6 times as fast as the framing. With the lattice fixed in the world, each candidate's area stays the same and only the pull moves, smoothly, so the view never moves faster than the framing. A 1-tile lattice jumps a tile. The cost of the fixed lattice is that the view stops up to a step short of the margin, by an amount that is fixed for each wall.

  The candidates reach the view's half size plus 6 tiles from the wanted framing on each axis. 6 tiles is as far as the framing goes from the player, so that a view that shows the player is always a candidate. With a fixed reach of 8 tiles, as in the second version, a view whose wanted framing was further past the boundary gave up and jumped through it, as happens at the edge of the world, or when looking up under a low ceiling.

  It costs about 0.65 ms a frame in Debug. The summed-area table is computed when the world loads, and is padded by 64 tiles of boundary beyond the world. In space narrower than the view, moving the view swaps boundary on one side for boundary on the other at no cost, so the view follows the wanted framing there, until the space would start to leave its view. It doesn't centre on the space.

- [ ] 6.2 To tune in play: `λ`, `T`, the margin, the player's margin, and the painting in LDtk. Neil's thing to watch for: where two painted areas leave a gap of 4 or 5 tiles between them, such as a short passage from one room to the next, whether the view pans smoothly as the player goes through.

- 6.3 Neil playtested this (2026-11-07). It works well against the world's concave boundary. There were two bad cases, both in `TestingGaps`, a room 13 tiles high, under `TestingShafts` and beside `TestingDrop`; in both, the player was off-screen. Standing near the ceiling, the camera pans up into `TestingShafts`. Standing at the bottom right, it pans up and right into `TestingDrop`, through an opening.

  Claude's diagnosis: `TestingGaps` is lower than the view less its margins, so every view in it shows at least 2 rows of boundary. The band between it and `TestingShafts` is 2 rows thick too, so a view that straddles the band costs no more, and the wanted framing, 3 tiles above the player, wins the tie. `TestingDrop` is higher than the view, so a view in it shows no boundary at all, which outweighs the pull of being 8 tiles from the wanted framing. The cost counts how much boundary is in view, not what the boundary hides.

- [x] 6.4 The player always in view.

  Neil's choice: candidates only where the view shows the player. Claude built it so that the candidates are the lattice's points in a box round the player: the view's half size less 1 tile on each side, so that the whole player shows. Neil proposed 19x14 tiles, with the player's centre half a tile in from the edges. 1 tile in shows the whole 2-tile player, and costs less of a look up than more would. Each candidate is weighted by how much of its lattice cell is in the box, so candidates fade in and out as the player moves, and the view moves no faster than the player. The box replaces the reach of 6.1. The view can't leave the box.

  Measured: in the case of `TestingShafts`, the view now follows the wanted framing, 3 tiles above the player, since the costs tie; it still shows the room above through the band. The box truncates the pull's Gaussian on the side away from the player, so a full look up in open space reaches 5.29 of its 5.625 tiles. It costs about 0.21 ms a frame in Debug.

- [x] 6.5 Painted tiles hiding what is behind them.
  - (a) Visibility from the player, proposed by both Neil and Claude: each frame, in a window round the player, count what painted tiles hide from the player as boundary. Only painted tiles block, so designers stay in control. To be smooth, visibility must be fractional, because tiles that flip between hidden and shown as the player moves would make the view jump, as in the second version. Neil's way to compute it was colliders for the painted tiles on a physics layer of their own, with ray casts, and shape casts, `CastMotion` with spheres of several sizes centred on the player, for fractional visibility; the camera could move in `_PhysicsProcess`. Claude's way was rays marched through the painted grid in C#, from several points on the player, with no colliders and no call into the engine for each ray. Neil said visibility alone wouldn't help the case of `TestingDrop`, which the player sees through an opening.
  - (b) Regions, proposed by Claude: connected areas of unpainted space, found when the world loads, with every area but the player's counted as boundary. As painted, `TestingShafts` and `TestingGaps` connect through `TestingDrop`. Neil suggested a second value in `CameraBoundary` for the open space between levels, so that each level is surrounded by 1 where the player shouldn't see through it and 2 where the player should.
  - (c) Keeping the view's centre on the player's side of the boundary. It only half works: a centre just under a band still shows the band and the room above.
  - (d) A layout rule: rooms at least as high as the view, or bands between rooms thicker than half of the view. Its drawback is that the level design bends to the tuning.

  Decision (Neil, 2026-11-08): (a), with soft visibility in the end, computed in C# on the grid, not with the physics engine. Designing levels with it in mind should be intuitive: "the camera doesn't go through this boundary" guides where to paint. Hard visibility comes first, to see exactly how it goes wrong, if it does, such as under a band of alternating painted and unpainted tiles between two stacked rooms. Regions stay in reserve.

- 6.6 Neil tuned it in play (2026-11-08) to `λ` 0.5 and `T` 5, and said that these work "just like I expect a camera to work". There were a couple of quick pans he didn't like; those are for editing the painting, after visibility. `PlayerMargin` stays at 1 tile, untuned.

  Claude measured the following. The pull's Gaussian is about 2.2 tiles wide, so the view eases away from the boundary over about 3 tiles, and a row of boundary costs only a few times `T`. The view still stops within the margin: with the wanted framing's top 6 tiles past a painted ceiling, the view's top is 0.6 tiles past it. The box of 6.4 trims the wider Gaussian on the side away from the player, so in open space, the 3-tile lift comes out at 2.7, and a full look up or down at 4.4 of its 5.6 tiles.

- 6.7 Hard visibility, as built by Claude. Each frame, every tile that a candidate's view could show is tested. A tile is hidden if it is boundary, or if the line from the player's centre to the tile's centre crosses a boundary tile. The line is walked tile by tile, as in Amanatides and Woo's traversal. A summed-area table of what is hidden is computed for that window each frame, in place of the table of 6.1.

  Measured walking 20 tiles under a band 2 tiles thick that lies between a space 11 tiles high and open space above, with the player 2 tiles under the band:

  - Solid band: the view stays below the band, its top within the margin, and moves no faster than the player.
  - Band of alternating painted and unpainted columns: the view's centre moves between 16.31 and 16.36, in jumps up to 4.6 times as fast as the player. The jumps happen as the cones of sight through the holes sweep the space above.
  - Solid band with a hole 1 tile wide: the centre moves between 16.21 and 16.30, in jumps up to 4.7 times as fast.

  The jumps are small, since a band 2 tiles thick lets only steep, narrow cones through. It costs about 0.31 ms a frame in Debug at 4:3, and 0.44 at 16:9.

- 6.8 Neil playtested hard visibility (2026-11-08). The camera stays in good positions, but the quick pans are worse, and there is hardly anywhere to look up or down. It develops the problems of the first version (4), though not as badly, because in the first version valid positions were defined by the tiles, and here they are defined by the painted boundary. It was parked on the branch `camera-visibility`, unmerged.

  Neil proposed backing out and trying something very different: a map, computed when the world loads, of where the view's centre may be, found by morphological thinning of the painted boundary. This was deliberated in 058.
