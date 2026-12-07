# `game/bodycheck/`

Relevant decision records:
- [012: Subsystems in `BodyCheck.Core`](../../docs/decision-records/012-core-subsystems.md)
- [031: Tests in the game's project](../../docs/decision-records/031-tests-in-the-game-project.md)

## What it is

This directory contains the game's code. That code contains the scripts for the game's scenes and nodes, the tests and the probes. The scripts show Core's rules on screen and let the player act through them.

The code is divided into parts. Each subdirectory is one part. Each part has its own namespace, `BodyCheck.` followed by the directory's name in Pascal case. Core's subsystems are laid out the same way (`012`).

## What it is not for

Content does not belong here. Content means scenes, resources, models, sounds, levels, dialogue files and configurations. A file of those kinds is still content if its only purpose is to hold a script. Code reaches content through the content's `res://` path, and content attaches the code's scripts through the scripts' `res://` paths.

## Its parts and how they relate

- [**`scenes/`**](scenes/architecture.md) contains the scripts of the top-level scenes, which put the other parts together, and for now the only one is `Play`, which also contains the controls for playtesters.
- [**`state/`**](state/architecture.md) contains the game's state, which the game owns and Core sees a view of, and the saves of that state.
- [**`input/`**](input/architecture.md) contains the game's input: the actions of each input context, which the game enables and disables with its mode.
- [**`modes/`**](modes/architecture.md) contains the game's mode, its pauses and slowdowns, and how each of these sounds.
- [**`camera/`**](camera/architecture.md) contains the camera, the way it frames the player, and the map of the places its view may be.
- [**`dialogue/`**](dialogue/architecture.md) contains the presenter for dialogue and the presenter's text box.
- [**`overlays/`**](overlays/architecture.md) contains what is drawn on top of the world, depending on the mode: the letterbox, the interact prompt and the aim of the phase.
- [**`menus/`**](menus/architecture.md) contains the pause menu, the options screen, and the controls that set the game's settings.
- [**`library/`**](library/architecture.md) contains the asset library, which tells Core what to draw for entities, tiles and environments.
- [**`entities/`**](entities/architecture.md) contains the scripts used in the scenes of entities, which make entities look and sound the way their state and cues say.
- [**`environments/`**](environments/architecture.md) contains the mixer, which blends the environments of a world, and the layers of the backdrops.
- [**`shroud/`**](shroud/architecture.md) contains the shroud, which hides the unvisited rooms on the map.
- [**`decoration/`**](decoration/architecture.md) contains the decorators, each of which adds things to every room of an environment.
- [**`look/`**](look/architecture.md) contains the low-resolution view, the colour pass, and tools for judging the rendering.
- [**`debugging/`**](debugging/architecture.md) contains the overlays for debugging and playtesting.
- [**`scripts/`**](scripts/architecture.md) contains the scripts that entities of kind `Script` run, and the script library.
- [**`probes/`**](probes/architecture.md) contains measurements that follow a script, and they run headless.
- [**`tests/`**](tests/architecture.md) contains the tests.

```mermaid
graph BT
    scenes --> camera
    scenes --> debugging
    scenes --> dialogue
    scenes --> environments
    scenes --> library
    scenes --> shroud
    scenes --> input
    scenes --> look
    scenes --> menus
    scenes --> modes
    scenes --> overlays
    scenes --> scripts
    scenes --> state
    scenes -. Debug .-> probes
    camera --> modes
    modes --> input
    dialogue --> input
    dialogue --> state
    debugging --> camera
    debugging --> input
    debugging --> look
    environments --> library
    look --> input
    library --> decoration
    library --> entities
    shroud --> state
    tests --> camera
    tests --> dialogue
    tests --> input
    tests --> library
    tests --> shroud
    tests --> modes
    tests --> scripts
    tests --> state
```

Each arrow goes from the part that does the using to the part whose code is used. Any part is allowed to use Core, and any part is allowed to use the root. The graph leaves out the arrows to Core and to the root, and it has no cycles.

No part uses `scenes/`.

- `scenes/` uses `camera/`, `environments/`, `modes/`, `overlays/`, `dialogue/` and `debugging/` to assemble a world with its camera, environments, mode, overlays, dialogue box and debug tools.
- `scenes/` uses `menus/` to show the pause menu in the menu mode, and to resume or quit when the player chooses to.
- `scenes/` uses `shroud/` to add the shroud to each world.
- `scenes/` uses `look/` for the low-resolution view, in which it puts the world, the camera and the in-world overlays, and for the colour pass, stepped animation, the keys that switch the look, and the props of the world named `Look`.
- `scenes/` uses `input/` to create the game's input, to enable the input contexts that suit each mode, to give the player's controller the user's input, and to read the playtesters' keys.
- `scenes/` uses `library/`, `scripts/` and `state/` to give the world the asset library, the script library and the game's state.
- `scenes/` runs a probe, in the editor's build only, when the command line names one.
- `camera/` uses `modes/` to hear of mode changes (`GameModeManager.GameModeChanged`), on which it gives the map's camera priority in the map.
- `camera/` uses `modes/` to tell the mode that the tween back from the map has finished.
- `modes/` uses `input/` to read the actions that open and close the menu and the map.
- `dialogue/` uses `input/` to read the actions that advance a dialogue and choose a response.
- `dialogue/` uses `state/` because dialogue files branch on the state.
- `dialogue/` uses `state/` because the state contains the states of the entities that a dialogue is about.
- `debugging/` uses `camera/` in order to draw the camera's map.
- `debugging/` uses `input/` to read the keys that show and hide its overlays.
- `debugging/` uses `look/` to get the game's viewport, since the collisions are drawn for that viewport.
- `environments/` uses `library/` to get the scene of each environment.
- `look/` uses `input/` to read the keys that switch the look.
- `shroud/` uses `state/` to read and record which rooms are visited.
- `library/` uses `decoration/` to decorate every room.
- `library/` uses `entities/` for the sounds of the door, which the library builds in code.
- `tests/` uses `camera/`, `dialogue/`, `modes/` and `state/`, the parts that it tests.
- `tests/` uses `input/`, a part that it tests.
- `tests/` uses `library/` so that the worlds it builds look the way they do in play.
- `tests/` uses `shroud/`, a part that it tests.
- `tests/` uses `scripts/` so that it builds the game's worlds the way they are played.
- `tests/` uses `state/` because those worlds read the state.

## What belongs to this level itself

The parts follow the same rules as Core's subsystems, which the root `AGENTS.md` writes down. One rule is that there are no cycles, and another is that references between parts are light. A new `using` directive for another part is a new dependency, so check it against the graph in this doc.

The root is the namespace `BodyCheck` itself. It is for things that more than one part needs:

- `CanvasRole` names the canvas layers by the role of what is drawn on them, in drawing order: the world's image, a post-process such as the colour pass, the interface, and debugging. Each canvas layer sets its own layer from its role, so it doesn't depend on what else its viewport contains.
- `RenderLayer` names the engine's 3D render layers, and its values are flags. What each layer is for, and which of them the map draws, is described in [rendering.md](../../docs/designs/rendering.md#the-map).
- `TileMeshes` builds the multimesh that draws one tile mesh in many boxes. The asset library uses it for rooms' tiles, and decorators use it for what they build from tiles.

A scene is kept in a different directory from its script, outside this one. Top-level scenes are in `game/scenes/`, and a top-level scene's file name is its script's name in snake case. All other scenes are in `game/assets/`, each next to the things it is made of.

Tests and probes exist only in the editor's build, which is `Debug`. Godot defines `TOOLS` in that build. Exports don't include the tests or probes (`031 §2.3`), and they also don't include code inside `#if TOOLS`.

Inside any `BodyCheck` namespace, the name `Input` refers to the namespace of `input/`, so Godot's `Input` class must be written `Godot.Input`.

The project sets `RootNamespace` to empty. The reason is the analyzer rule that a namespace must match its directory: with `RootNamespace` empty, the rule expects `bodycheck.look` for `game/bodycheck/look/`. `BodyCheck.Look` satisfies that expectation, because case is ignored.
