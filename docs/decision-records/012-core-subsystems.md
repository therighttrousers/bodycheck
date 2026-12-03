# 012: Subsystems in `BodyCheck.Core`

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-17, issue #38 prompted this. `BodyCheck.Core` is a flat directory of 16 files in one namespace, and it will grow. We want it to stay easy to find our way around, and we want some constraints on where new code goes.

Goals, from the issue:

- Core is to be split into subsystems, each in a subdirectory of its own, something like a separate library.
- Cross-subsystem references are to be kept light, with no circular dependencies between subsystems.
- A subsystem may depend on Core's root, which depends on no subsystem and contains what is shared, such as utilities and constants.
- Each subsystem, and the root, has an `intent.md` that states what it contains and is for, how it relates to other subsystems, and what it is not for.
- Guidance on keeping the structure and on writing `intent.md` files goes in the root `AGENTS.md`.

Anti-goals: actually separate libraries, and dependency injection between subsystems. This is a first split, to be iterated on.

What was there: the controllers and the entity classes refer to each other only through `ICharacterController`, which the entities use and the controllers implement. `Room` and `TileGrid` don't refer to entities at all. `LdtkReader` builds a `Room` and refers to `World.TilePixels`. Only `PlayerController` reports to `Telemetry`. In `game/`, `RoomNode` is what joins rooms, entities and controllers.

## 1. The split

- [x] 1.1 Which subsystems?

  Decision (Claude, agreed by Neil): Core's root contains `Telemetry` and `Constants`, and the subsystems are:

  - `Entities`: the entity classes, `Contacts`, `BodyTuning` and `ICharacterController`. It depends on the root.
  - `Controllers`: the controllers of the player, robots and platforms, their tuning, and `PlayerInput`. It depends on `Entities` and the root.
  - `Rooms`: `Room`, `EntityKind`, `TileGrid` and the libraries of text rooms. It depends on the root.
  - `Levels`: for reading LDtk projects into rooms. It depends on `Rooms` and the root.
- [x] 1.2 Do controllers go in `Entities`, or in a subsystem of their own?

  Decision (Neil): their own.

  Neil changed entities and controllers together while building the infrastructure. Claude argued that entities are a small set of kinds of body that should settle, while controllers are behaviours, which will keep being added without touching `Entities`. Merging them later is cheap.
- [x] 1.3 Should there be empty subsystems for what is planned, such as `Saves`?

  Decision (Neil): no, by YAGNI. The `intent.md` files say what each subsystem is not for, which stops misplaced code without placeholders.
- [x] 1.4 How is the structure kept?

  Decision (Neil): guidance in `AGENTS.md` and review. No test checks the dependencies.

## 2. Namespaces and names

- [x] 2.1 Each subdirectory is a namespace, e.g. `BodyCheck.Core.Entities` (Neil). Every reference between subsystems is then a `using` directive, which is easy to audit, and `.editorconfig` already asks for namespaces that match folders.
- [x] 2.2 A namespace can't usefully share a name with a type in it, so `Rooms`, the library of text rooms, becomes `RoomLibrary`. `TestRooms` becomes `TestRoomLibrary` to match.
- [x] 2.3 `World.TilePixels`, which `CameraRig` also uses, moves to `Constants` in the root, and the level's size in tiles moves from `LdtkReader` to `Constants` along with it (both moves: Neil). `World` is left empty and is deleted, which frees the name for the container of rooms (`011 §2.2`). Other constants move into `Constants` when we come across them, not in a search now.

## 3. `RoomNode`

- [x] 3.1 Does `RoomNode` move into Core, as a `Simulation` subsystem that depends on `Rooms`, `Entities` and `Controllers`?

  The move would bring `TileColliders` with it. The game would give `RoomNode` the entities' looks, so that Core doesn't know the game's asset paths.

  Decision (Neil): yes, after seeing it tried as a separate commit.

  As Claude tried it, `RoomNode` and `TileColliders` move to `Simulation`, and `game/room/` is gone. `RoomNode` takes a `Func<EntityKind, BodyTuning, Node3D>` for the entities' visuals. That argument is required, so the game and its tests draw the same. The game's function is `EntityVisuals.For`, in `game/main/`, with the model paths and the platform's box that were in `RoomNode`.

Closed on 2026-10-17. Outcomes are in [architecture.md](../designs/architecture.md). The rules for keeping the structure are in the root `AGENTS.md`.
