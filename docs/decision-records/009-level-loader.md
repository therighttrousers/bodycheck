# 009: The first level loader

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

Work on issue #10, the level loader, began (2026-10-16). `000 §1.2` had decided to read the LDtk JSON at runtime, in Core, into a `Room`, and to build the 3D scene from the `Room`, as the game already does for its text rooms. No loader existed yet.

What was there:

- `game/levels/main.ldtk`, a GridVania world with 16-pixel tiles and 320x240-pixel levels (20x15 tiles), saved in files of their own. It has one level, `Level_0`, in `main/Level_0.ldtkl`. Its layers:
  - `SolidGeometry`, an IntGrid with `Ground` (1) and `BrickPlat` (2), auto-tiled from the Kenney 1-bit tileset for the editor's sake.
  - `Characters`, with the entities `PlayerStart`, `RobotBasic`, `PlatformHorizontal` and `Block`. `PlatformHorizontal` has the fields `Width` and `HorizontalDirection`. Neil added `Block`, on 2026-10-16.
- `Room`, built only from text.
- `TileGrid`, a grid of bools.

The goal was to play `Level_0` in the game. The anti-goal was anything that a seamless world will need but one level doesn't. Scope is to be kept small (Neil).

The record was closed on 2026-10-17. Outcomes are in [architecture.md](../designs/architecture.md) and [rendering.md](../designs/rendering.md). The unresolved item is in those docs too.

## 1. Scope

- [x] 1.1 Should the loader load one level, one room, or the whole world stitched into one map?

  Decision (Neil): each LDtk level becomes one `Room`. Stitching levels into one map is a separate piece of work, for later.

- [x] 1.2 Tile kinds: should `BrickPlat` differ from `Ground`, for example as a one-way platform? Differing would make `TileGrid` store kinds instead of bools.

  Decision (Neil): not yet. Every non-zero IntGrid value is solid.

- [x] 1.3 Auto-layers.

  Decision (Neil): ignore `autoLayerTiles` and everything else LDtk writes for auto-layering. The 3D look of tiles is for later (#7).

- [x] 1.4 Entity fields.

  Decision (Neil): ignore `PlatformHorizontal`'s `Width` and `HorizontalDirection`. Those fields were exploration. They, or something like them, will mean something later.

- [x] 1.5 Blocks. Neil added a `Block` entity to the LDtk project, and one block to `Level_0`.

## 2. Rooms

- [x] 2.1 How is a `Room` built?

  Decision (Neil): a `Room` contains a tile grid and its entities' start points. The text format and LDtk are two sources of one kind of room.

## 3. Reading the JSON

- [x] 3.1 Neil's preference (2026-10-16): he strongly prefers well-typed and validated data ingestion. It is recorded as a project convention in [architecture.md](../designs/architecture.md#conventions).

- [x] 3.2 How should the JSON be read?

  Claude's proposal was built for Neil to review. Neil has not parsed JSON in C# before, and will learn it by review.

  The loader uses `System.Text.Json`, which is part of .NET, and parses into small records for only the parts it reads, rather than LDtk's generated classes for the whole schema. Unread properties are skipped, so LDtk can add properties without breaking the loader. `System.Text.Json`'s source generator writes the parsing code at compile time, from the records, with no reflection.

  Every property the loader reads is `required`, so a missing one is an error. Nullable annotations are respected, so a null where the record has no `?` is an error. Strings with a fixed set of values (a layer's type, a layer's name, and an entity's name) are enums, so an unknown one is an error. A new layer or entity in LDtk stops the level loading until the code knows it.

  After parsing, the loader checks what types can't say: the JSON version, grid sizes, the length of the IntGrid's values, and that each layer appears once. Every failure is an `InvalidDataException` naming the file. For a JSON error, the exception also names the path in the file.

  Decision (Neil, 2026-10-17): as built.

- [x] 3.3 Where do the checks belong?

  Neil asked whether records can validate themselves, as Pydantic's can, so that every use of them validates. It is possible: System.Text.Json calls `OnDeserialized` on a record that implements `IJsonOnDeserialized`, also with the source generator. A constructor that System.Text.Json calls can check too. DataAnnotations attributes such as `[Range]` aren't run.

  Tried on 2026-10-17 and reverted. The finding was that a `JsonException` thrown from `OnDeserialized` doesn't get the JSON path that System.Text.Json's own errors carry.

  Decision (Neil): leave every check where it already was, after parsing, in the reader. He wants JSON paths in errors, and would rather not have checks split between the records and the reader.

## 4. Files and the game

- [x] 4.1 How is the file read?

  With Godot's `FileAccess` on `res://`, because exported builds store files in the `.pck`, where `System.IO` can't see them. Exports will need `*.ldtk` and `*.ldtkl` in their filter of non-resource files, when there are exports.

- [x] 4.2 Integration tests with real levels.

  Decision (Neil): don't link `game/levels` into the test project yet.

- [x] 4.3 Where do LDtk levels go in `Main`?

  Decision (Neil): all three of Claude's options. The levels come first in the list that `,` and `.` cycle through, so `Level_0` is the default room. The room-name argument on the command line names a level as well as a text room.

- [x] 4.4 Who writes it?

  Neil had had a long day of coding. Claude writes it and Neil reviews.

## 5. Scale

- [x] 5.1 Tile size.

  Neil had pictured a tile's face as 16x16 pixels, which is why LDtk's grid is 16 and its levels are 20x15, or 320x240 pixels. He waited to see a 20x15 room in the game before settling it.

  Decision (Neil, 2026-10-17): settled; the player is the right size.

  `World`, a new class of constants of the game world, defines `TilePixels`, and the reader checks every layer's grid against it. Other 16s in the JSON don't matter to the loader: the editor's defaults for new layers and entities; the tileset's grid, since auto-layers are ignored; and an entity's box, since only the middle of its base is taken from it. GridVania's 320x240 world grid will matter when levels are stitched together.

- [~] 5.2 The camera.

  A 20x15 room is a promise the camera must keep, most of the time. The camera should be placed so that a tile is 16 pixels, rather than fit the room as it does now. The exceptions are zooming out for cinematics, or to show the player something important that is hard to see at the usual distance.

  Tentative (Neil): contextual zoom may turn out better than a fixed one after trying both.
