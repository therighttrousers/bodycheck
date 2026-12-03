# 045: Control entities in the world

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

Work started on issue #159 (2026-11-04), in which the level reader learns the LDtk layout of `043`: the `Control` and `Entities` layers, and the control entities `Trigger`, `Sequence`, `Fanout`, `Dialogue`, `Script` and `Respawn`. Those control entities' routes name their targets by LDtk's `Iid`. How does a `World` store them, so that routes can be checked once, when the world is built, and run without lookups?

What was there:

- `World.EntityConfigs` was one list of every configuration, room by room, and `World.Respawns` was the respawns among them.
- `WorldNode` builds an entity for each configuration but a respawn's, and `WorldNode.EntitiesOf` pairs its i-th entity with the i-th configuration. So a respawn listed before a body shifts every body after it by one. A level lists its bodies before its control entities, so a world of one level is safe, but in a world of several, one level's respawn comes before the next level's bodies. Nothing has hit this yet, since tests and probes use text rooms.
- Only a respawn has an `Id`.
- Routes in LDtk: a `Trigger` has a `Target` and an `Action`. A `Sequence` and a `Fanout` have two arrays, `Targets` and `Actions`, which LDtk can't pair (`043 §1.5`).
- In LDtk, each entity has a tag, `Character`, `Prop` or `Control`. Each layer accepts only some tags, so the editor excludes control entities from the `Entities` layer and bodies from `Control`.

The goals:

- Routing at run time is a direct call, with nothing looked up.
- Every check that doesn't depend on the source of the data is an invariant of `World`, whatever its source.
- `043`'s load-time checks are met: each target's kind responds to its action (`§1.3`, `§1.4`), the arrays are the same length (`§1.5`), and there are no cycles (`§1.6`).

The record was closed on 2026-11-04. Outcomes are in the architecture docs of Core, `WorldData`, `Levels` and `Simulation`.

## 1. Identity

- [x] 1.1 Every configuration has an `Id`, not only a respawn, because a route's target may be a body, such as the door. (Claude, agreed by Neil)

  From LDtk the `Id` is the entity's `Iid`. In a text room it is the room's name and the entity's place, as a respawn's is now.

## 2. How the world holds them

- [x] 2.1 Two lists replace `EntityConfigs` and `Respawns` (Claude, agreed by Neil). `World.Bodies` contains the configurations that build an entity, in the order they are stepped. `World.Controls` contains the rest. There is also a lookup from id to configuration.

  `EntitiesOf` then lines up with `Bodies` by construction. What uses `Respawns` takes `Controls.OfType<EntityConfig.Respawn>()`, so the world has no second source of them.

- [x] 2.2 `Controls` is a list, in the order of the rooms and then of each room's own, so that whatever goes through the control entities each tick, such as polling triggers for touches (`043 §4.2`), does so in a known order. (Neil asked; Claude, agreed by Neil)

  Neil: there is a good chance that we test containment ourselves rather than rely on `body_entered`, and a deterministic order is a reason to (`043 §4.1`, option (b)).

  If the engine finds the overlaps, the order in which triggers fire is still ours, as long as each trigger is queried in turn. The order of the bodies within one trigger's overlaps is the engine's. That doesn't matter while only the player sets a trigger off (`043 §4.3`).

- [x] 2.3 Does the reader check that an entity is in the layer for its tag, with bodies in `Entities` and control entities in `Control`? The editor enforces this by tag. (Claude proposed the check.)

  Decision (Neil): no. Layers are visual aids, not constraints. The reader reads the entities of both layers alike. An entity's kind, not its layer, says whether it has a body.

## 3. Routes

- [x] 3.1 A route is a list of steps, each a pair of a target and an action: `Step(TargetId, Action)` (Claude, agreed by Neil). The reader checks that `Targets` and `Actions` are the same length and pairs them. A `Trigger` has one step. A `Sequence` and a `Fanout` have a list of steps.

- [x] 3.2 A step names its target by id, not by a reference to its configuration (Claude, agreed by Neil). `MovedBy` copies every configuration into the world's coordinates, so a reference would be to the copy in the room's coordinates, and ids keep the data plain.

- [x] 3.3 `Simulation` resolves each step's id once, when it builds the world, to whatever runs the action: a body's controller or a control entity's runner. Running a route is then a direct call. (Claude, agreed by Neil)

## 4. Invariants

- [x] 4.1 `World`'s constructor checks the routes, as it already checks player starts and overlaps (Claude, agreed by Neil): ids are unique, every target is in the world, its kind responds to the action, and there are no cycles. The reader wraps the `ArgumentException` with the project's path, as it does now.

  A target in another level of the same world is allowed, since a world is one space. A target in another world isn't found, so it is rejected.

- [x] 4.2 Other checks to move from the reader into `World`, or into `Room`, which checks what is true of one room. (Neil asked; Claude)

  The checks fall into four sorts, with Neil's decisions:

  - Checks of LDtk's format stay in the reader: the JSON version, multi-worlds, sizes and places in whole tiles of 16 pixels, depth 0, layers that cover their levels, the length of the IntGrid, and positions and pivots of two numbers.
  - A world with no levels is also rejected by `World`, as having no rooms. The reader's check goes, because LDtk doesn't allow a world with no levels (Neil tried it).
  - Checks of a configuration, whatever its source, move to `Room`, so that text rooms' platforms are checked too: a platform's width is positive, its height is 1 tile, and its two ends are different cells.
  - Some things nothing checked. `Room` checks that every entity's box has a positive size. That an entity's box is inside its room is not checked, because LDtk lets some kinds be outside their level, and the control entities but `Respawn` are marked so, to be placed out of the way.

- [x] 4.3 Where the pieces go (Claude, agreed by Neil).

  The table of the actions each kind responds to (`043 §1.4`) is in `WorldData`, beside `EntityKind`. It is a switch over every kind, so that a new kind without an entry is a warning. A test checks that each kind's list is either `Default` alone or a list without it.

  `TriggerAction` is in the root, because configurations in `WorldData` contain it, and the interface for running an action, in `Entities` (`043 §3.2`), takes it, and neither uses the other. `TriggerAction` retains LDtk's name, since the reader reads it by name.

## 5. Not in this issue

- 5.1 That a `Dialogue`'s file contains its title (`044 §5.2`) waits for the dialogue backend. A `Script` is read and rejected as not yet supported, since the slice doesn't use one.
