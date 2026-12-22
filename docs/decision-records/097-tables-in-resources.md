# 097: Tables in resources

Status: closed. The outcomes are in [music.md](../designs/music.md#areas-music), [rendering.md](../designs/rendering.md#environments), and the architecture docs of [`visuals/`](../../game/bodycheck/visuals/architecture.md#tables) and [`music/`](../../game/bodycheck/music/architecture.md).

## Context

The inciting event (2026-12-21) was issue #369. C# dictionaries of paths chose the music of each area, in `AreaMusic`, and the scene of each tile and environment, in `AssetLibrary`.

Goals:

- Someone can change a table in Godot's inspector.
- A table survives moving a file in the Godot editor.

Anti-goals:

- Changing which music, tile or environment the game uses.
- Moving the paths of entities' scenes, which `AssetLibrary` uses in code that treats each kind differently.

## 1. The tables

- [x] 1.1 What form do the tables have?

  Options:

  - (a) C# dictionaries of paths, as before. `091 §2.2` chose this for music, because adding an area requires C# anyway.
  - (b) Resources with an exported dictionary whose keys are the enum, as `InputIcons` has (`096 §1.1`).

  Decision (Neil, in the issue): (b), which supersedes the table in C# of `091 §2.2`. Areas that name the same stream still share one instance of it, so the rest of `091 §2.2` stands. Adding an area still requires C#, but changing an area's music no longer does.

  Decision (Claude, during implementation): one resource for each table, `area_music.tres`, `tile_scenes.tres` and `environment_scenes.tres`, each beside the files that it lists. A resource loads everything that it lists, so separate tables load only when they are needed.

- [x] 1.2 How does an entry keep its meaning when the enum changes?

  The inspector shows the names of an enum's values, but the file saves their numbers. Inserting or reordering values would silently change what an entry means.

  Decision (Neil, in the issue): `Area` and `RoomEnvironment` have explicit numbers, as `TileIndex` has. A test checks that every key is a defined value, and that every tile except `Empty` and `Count`, and every environment, has an entry. An area without an entry is silent, so the test doesn't require one.

- [x] 1.3 Does loading every environment at once cost too much?

  The issue's fallback was to leave the environments' paths in C#.

  Measured (2026-12-21) in a Debug build, headless, in 6 new processes for each world: the median time in milliseconds to build the world and its environments, the first time and when it is built again in the same process.

  | World | First, before | First, after | Again, before | Again, after |
  |---|---|---|---|---|
  | `Main` | 271 | 263 | 71 | 54 |
  | `Testing` | 302 | 274 | 56 | 42 |
  | `Tuning` | 201 | 214 | 19 | 14 |

  First loads after the change varied by up to about 60 ms between runs, so only the times to build again differ clearly. `Tuning` has one environment, so it shows the cost of loading the others best. Headless runs don't upload textures to the GPU, so that part isn't measured. All the areas' music loads in about 25 ms, which moves from play to the start of the game.

  Decision (Claude, by the issue's rule): the environments are in a resource too.

- [x] 1.4 When are the tables loaded?

  Decision (Claude, during implementation): `MusicDirector`, an autoload, loads the music when the game starts. `AssetLibrary` loads each of its tables when it first needs it. `Play` creates its library before it runs the finalizers of the scene that it replaces, and those can race the loading of environments (`075 §1.3`), so the library must not load them when it is created.
