# `game/bodycheck/`

Relevant decision records:
- [012: Subsystems in `BodyCheck.Core`](../../docs/decision-records/012-core-subsystems.md)
- [031: Tests in the game's project](../../docs/decision-records/031-tests-in-the-game-project.md)
- [076: Upgrading to Godot 4.8](../../docs/decision-records/076-godot-4.8.md)
- [098: Parts that top-level scenes share](../../docs/decision-records/098-shared-parts-of-scenes.md)
- [110: Showing and remapping the controls](../../docs/decision-records/110-showing-and-remapping-controls.md)

## What it is

This directory contains the game's code. That code contains the scripts for the game's scenes and nodes, the tests and the probes. The scripts show Core's rules on screen and let the player act through them.

The code is divided into parts. Each subdirectory is one part. Each part has its own namespace, `BodyCheck.` followed by the directory's name in Pascal case. Core's subsystems are laid out the same way (`012`).

## What it is not for

Content does not belong here. Content means scenes, resources, models, sounds, levels, dialogue files and configurations. A file of those kinds is still content if its only purpose is to hold a script. Code reaches content through the content's `res://` path, and content attaches the code's scripts through the scripts' `res://` paths.

## Its parts and how they relate

- [**`scenes/`**](scenes/architecture.md) contains the scripts of the top-level scenes, which put the other parts together: `Title`, the title screen, and `Play`, which also contains the controls for playtesters.
- [**`content/`**](content/architecture.md) contains the lists of the worlds and the configurations, read from files that Godot doesn't import.
- [**`state/`**](state/architecture.md) contains the game's state, which the game owns and Core sees a view of, and the saves of that state.
- [**`input/`**](input/architecture.md) contains the game's input: the actions of each input context, which the game enables and disables with its mode, and the table of icons of keys and buttons.
- [**`modes/`**](modes/architecture.md) contains the game's mode, its pauses and slowdowns, and how each of these sounds.
- [**`music/`**](music/architecture.md) contains the music director, which chooses the music from the area that the camera is in and the cues of events, and plays it.
- [**`camera/`**](camera/architecture.md) contains the camera, the way it frames the player, and the map of the places its view may be.
- [**`dialogue/`**](dialogue/architecture.md) contains the presenter for dialogue and the presenter's text box.
- [**`overlays/`**](overlays/architecture.md) contains what is drawn on top of the world, depending on the mode: the letterbox, the interact prompt and the aim of the phase.
- [**`hud/`**](hud/architecture.md) contains the heads-up display, the fixed elements drawn over the world while the game is played, such as the save indicator.
- [**`menus/`**](menus/architecture.md) contains the main menu, the file select menu, the pause menu, the options screen, the developer menu, and the controls that set the game's settings.
- [**`visuals/`**](visuals/architecture.md) contains the asset library and the decorators, which make the world's visuals when a world is built: what Core draws for entities, tiles and environments, and what each environment adds to every room.
- [**`entities/`**](entities/architecture.md) contains the scripts used in the scenes of entities, which make entities look and sound the way their state and cues say.
- [**`environments/`**](environments/architecture.md) contains the mixer, which blends the environments of a world, and the layers of the backdrops.
- [**`shroud/`**](shroud/architecture.md) contains the shroud, which hides the unvisited rooms on the map.
- [**`look/`**](look/architecture.md) contains the low-resolution view, the colour pass, and tools for judging the rendering.
- [**`debugging/`**](debugging/architecture.md) contains the overlays for debugging and playtesting.
- [**`scripts/`**](scripts/architecture.md) contains the scripts that entities of kind `Script` run, and the script library.
- [**`probes/`**](probes/architecture.md) contains measurements that follow a script, and they run headless.
- [**`tests/`**](tests/architecture.md) contains the tests.

```mermaid
graph BT
    scenes --> camera
    scenes --> content
    scenes --> debugging
    scenes --> dialogue
    scenes --> environments
    scenes --> visuals
    scenes --> shroud
    scenes --> hud
    scenes --> input
    scenes --> look
    scenes --> menus
    scenes --> modes
    scenes --> music
    scenes --> overlays
    scenes --> scripts
    scenes --> state
    scenes -. Debug .-> probes
    scripts --> music
    scripts --> state
    camera --> modes
    modes --> input
    input --> state
    dialogue --> input
    dialogue --> state
    debugging --> camera
    debugging --> input
    debugging --> look
    environments --> visuals
    look --> input
    overlays --> input
    menus --> input
    menus --> look
    menus --> state
    shroud --> state
    tests --> camera
    tests --> dialogue
    tests --> hud
    tests --> input
    tests --> look
    tests --> menus
    tests --> visuals
    tests --> shroud
    tests --> modes
    tests --> music
    tests --> scripts
    tests --> state
```

Each arrow goes from the part that does the using to the part whose code is used. Any part is allowed to use Core, and any part is allowed to use the root. The graph leaves out the arrows to Core and to the root, and it has no cycles.

No part uses `scenes/`.

- `scenes/` uses `camera/`, `environments/`, `modes/`, `overlays/`, `dialogue/` and `debugging/` to assemble a world with its camera, environments, mode, overlays, dialogue box and debug tools.
- `scenes/` uses `menus/` to show the main menu on the title screen, and the pause menu in the menu mode, and to start, resume, return to the title screen or quit when the player chooses to.
- `scenes/` uses `shroud/` to add the shroud to each world.
- `scenes/` uses `music/` to have the music director follow each world, to give each world's scripts that world's music cues, and to cue the title screen's music.
- `scenes/` uses `hud/` to show the HUD over the world, and to show in it that the game has been saved.
- `scenes/` uses `look/` for the game's view, in which it puts the title's art and the main menu, or the world, the camera and the in-world overlays, for the faults of the monitor's signal, such as the one that plays as a scene leaves, for the warping of space when an ability moves a body, and for stepped animation, the time that shaders use and the keys that switch the look.
- `scenes/` uses `content/` to read the worlds and the configurations, and to move between them.
- `scenes/` uses `input/` to create the game's input, to enable the menu's input context on the title screen and the input contexts that suit each mode, to give the player's controller the user's input, to read the playtesters' keys, and to stop reading input while a scene leaves.
- `scenes/` uses `visuals/`, `scripts/` and `state/` to give the world the asset library, the script library and the game's state.
- `scenes/` runs a probe, in the editor's build only, when the command line names one.
- `camera/` uses `modes/` to hear of mode changes (`GameModeManager.GameModeChanged`), on which it gives the map's camera priority while the map is open, and freezes the camera's move to or from the map while the menu is over it.
- `camera/` uses `modes/` to tell the mode that the tween back from the map has finished.
- `modes/` uses `input/` to read the actions that open the menu, and that open and close the map.
- `input/` uses `state/` to request a save of the user's state when Alt+Enter changes the window's mode.
- `dialogue/` uses `input/` to read the actions that advance a dialogue and choose a response, and to show which input advances.
- `dialogue/` uses `state/` because dialogue files branch on the state.
- `dialogue/` uses `state/` because the state contains the states of the entities that a dialogue is about.
- `debugging/` uses `camera/` in order to draw the camera's map.
- `debugging/` uses `input/` to read the keys that show and hide its overlays.
- `debugging/` uses `look/` to get the game's viewport, since the collisions are drawn for that viewport.
- `environments/` uses `visuals/` to get the scene of each environment.
- `look/` uses `input/` to read the keys that switch the look.
- `overlays/` uses `input/` to show which input interacts.
- `menus/` uses `input/` to show the icon of each binding, and to wait for the input that the player chooses for an action.
- `menus/` uses `look/` to name the faults of the monitor's signal that the menus' transitions play.
- `menus/` uses `state/` to list the save slots in the file select menu, to delete saves, to focus the current slot, to request a save of the user's state when a setting changes, and to show and change the state of the game being played in the developer menu.
- `shroud/` uses `state/` to read and record which rooms are visited.
- `scripts/` uses `music/` to cue the music of events, and `state/` to read and change the story, through the services that `ScriptLibrary` supplies.
- `tests/` uses `camera/`, `dialogue/`, `hud/`, `input/`, `look/`, `menus/`, `modes/`, `music/`, `scripts/`, `shroud/`, `state/` and `visuals/`, the parts that it tests.
- `tests/` uses `input/`, a part that it tests.
- `tests/` uses `visuals/` so that the worlds it builds look the way they do in play.
- `tests/` uses `shroud/`, a part that it tests.
- `tests/` uses `hud/`, a part that it tests.
- `tests/` uses `music/`, a part that it tests, and to give the scripts of the worlds it builds their event cues.
- `tests/` uses `look/` to test the task that awaits a fault of the monitor's signal, and the low-resolution view.
- `tests/` uses `menus/`, a part that it tests.
- `tests/` uses `scripts/` so that it builds the game's worlds the way they are played.
- `tests/` uses `state/` because those worlds read the state.

## What belongs to this level itself

The parts follow the same rules as Core's subsystems, which the root `AGENTS.md` writes down. One rule is that there are no cycles, and another is that references between parts are light. A new `using` directive for another part is a new dependency, so check it against the graph in this doc.

The root is the namespace `BodyCheck` itself. It is for things that more than one part needs:

- `CanvasRole` names the canvas layers by the role of what is drawn on them, in drawing order: a post-process of the 3D world alone, such as the space warp, the world's image, a post-process such as the colour pass, the interface, a modal overlay such as a confirmation, and debugging. Each canvas layer sets its own layer from its role, so it doesn't depend on what else its viewport contains.
- `EngineSettings` reads and changes the settings that the engine stores, such as a bus's volume, so that the options menu and the user's state agree on what a value means.
- `Remapping` reads and changes which inputs the player has bound to each `RemappableAction`, so that the options menu, the user's state and the game's input agree on the bindings. It writes the player's inputs into the input contexts' loaded resources. `ControlInput` is an input that can be bound, and `GuideAddon` is what C# code that wraps G.U.I.D.E shares.
- `Finalizers.RunPending` collects the garbage and runs the pending finalizers on the main thread. A finalizer that runs on .NET's finalizer thread can release a Godot object's handle while Godot uses it. So the pending finalizers run before the game quits, and each top-level scene runs them before it loads what it shows, since the scene it replaces leaves garbage, and the tests run them after freeing a world. Without that, loading the world's environments after the title screen logs `Handle is not initialized` in about half the starts (`075 §1.3`). The race is still in Godot 4.8 (`076 §1.1`).
- `RealTimeScheduler` is a node that runs tasks on real time, including while the game is paused, for sequences outside a world, such as a transition between screens. A world runs its own tasks on its own tick. When the node leaves the tree, its tasks unwind. A task may remove it from the tree, such as by changing the scene, so the node stops its scheduler after the run in which that happens.
- `RenderLayer` names the engine's 3D render layers, and its values are flags. What each layer is for, and which of them the map draws, is described in [rendering.md](../../docs/designs/rendering.md#the-map).
- `Translatable` marks and translates the text that C# shows, in a context, such as the names in the game's state and the interact prompt's text ([interface.md](../../docs/designs/interface.md#translations)).

A scene is kept in a different directory from its script, outside this one. Top-level scenes are in `game/scenes/`, and a top-level scene's file name is its script's name in snake case. All other scenes are in `game/assets/`, each next to the things it is made of.

Tests and probes exist only in the editor's build, which is `Debug`. Godot defines `TOOLS` in that build. Exports don't include the tests or probes (`031 §2.3`), and they also don't include code inside `#if TOOLS`.

Inside any `BodyCheck` namespace, the name `Input` refers to the namespace of `input/`, so Godot's `Input` class must be written `Godot.Input`.

The project sets `RootNamespace` to empty. The reason is the analyzer rule that a namespace must match its directory: with `RootNamespace` empty, the rule expects `bodycheck.look` for `game/bodycheck/look/`. `BodyCheck.Look` satisfies that expectation, because case is ignored.
