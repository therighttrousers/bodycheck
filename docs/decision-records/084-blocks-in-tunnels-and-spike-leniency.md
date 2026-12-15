# 084: Blocks in tunnels, and spike leniency

Status: closed. 1.4 moved to the open questions of [movement.md](../designs/movement.md#open-questions).

## Context

The inciting event (2026-12-14) was preparing for the next playtest. It is hard to push a block through a tunnel one tile high, and the first and simplest puzzle, in `MainElevators`, has such a tunnel. There is no floor just past the tunnel's mouth, so the block tips over the edge as it leaves, and its corner jams against the tunnel's ceiling. Running at the block again and again pushed it through in the end, but that isn't good gameplay.

Goals:

- A block can be pushed through a tunnel or a shaft one tile wide without a fight.
- Blocks stay simple, and behave the same everywhere.

Anti-goals:

- Rules in the physics for special situations. The player's friction and drive needed such rules, and they took a long time to get right (`027`, `032`).

## 1. Fitting blocks through tunnels and shafts

- [x] 1.1 Should blocks be smaller than a tile?

  A block with a half size of 0.48 instead of 0.5 could always be pushed through the tunnel easily. Its knock-on effects, found by reading the code:

  - Width: a block on a spike tile leaves 0.02 of the spikes uncovered on each side. The player standing against the block then overlaps a spike tile by more than the contact tolerance, and so is on the spikes. With a full-size block, this happened only when the player ran into the block fast enough to sink into it.
  - Height: a block that fills a pit one tile deep sits 0.04 below the floor, which leaves a lip on the far side. A player standing on a block jumps from 0.04 lower, or 0.08 lower on two blocks.
  - The block's model stays a full tile, so it would overlap what the block touches.
  - Blocks have room in shafts one tile wide, so they can come to rest off center there.

  Decision (Neil): no, blocks stay a full tile. A full tile is simpler. And in play, spawning the smaller block under the player in a shaft one tile wide and one tile deep made the player stick against the shaft's corner, which doesn't happen with a full-size block. Spike leniency (§2) doesn't need smaller blocks to motivate it.

- [x] 1.2 Should a block that touches tiles on opposite sides be kept level, by locking its rotation and turning it back to the nearest quarter-turn?

  Decision (Neil): no. It wouldn't work after the block rotates 90 degrees, and it would be a rule in the physics for a special situation, which this record's anti-goals rule out.

  Also rejected for that reason: making only the block's height smaller, which would fix tunnels but not shafts, and makes a pit's lip; and a lower center of mass or more angular damping, which would make jams rarer, not impossible, and change how blocks feel everywhere.

- [x] 1.3 What should be done about the tunnel in `MainElevators`?

  Decision (Neil): change the level, so that its puzzle doesn't need a block pushed through a tunnel one tile high.

- [ ] 1.4 Can a block enter tunnels and shafts more easily without changing its size?

  Not tried yet. Options:

  - (a) Rounded or bevelled corners on the block's collider, so that a slightly tilted block slides past the edge of an opening instead of catching on it. A capsule can't make this shape: it is rounded about one axis only. Godot's Jolt rounds a box by its `Shape3D.Margin`, but caps the margin at `jolt_physics_3d/collisions/collision_margin_fraction` times the shape's shortest side. The project sets that fraction to 0.005, so a block's corners round by about 0.004 tiles, and raising it would round every box, tiles and the player included. A `ConvexPolygonShape3D` with bevelled corners changes only the block, and is the simpler experiment.
  - (b) Corner correction for blocks. `CornerCorrectionAction` works for any body, so a block could be nudged into an opening it nearly meets. Blocks have no controller yet.

  Neither makes room for a full-size block to tip inside a tunnel one tile high, so neither fixes a jam at a mouth with a drop past it. A block has also stuck at a tunnel's mouth with no drop just past the entrance, and these might help with that.

## 2. Spike leniency

- [x] 2.1 Should the player be able to overlap a spike tile a little without standing on it?

  Options:

  - (a) A wider tolerance in the spike test: a box that overlaps a spike tile by no more than the leniency doesn't count as on it.
  - (b) A spike tile counts as covered when a block resting on it covers most of it.

  Decision (Neil): (a), the simpler one, as the feature `SpikeLeniency`.

- [x] 2.2 How large is the leniency?

  Decision (Neil): 0.25 tiles. In the placeholder spikes' model, the first spike's tip is 0.25 tiles from the tile's edge, and that model is probably closest to the final one, so this is not expected to change.

- [x] 2.3 When does the leniency apply?

  In play, the player could stand on the corner of a spike tile at a ledge, with nothing else under it.

  Decision (Neil): only while the player also stands on a body, such as a block, or on a solid tile that isn't spikes. A player that stands on nothing else is on the spikes however little it overlaps them.
