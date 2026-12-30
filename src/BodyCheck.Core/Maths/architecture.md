# Maths

Relevant decision records:
- [057: Tile kinds](../../../docs/decision-records/057-tile-kinds.md)
- [061: Environments per room](../../../docs/decision-records/061-room-environments.md)

## What it is

This directory contains standard mathematics that the game's code uses. Each piece is self-contained and is a technique with a name in some field, such as physics, signal processing or computational geometry, so its doc comment can say what it is and where to read more about it.

A piece knows about numbers, vectors and grids. It doesn't know about entities, worlds or the engine's nodes. A piece moves here once it is standard and has another use, or plainly will have one.

## What it is not for

- Gameplay rules that happen to be arithmetic, such as a controller's tuning or how an action decides.
- A technique that the game has only one use for and has adapted to that use.
- Anything that Godot's own maths already does, such as clamping, wrapping, interpolating or moving toward a value.

## Random numbers

`Rand` gives random numbers from a string seed, and its sequence for each seed is the same on every run and on every .NET version (`057 §2.4`). It doesn't use `string.GetHashCode()`, which changes from run to run, or `System.Random`, whose sequences aren't guaranteed to stay the same across .NET versions.

Seed each sequence with a string that names the thing being randomised, such as a room and a tile, so that each thing gets its own sequence. `Fnv1a` hashes the seed, and `NextUlong` makes each number from the last with `SplitMix64`. That method is only the finalizer of the SplitMix64 generator, so the output isn't the standard SplitMix64 sequence. The hash is part of every seeded sequence, so changing `Fnv1a` changes all of them.

## Smoothing and springs

`Smoothing` is exponential smoothing. It is the first-order counterpart of a spring. `Spring` is about critically damped springs. Both are given by a smooth time, and both are exact for a step of any length, so the result doesn't depend on how time is split into steps.

A spring's smooth time is about the time it takes a body starting from rest to cover 60% of the way to its goal. The smooth time of `Smoothing` is about the time it takes to cover 63% of the way. The two are close, so a caller can swap one for the other at similar timing.

`Spring.CriticallyDamped` moves a position toward a goal.

`Spring.CriticallyDampedForce` gives the force that makes a body move as a spring does. It is a proportional-derivative controller with critical-damping gains. The force is proportional to mass, so that the motion doesn't depend on mass.

`Spring.SmoothTimeForPeakSpeed` gives the smooth time that makes a body starting at rest, at a given distance from its goal, peak at a given speed. The result depends on both the distance and the speed. The peak comes at half that smooth time.

## Distances to boxes

`Boxes` gives distances to axis-aligned boxes, each given by its centre and half-size. `Distance` gives the distance from a point outside a box to the box, and zero inside it.

`DistanceToTouchCircle` gives how far to move a box from a circle's centre so that the box just touches the circle. A phase uses it to leave its target at the edge of reach.

`SignedDistance` gives the signed distance from a point to a box's edge, as in a signed distance field. It is positive outside the box, zero on its edge, and negative inside it. It sits beside `Distance` so that WorldData can weigh rooms by it (`061 §2.3`). It is continuous across the edge, so callers can blend by it as well as compare it with a threshold.

## Grid queries

`GridSpace` does for a grid of unit cells what the engine's space queries do for bodies, but with nothing in the scene. Tiles are an example of such cells. A predicate says which cells block a query.

So far, `GridSpace` has one query, `CastRay`. It walks a segment through the cells with Amanatides and Woo's traversal and returns the point where the segment first enters a blocking cell. It doesn't test the cell that contains the start point, so the caller must check that cell itself.

Two more grid queries belong here: casting a moving box, and finding the cells that a box overlaps. Moving and sliding, built on those queries, belong to a controller. Grid algorithms that aren't physics, such as thinning, don't belong in `GridSpace`.
