# `game/`

Relevant decision records:
- [006: Models, their base point, and animation](../docs/decision-records/006-models-and-animation.md)
- [017: The playtesting and puzzle design workflow](../docs/decision-records/017-playtesting-workflow.md)
- [021: Sound](../docs/decision-records/021-sound.md)
- [031: Tests in the game's project](../docs/decision-records/031-tests-in-the-game-project.md)
- [044: Dialogue](../docs/decision-records/044-dialogue.md)
- [057: Tile kinds](../docs/decision-records/057-tile-kinds.md)
- [077: Interface sounds](../docs/decision-records/077-interface-sounds.md)
- [079: The HUD](../docs/decision-records/079-hud.md)
- [097: Tables in resources](../docs/decision-records/097-tables-in-resources.md)

## What it is

`game/` is the Godot project. It contains the game's code, which puts Core's rules on screen and in the player's hands, and the content that the code uses. The project is a single C# project, `BodyCheck.csproj`, and its assembly contains the game. In the editor's build, `Debug`, the same assembly also contains the tests and the probes (`031 §2.3`).

## What it is not for

The game's rules don't belong here.

## Its parts and how they relate

### `bodycheck/`

[**`bodycheck/`**](bodycheck/architecture.md) contains all of the game's code, and nothing else.

### `scenes/`

`scenes/` contains the top-level scenes, which are the ones Godot switches between. Each is named after its script in `bodycheck/scenes/`, in snake case. They are `title.tscn`, the title screen, which is the main scene, and `play.tscn`.

### `assets/`

`assets/` contains models, sounds, music, fonts, images, dialogue and the rooms' environments. Each thing's model files get their own folder, and each thing's sound files get another. Those folders also contain the files' sources, where there are any, such as a `.blend`. Godot's scenes and resources for a thing sit one level above those folders, next to them, as a model's wrapper scene does.

A model is a wrapper scene around an imported glTF file. A model's origin is at its anchor, which is its base for most bodies but its center for a hovering platform (`platform.tscn`). Tile meshes are also placed by the center of their cell, not by a base. More about models is in [models.md](../docs/designs/models.md).

#### `entities/<kind>/`

`entities/<kind>/` contains the entity's wrapper scene, `<kind>.tscn`, along with its `model/` and `sounds/` folders. Not every entity needs all three. `entities/shared/` contains things used by more than one kind, such as the laser's sound, and the models, animations and state machine of humanoid characters. The table of background props' scenes, `entities/background_prop_scenes.tres`, is beside the kinds' directories. Each model of background prop has a directory of its own, such as `wide_lamp/`.

#### `tiles/`

`tiles/` contains a `<kind>.tscn` for each tile kind, and the table of them, `tile_scenes.tres`. Each kind's model is in `tiles/<kind>/`.

#### `environments/`

`environments/` contains the scene of each room environment, the table of them, `environment_scenes.tres`, and the things that each environment's backdrop is made from. More is in [rendering.md](../docs/designs/rendering.md#environments).

#### `hud/`

`hud/` contains the HUD's scene, `hud.tscn`, in which an artist lays out the HUD's elements. Each 3D element has a scene of its own, such as `save_indicator.tscn`, which contains its camera, its light and its model, and `hud.tscn` places an instance of it in the element's `SubViewport`. The element's scene shows the model's glTF file directly, without a wrapper scene, because the element's scene places the model and lights it. Each model is in a folder of its own, such as `cassette/`. More is in [`bodycheck/hud/`](bodycheck/hud/architecture.md).

#### `title/`

`title/` contains the title's art, which the title screen shows behind the main menu. For now it is a placeholder.

#### `dialogue/`

`dialogue/` contains the scenes of the dialogue box and of a response, their theme, and the dialogue files of Dialogue Manager. A dialogue refers to its file by name, leaving off the directory and the extension. Dialogue Manager's editor plugin lists each file in `project.godot` as a translation template, and that change to `project.godot` is committed along with the dialogue file.

There is currently `debug.dialogue`, which the debug key 2 presents, `Testing.dialogue` meant to be used by the `Testing` world, and per-beat dialogue for the `Main` world. For more on how dialogue is organized, see [dialogue.md](../docs/designs/dialogue.md).

#### `fonts/`

`fonts/` contains the fonts, each in a folder of its own. The Fusion Pixel font's folder contains a version for each language or group of languages, at 10 and 12 pixels, and the project's settings remap the Latin version to another for each locale that needs it ([interface.md](../docs/designs/interface.md#fonts-for-each-language)). The fonts include the tofu font. The Fusion Pixel font's folder (`fusion_pixel/`) contains its licences, but the tofu font's folder (`tofu/`) contains only `tofu.png` and its import file, with no licence. More is in [dialogue.md](../docs/designs/dialogue.md).

#### `translations/`

`translations/` contains a gettext PO file for each locale that the interface is translated into, named for its locale, such as `zh_Hans.po`. The project's settings list each file. More is in [interface.md](../docs/designs/interface.md#translations).

#### `music/`

`music/area_music.tres` is the table of each area's music.

`music/<track>/` contains a track's `.ogg` and the LMMS project that the `.ogg` was made from.

#### `avatars/` and `prompts/`

`avatars/` contains the avatars used in dialogue. `prompts/` contains the interact prompt, the table of icons of keys and buttons (`input_icons.tres`), and the art that the icons are cut from.

#### `authoring/`

`authoring/` contains things used to make assets and levels, and the game doesn't load them (`057 §3.3`). `ldtk-atlas.png` is the tileset that LDtk uses. `128-color-palette.png` is a scaled-down screenshot of the palette card, and pixel art is meant to be drawn or quantized using it (`057 §3.3`).

#### `inspiration/`

`inspiration/` contains reference images for the game's look and story, such as screenshots, box art, advertisements and photos of 1980s computers. The game doesn't use them, and Godot ignores the folder. Most of them are other people's work, kept only as references.

#### `unused/`

`unused/` contains assets saved for later use, under their original names. Godot ignores this folder.

#### Credits

Assets that other people made are credited in [`ACKNOWLEDGEMENTS.md`](../ACKNOWLEDGEMENTS.md), which preserves the information that the assets' file names no longer carry. Note that information for `ACKNOWLEDGEMENTS.md` such as authorship and license can often be mined from file properties.

### `levels/`

`levels/` contains the LDtk project, and the worlds in that project are the game's maps. Core's [`Levels`](../src/BodyCheck.Core/Levels/architecture.md) states what the project must contain.

### `configurations/`

`configurations/` contains the playtester's configurations, which are described by [`bodycheck/scenes/`](bodycheck/scenes/architecture.md#playtesting).

### `addons/`

`addons/` contains Phantom Camera and Dialogue Manager. Phantom Camera is included without its examples, and Dialogue Manager is included in full. `.editorconfig` marks `addons/` as generated code, so that formatting and the analyzers leave the addons as their authors wrote them. `.editorconfig` also disables the compiler warnings that the addons have.

### The graph

```mermaid
graph BT
    scenes --> bodycheck
    assets --> bodycheck
    bodycheck -. loads .-> assets
    bodycheck -. loads .-> levels
    bodycheck -. loads .-> configurations
    bodycheck --> addons
```

A solid arrow goes from a directory to a directory whose code it uses. A dotted arrow goes to content that the code loads through its `res://` path. Code in any directory may use Core, and the arrows to Core are left out of the graph.

Each arrow is used as follows:

- `scenes --> bodycheck`: a top-level scene attaches its script from `bodycheck/scenes/`.
- `assets --> bodycheck`: the scene of an entity or an environment attaches the scripts of its nodes, and a table, such as that of the tiles' scenes, attaches the script of its type.
- `bodycheck -. loads .-> assets`: the asset library loads the scenes of entities, tiles and environments, the dialogue box loads its scenes, the dialogue files and the avatars, and the interact prompt loads its image.
- `bodycheck -. loads .-> levels` and `bodycheck -. loads .-> configurations`: the top-level scene loads the levels and the configurations.
- `bodycheck --> addons`: the camera uses Phantom Camera, and the dialogue box uses Dialogue Manager.

## What belongs to this level itself

### Project settings

The project's settings belong to this level, in `project.godot`. `project.godot` names the main scene and the physics layers, and it contains the addons' settings. Its contents must stay in the order that the Godot editor writes them.

`project.godot` also overrides some of the Godot editor's settings, for everyone who opens the project. When the editor saves a script, it must not change the script's whitespace, because the addons indent with tabs and our C# indents with spaces. The overrides therefore turn off indent conversion and trimming on save. They also set the indent type to spaces, for the lines that someone types in the editor.

Another override makes the editor open C# files in VS Code, whose formatting settings are in this repository.

### Bus layout

The audio bus layout, `default_bus_layout.tres`, belongs to this level. The `Sfx` and `Music` buses send to the `Game` bus, which sends to `Master`. The `UI` bus, which the project's settings name as the bus for the interface's sounds, sends to `Master` directly. `Game` has a low-pass filter, which the layout leaves turned off. The game's modes use that filter to muffle every sound but the interface's (`021 §2.2`, `077 §1.2`).

### Export preset

The export preset, in `export_presets.cfg`, belongs to this level. It excludes the tests, the probes, the test adapter's runner and LDtk's backups from exports. More is in [the exports](../docs/designs/architecture.md#exports).
