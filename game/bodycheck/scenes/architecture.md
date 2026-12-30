# `game/bodycheck/scenes/`

Relevant decision records:
- [009: The first level loader](../../../docs/decision-records/009-level-loader.md)
- [011: Stitching LDtk levels into one world](../../../docs/decision-records/011-stitched-levels.md)
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [017: The playtesting and puzzle design workflow](../../../docs/decision-records/017-playtesting-workflow.md)
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [024: Playtesting feedback](../../../docs/decision-records/024-playtesting-feedback.md)
- [031: Tests in the game's project](../../../docs/decision-records/031-tests-in-the-game-project.md)
- [053: Cancelling tasks](../../../docs/decision-records/053-cancelling-tasks.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [073: The pause menu](../../../docs/decision-records/073-pause-menu.md)
- [075: The title screen](../../../docs/decision-records/075-title-screen.md)
- [079: The HUD](../../../docs/decision-records/079-hud.md)
- [080: Hazard respawns and save points](../../../docs/decision-records/080-hazard-respawns-and-save-points.md)
- [083: Showing damage and health](../../../docs/decision-records/083-showing-damage-and-health.md)
- [087: Save slots, user state, and menus for an artist](../../../docs/decision-records/087-save-slots-user-state-and-menus.md)
- [089: A save's location and play time](../../../docs/decision-records/089-location-and-play-time.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)

## What it is

This directory contains the scripts of the game's top-level scenes, and `SceneExit`, which only they use. A top-level scene is one that Godot switches between. Each top-level scene puts the game's other parts together.

The scenes themselves are in `game/scenes/`. Each scene is named for its script, in snake case. There are two such scripts: `Title`, on the main scene `title.tscn`, and `Play`, on `play.tscn`. A cutscene played on its own, outside a world, would belong in this directory too.

## What it is not for

Something a top-level scene uses, which could be built and tested without that scene, does not belong here, unless only top-level scenes could use it. Such things are parts of their own, and the top-level scenes put them together. Examples are a mode, the camera and an overlay. Cutscenes in the world, which are scripts and dialogues, do not belong here.

## What every top-level scene does

A new scene needs no code from `Title` or `Play`. It adds the parts below that it uses, and no base class (`098 §1.1`):

- **Finalizers:** it calls `Finalizers.RunPending` before it loads what it shows, because the scene it replaces leaves garbage (see [the root](../architecture.md#what-belongs-to-this-level-itself)).
- **Input:** it adds its own `GameInput` before what reads it, and enables the contexts that it reads.
- **The view:** it adds a `GameView`, and adds what it shows to the view's viewport. So every scene has the same resolution, colour pass and monitor's signal, and the resolution doesn't change between scenes (`075 §1.1`).
- **Leaving:** it adds a `SceneExit`, and changes scene and quits only through it (see [Leaving a scene](#leaving-a-scene)).
- **Music without a world:** it pushes a cue onto the music director's own cues, disposes of it in `SceneExit.Leaving`, which fades it out, and sets `SceneExit.MinTime` to `MusicPlayer.FadeTime` (`098 §1.3`).
- **Dialogue without a world:** it adds a `DialogueBox` to the view, with a `GameState` and the `GameInput`, shows the box, and presents the dialogue on a `RealTimeScheduler`'s tick ([dialogue](../dialogue/architecture.md#presenting-a-dialogue)).

### Leaving a scene

`SceneExit` contains the rules of leaving a scene, because they are easy to get wrong (`098 §1.2`). A scene calls its `ChangeScene` or `Quit`. The window's close request calls `Quit` too, so `SceneExit` turns off the tree's automatic quit. Leaving follows these rules:

- **No input is read** from the moment the scene starts to leave. `SceneExit` calls `GameInput.StopReading`, and stops the mouse from reaching the view's controls.
- **The death's fault plays**, and the scene changes or the game quits once the fault has latched (`083 §5.7`).
- **Quitting wins** over a change of scene that has already started, because the change of scene would stop the task that quits.
- **The scene changes on a later frame** than the press that chose it. Godot removes the current scene from the tree at once, so otherwise the view's viewport would go on handling the press outside the tree, and log `Condition "!is_inside_tree()" is true` four or five times (`075 §1.4`).
- **The pending finalizers run before the game quits**, because Godot can crash at exit if a C# finalizer runs while Godot's .NET shutdown releases the same object, as [the tests](../tests/architecture.md) describe (`073 §1.5`).

The steps are a task on a `RealTimeScheduler` that `SceneExit` owns, so they run while the game is paused.

A scene does its own work at two points. `Leaving` is raised once, when the scene starts to leave, for either reason. The callback that `ChangeScene` receives runs just before the scene changes, and not if the game quits. If what `Leaving` starts needs time, such as a fade of the music, the scene sets `MinTime`.

### The game's state in other scenes

Godot's change of scene passes no arguments, so a scene that needs the game's state loads it from the current slot, with a `SavedGame`, as `Play` does. The credits are to do so, to show statistics such as the total play time (`098 §3.3`). The opening cutscene is to use a new `GameState` and drop it, because the player makes no meaningful choice there (`098 §3.1`, `§3.2`).

## `Title`

`Title` is the script of the main scene, the title screen. It shows the title's art, `assets/title/title_art.tscn`, and the main menu over it. The art is on the world's canvas layer, below the colour pass, so the colour pass recolours the art but not the menu (`075 §2.3`). The title's text is part of the main menu, not the art, so that the file select menu can leave it out (`087 §4.3`). `Title` enables the menu's input context, so that the menu reads the same input as the pause menu.

When the screen starts, it plays the recovery's fault on the monitor's signal, and it plays `MenuStyle`'s faults when the main menu opens or closes a submenu. Choosing a slot in the file select menu leaves for `play.tscn`. Just before the scene changes, `Title` sets the slot in `UserState` and requests that it be saved, so quitting meanwhile leaves the current slot as it was. The play scene doesn't continue the fault of leaving: a saved game shows the recovery's fault, as every load does, and a new game shows none (`083 §5.7`).

Godot's own `--scene` option starts another scene in place of the main scene, so `--scene res://scenes/play.tscn` skips the title screen. The command-line arguments that `Play` reads, such as a world's name or `--probe=`, need it (`075 §1.2`).

## `Play`

`Play` is the script of the play scene. It reads the levels and configurations, loads and switches between worlds, handles the world, configuration, reload, new game, save point, F1, F2 and debug dialogue keys, and saves the game. All of these keys are actions of the debug input context. Other keys have their own parts. `GameModeManager` handles the keys that open the menu, and that open and close the map. `DebugOverlay` and `CollisionDebug` handle F3 and F4. `LookSwitches` handles the look keys.

### Composition

`Play` combines a `WorldNode` with the camera, the environments and the game's mode. It adds an `EnvironmentMixer` as a child of the `WorldNode`. The camera rig is not a child of the `WorldNode`: it is in the world view and follows the `WorldNode`. The mode manager is a child of `Play` and is given the `WorldNode`. `Play` gives the user's input to the controller of the world's player.

`Play` enables the input contexts that suit each mode, as the mode changes: play while playing, slowing for a phase and phasing, dialogue in a cutscene, and the menu in the menu. It gives the modes context to the mode manager and the dialogue context to the dialogue box, and the debug context to the parts that have debug keys.

The HUD, an instance of `assets/hud/hud.tscn`, is in the view's viewport, over the world. `Play`'s other children are drawn at the window's resolution.

### Worlds

The worlds it uses are those of the `WorldList` (`065 §1.7`). At the start, the world named on the command line plays, whether or not there is a save. If none is named, the save's world plays. The first world is the fallback: it plays when there is no save to name a world, or when the name used matches no world. The comma and period keys switch between worlds (`009 §4.3`, `011 §3.2`, `013 §4.6`).

`Play` gives each world it builds:

- the game's asset library;
- the game's `ScriptLibrary`;
- the dialogue box, as the world's dialogue presenter.

Before it builds a world, `Play` populates a `GameState` from that world's data. The world then reads the `GameState`, which can differ from that data, because populating keeps state that is already there (`063 §1.4`). `Play` also gives the dialogue box the world and the world's `GameState`.

`Play` shows the errors of the `WorldList` and the `ConfigurationList` in the error overlay, and play goes on ([content](../content/architecture.md#errors)).

### Modes and overlays

`Play` shows and hides these overlays according to the game's mode:

- The pause menu shows only in the menu mode. Its Resume closes it with the mode manager's `CloseMenu`, with no fault of the monitor's signal, so that resuming doesn't disorient the player. Its Return to Title leaves for `title.tscn`. `Play` supplies the menu with the current `GameState`, which the developer menu changes. `Play` plays `MenuStyle`'s faults when the pause menu opens or closes a submenu (`087 §4.5`). Only the play time is saved then, as [Saving](#saving) describes. Leaving the tree, the mode manager unpauses the tree, and the muffler unmuffles the sound, so the title screen runs normally (`075 §1.4`).
- When the window loses focus, `Play` opens the pause menu with the mode manager's `OpenMenu`, from any mode, because the game has nothing that a player would want to keep running in the background. It doesn't while a probe runs, while the movie writer records, or once the scene is leaving (`089 §3.1`, `§3.2`).
- The dialogue box shows only in the cutscene mode.
- The interact prompt shows only while playing.
- `Play` sets the letterbox's `Shown` while the cutscene's options ask for a letterbox, also under the menu or the map. It hides the letterbox while the map is open or closing, also under the menu (`111 §2.1`).

### Replacing a world

A world can be replaced, for example on F5. `Play` drops the old world after it builds the new one, so that a world that fails to build leaves the old one running. It drops the old world before it adds the new one to the tree, so that the new world's entities don't collide with the old world's as they are placed. Dropping the old world stops its tick, so that its scripts and dialogues unwind. The dialogue box drops a dialogue whose method unwinds, and the new world's dialogues don't wait for the dropped dialogue (`053 §2.3`, `§3.1`).

### Music

The music is the `MusicDirector`'s, an autoload, so that it lasts across changes of scene ([music.md](../../../docs/designs/music.md)). `Play` gives each world that it builds a new set of music cues, and has the director follow the world, with its cues and the centre of the play view. It has the director stop following in `_ExitTree`, which fades the music out. Before it returns to the title screen, it has the director stop following and then stops the world's tasks, so that the scripts release what they hold (`091 §3.4`, `§5.6`, `§5.9`). `Title` pushes its own music onto the director's own cues, and disposes of it as it leaves (`091 §5.8`). Each world's `ScriptLibrary` receives the game's state and the world's music cues, for the scripts that read the story and cue music.

### Saving

The game is saved in the current slot of `UserState`, which the title screen sets (`087 §2.1`). A play scene started with `--scene` uses the last slot played, which `UserState` restores, or slot 0 if there is none. `Play` loads and saves the slot through a `SavedGame`. If there is no save, or the save can't be read, a new game starts.

The game saves only at save points, apart from the new game of Ctrl+F5. It saves each time the world raises `SavePointActivated`, even for the save point that is already current, so that what the player did since the last save isn't lost (`080 §2.4`). The save happens once no cutscene is held, so that it never catches a cutscene beat halfway. A save contains the name of the area of the room that contains its save point, or with none, the room that contains the player, because a save point's reach can cross into the next room (`089 §1.2`, `090 §3.7`). The new game started by Ctrl+F5 is saved at once. There is a save cooldown, `SaveCooldown`, 5 seconds of game time. Activating the save point of the last save again within it saves nothing, so stepping in and out of a save point's reach doesn't spin the save indicator again and again. Activating another save point always saves. Building a world sets the cooldown as though the world had just been saved at the save point it is built at. So the activation that a player starting at a save point makes saves nothing after a load, F5, a death or the save point keys, ';' and "'" (`065 §2.1`, `§3.1`, `080 §2.6`, `§2.7`). After each save that is written, `Play` calls the HUD's `ShowSaved`, which shows the save indicator (`079 §2.2`). Every frame, `Play` calls the HUD's `ShowHealth` with the player's health, its maximum health, and how many sources of continuous damage are on the player.

### Play time

`Play` runs the game state's play clock in every mode except the menu, so play time counts phasing and the map, and not the pause menu (`089 §2.2`). Putting the machine to sleep makes the window lose focus first, which opens the menu, so the time asleep doesn't count either (`089 §2.6`). A death carries the clock over to the game state read from the save, so a death doesn't take play time back (`089 §2.4`). When the scene starts to leave, whether for the title screen or to quit, `Play` stops the clock and saves its play time with `SavedGame.SavePlayTime`. Nothing else is saved, so the game still continues at its save point (`089 §2.5`).

### The load freeze

When `Play` loads a world at a save point, it freezes the player and makes it invulnerable for `PlayerLoadFreeze`, so that the player sees where they are before they can move. A player that starts at the `PlayerStart` isn't frozen, so that at the start of the game it seems to run in from offscreen (`080 §3.10`).

### Death

When the world raises `PlayerDamaged` or `PlayerHazardRespawned`, `Play` plays the matching fault of the monitor's signal ([rendering.md](../../../docs/designs/rendering.md#pipeline), `083 §5.4`). Every frame that the player is under continuous damage, `Play` sets the signal's sustained strength from the player's `ContinuousDamageTime`, and it sets the strength to 0 on the first frame after the damage stops. It sets nothing at other times, so that the look switches' key for the sustained fault still works (`083 §2.17`).

When the world raises `PlayerDied`, `Play` plays the death's fault, and starts again from the last save at the start of the first physics tick after that fault stops playing, not during the world's own tick. Building a world at a save point, or while the death's fault is latched on its line, plays the recovery's fault (`083 §5.5`). It reads the save slot again, as continuing a game does, so that what the player did since the last save is undone, and it builds the save's world at its save point. A save that isn't written yet is dropped (`080 §3.6`).

### Probes

With `--probe=` followed by a name, `Play` runs that probe instead of playing. Godot must start `play.tscn`, with `--scene`, for `Play` to see the argument. A probe runs with a new game's state, and for a probe the state is neither loaded nor saved. `Play`'s probe code is under `#if TOOLS`, because probes exist only in the editor's build (`031 §2.3`).

## Playtesting

A playtester plays from a clone of the repository. The playtester starts the game with `play.cmd`, which builds the game and runs it from the title screen, or with `godot-editor.cmd`, which builds the game and opens the Godot editor. The playtester edits maps in LDtk and configurations in a text editor. The Godot editor's Game tab has a toolbar that changes the game's speed (`017`).

A *configuration* is a set of features. A configuration is either the defaults or a JSONC file in `game/configurations/`. JSONC is JSON with comments and trailing commas. A configuration from a file is named after the file, and the file names only the features that it changes. `Play` plays with one configuration: the defaults, unless the command line names another with `--configuration=`. The '[' and ']' keys switch between configurations without restarting the world. Each configuration file is read at the time it is switched to. The window's title names the world and the configuration. `Play` also prints the title to the console, because a game embedded in the editor shows no title.

F5 reads the LDtk project and the list of configurations again, puts the current configuration into effect again, and restarts the current world. It keeps the current world and configuration by name. After F5, the player is at the world's current save point, the one last activated. The ';' and "'" keys restart the world at its previous and next save point, in the order of the world's levels.

The game's state remembers each world's current save point by its LDtk `iid`. The `iid` survives edits to the map. If the remembered save point is gone, the player starts at the world's `PlayerStart` (`024 §5.1`).

F5 and the save point keys each keep the game's state, and so does switching worlds. As a result, a restart is like a death will be.

Ctrl+F5 does what F5 does, but with a new game's state. This is like a browser's hard refresh. A new game's state has no world in it yet, so Ctrl+F5 starts in the first world, `Main`, and its new game is saved (`065 §4.1`).

An error in a file doesn't stop play, and the error overlay shows the error ([content](../content/architecture.md#errors)).

`Play` also has the debug keys, which are described by [`debugging/`](../debugging/architecture.md).

## Open questions

- It is unverified whether running the finalizers before quitting prevents the race at exit that [the tests](../tests/architecture.md) can hit. A crash from this race comes after the last frame, so it loses nothing that must persist, provided nothing that must happen is left to a finalizer. That condition is needed because .NET doesn't promise to run finalizers when a process exits.
- Which statistics the credits show is undecided, such as the number of deaths. A death reads the state from the save again, so a count of deaths must carry over a death, as the play clock does, and be saved when the player leaves (`098 §3.3`).
