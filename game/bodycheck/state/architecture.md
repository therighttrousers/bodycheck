# Game state

Relevant decision records:
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [069: The map shroud](../../../docs/decision-records/069-map-shroud.md)
- [087: Save slots, user state, and menus for an artist](../../../docs/decision-records/087-save-slots-user-state-and-menus.md)
- [089: A save's location and play time](../../../docs/decision-records/089-location-and-play-time.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [092: Deleting saves, and confirming it](../../../docs/decision-records/092-deleting-saves.md)
- [094: Saving the user's state](../../../docs/decision-records/094-saving-user-state.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)
- [100: Sleeping robots](../../../docs/decision-records/100-sleeping-robots.md)
- [105: Creating entities while the game runs](../../../docs/decision-records/105-creating-entities.md)
- [106: Dialogue loops, and responses beside the line](../../../docs/decision-records/106-dialogue-loops.md)
- [107: Remembering chosen responses](../../../docs/decision-records/107-chosen-responses.md)
- [110: Showing and remapping the controls](../../../docs/decision-records/110-showing-and-remapping-controls.md)

## What it is

This directory contains the game's state: all that the story, the dialogue and the rules read or change. `GameState` is that state. It also contains the user's state, which is the same in every game (see [User state](#user-state)). The game owns `GameState`, which implements Core's `IGameState`. It also contains things that Core never sees, such as the name of each entity (`063 §1.1`).

`GameState` contains an `EntityState` for each entity, whether or not the entity has a body. An `EntityState` has the entity's ID, the name of its kind, and its name. A kind that has state of its own uses a subclass of `EntityState`, such as `DoorState`, `SwitchState` (whose state is whether a trigger, a once, a lampfly or a background prop is on), `ScriptState` (whose state is whether a script has finished), and `PlayerState`. The game and Core both find these states by ID, in the same way (`063 §1.9`, `065 §1.8`).

`GameState` contains which world is being played, the current save point of each world, which rooms the player has visited, which responses the player has chosen in dialogue, and the story as a `StoryState`. A room is identified by its name alone, because a level's name is unique in the levels file (`069 §1.3`). A response is identified by its dialogue's file and title and its own translation key (`106 §4.2`). The story contains a state for each beat, such as `TheCallBeat`. The dialogue reads and sets these, as in `Story.TheCall.InnerDoorWontCloseReason`.

`GameState` also contains the state of the facility as a whole, as a `FacilityState`. For now that is the disposition of its robots, which dialogue sets, as in `Facility.RobotDisposition = "Awake"`, and which Core reads (`100 §1.1`).

## What it is not for

State that only presents something doesn't belong here, such as what a dialogue is showing at the moment. State of Core's rules that the game doesn't read doesn't belong here either.

## Lifetime and populating

`GameState` lasts longer than any one world. A new game creates a `GameState`, and each world that is built receives it. A world is built from its data together with this state (`065 §1.1`). So what has happened survives a restart, and switching to another world and back.

`GameState` is populated lazily. Before a world is built, `Populate` adds the states that the world's entities don't have yet. A state that `Populate` adds starts from the saved data for the entity's ID, if there is data of the right kind. Otherwise it starts as the world's data says. `Populate` keeps the states that already exist. When a script creates an entity, the world populates the state of that entity alone, in the same way, through Core's `IGameStateStore` (`105 §1.4`). So a created entity gets its saved state back if it is created again with the same id. This one way of populating covers a new game, a world entered for the first time, a level that was edited and read again, and a loaded save (`065 §1.2`).

## Names

Each character is a `CharacterState` and has a name. The Voice is a character with no body. Each entity's `EntityState` is also a character, so that any entity can be made to speak.

An entity's name is the name its data gives it, such as `Bridge trigger`. No other entity in the game has the same name from data. An entity with no name from its data is named by its kind's name, such as `Door`. The player's name is `B-CON`, the name of its kind. The player's ID is `player` in all worlds, so the player's state belongs to the game and not to one world (`065 §1.3`).

An entity can be found by name only if its data names it, or if it is the player. The search covers all worlds populated so far. Each time a world is populated, names are read from its data again, because the level may have been edited (`065 §1.5`, `§1.8`).

A dialogue's speaker is looked for among the Voice and all entities populated so far. The untranslated name of a kind is also the name used for the kind's avatar (`063 §1.5`, `§3.4`).

A name is translated at the time it is read, using `Translatable` ([dialogue.md](../../../docs/designs/dialogue.md#translation), `063 §3.6`). So the game's state contains no translated text, and it follows the locale.

## Saves

A save is a `SaveData`, which is a plain record. It contains only what can't be recreated from the data of the levels. That is the world being played, the current save point of each world, the names of the visited rooms, the chosen responses, the story as the `StoryState` itself, the facility's state as a `FacilityData`, and an `EntityData` by ID for each entity that has its own state, including the player. Names come from the data, not the save. The save also contains the version of its format, which is 1, and what the file select menu shows: when the game was started and last saved, the name of the area it continues in, and its play time (`065 §3.2`, `090 §3.6`, `§3.7`). The game gives `ToSave` the area's name, because the game state has no rooms. `AreaNames` writes an area's name for a save, which is the name of its `Area` value, untranslated, or null for `None`. It also translates that name for the menu, in the context `area`, since a value's name is an identifier, not text to show (`090 §3.8`).

A save is JSON. `SaveJson` supplies the JSON type info, generated by the source generator of `System.Text.Json`, and `SaveStore` reads and writes with it (`065 §3.2`). Saves use the same options as all files the game reads, which come from Core's `JsonFiles`. Unlike those options, reading a save skips a property that the game no longer has, so that removing a property doesn't lose saves.

The record of each entity states its kind, such as `"Kind": "Door"`, so that a single map can contain all kinds (`065 §3.2`). A kind with state of its own has a state class, such as `DoorState`, and a record of what is saved, such as `DoorData`. The two are in one file, named for the state. Apart from its ID and its name, the state contains only the record. Its properties read and write the record's properties, so what is saved can never drift apart from what the game and Core see. A save can't contain the state object itself, because the state is made from the entity's configuration as well as from its record.

The story is saved as it is. `StoryState` and its beats, such as `TheCallBeat`, are Godot objects, so that the dialogue can read and set them. They contain nothing except what is saved. For a Godot object, `SaveJson` omits all members that the engine declares, such as `NativeInstance`, and keeps the members that the game declares.

A saved property is `{ get; set; }` with an initializer that says how a new game starts, so that a save written before the property existed still reads without a new version. If the type doesn't know the start, the property is `required` instead, such as a switch's, whose start comes from the data of the levels. `init` is allowed only together with `required`, as on `SaveData`'s `Version`, `Started`, `Saved`, `SavePointIds` and `Entities`. Otherwise the source generator gives a missing property the default of its type, such as null, instead of its initializer, and the save then fails to write. `SaveTest` checks that every type a save contains is free of `init` without `required`, and that none of those types contains anything that belongs to the engine.

Loading is lazy. A `GameState` made from a save creates only the player's state itself, from the player's saved data if there is any. Saved data that no world has populated yet is kept. It is written to the next save unchanged, so a save keeps the worlds that weren't entered in this session. Saved data whose ID is in no level is never used, and it remains in the save (`065 §3.3`).

`SaveStore` reads, writes and deletes saves. A slot is a number, from 0 to 99, and each slot has its own file, `game-NN.json`, where `NN` is the slot in two digits, in one directory that `SaveStore` receives as a parameter, so the tests can use a temporary one. The game's directory is `user://saves` (`065 §3.4`, `087 §1.1`, `§1.2`). The prefix `game-` leaves room for files of other kinds in the directory. `GetGameSaveSlots` reports which slots contain a save, for the file select menu.

`SavedGame` is the save in one slot, as the game is played. It loads the slot's save, or starts a new game if there is none, saves the game, and saves the play time alone when the player leaves (`089 §2.5`). It logs a failure to read or write instead of throwing it, so that the game goes on. The play scene uses it, and the file select menu uses `SaveStore`, because it works with every slot.

`StateFile` reads and writes the files of both the saves and the user's state. It writes a temporary file and then renames it over the old file, so that a crash during writing leaves the last file intact. A save that can't be read, doesn't parse, or has a different version is renamed to `game-NN.bad.json`, so that a new game doesn't overwrite it. Loading such a file throws.

Reading, writing and deleting report every failure of the file system or of the data as a `StateFileException`, so that callers catch one type. Its message includes the reason, so that a caller can log the message alone (`092 §1.5`).

## Play time

`GameState.PlayClock` is a `PlayClock`, which measures the game's play time in real time with a `Stopwatch`. A stopwatch reads a monotonic performance counter, so neither the engine's time scale, which `GameplaySpeed` and the slowdown for a phase change, nor the frame rate changes what it measures, and no deltas of frames are added up. A clock starts stopped, from the play time of the save, or from zero in a new game. The game runs and stops it. Play time is saved with the game, and `PlayClock` is settable, so that a game state that replaces another, as after a death, can carry on with its clock (`089 §2.1`, `§2.3`, `§2.4`).

## User state

`UserState` is the user's state. It is an autoload, so it lasts for the whole process, and `UserState.Current` is the only instance. It contains the current save slot, and whether the player chose the language. The title screen sets the slot when the player chooses one, and the play scene loads from and saves to it, because Godot's change of scene passes no arguments (`087 §2.1`).

`user://user.json` contains the current slot, the language, whether the window is fullscreen, the volumes of the buses that the options menu has sliders for, and the bindings of keys and buttons (`087 §2.2`, `§2.3`, `094 §2.1`). `UserState` stores no copy of a setting that the engine stores, because a copy could drift from the engine's state. Instead, it contains a table of settings, each with its key in the file, a getter that reads the engine and a setter that applies a value to it (`087 §2.4`). To add a setting, add an entry to the table, and call `UserState.Current.RequestSave` wherever the setting changes.

`UserState` restores the file when it enters the tree, before the first scene does, even a scene started with `--scene`. A setting that the file lacks keeps the engine's default. Whatever changes a setting, or the slot, requests a save afterwards. The file is written once no request has come for half a second, so that dragging a slider writes it once, and also when the game quits (`087 §2.5`).

The language is saved only if the player chose one, so that the game follows the operating system's language until then (`087 §2.6`). The window's mode isn't saved while the game runs in the editor's Game tab, because Godot ignores changes to it there (`094 §1.2`).

The bindings are saved by the names of the action and the input, such as `"Jump": "Space"`, with one group for the keyboard and one for the gamepad. Only those that differ from the defaults are saved, so a new default reaches every player who didn't change that action (`110 §4.6`). The stick that moves the player is saved in the same way, only if it isn't the default. The names come from `RemappableAction` and Godot's enums, so never rename or remove a `RemappableAction` after a release.

A file with an invalid value is renamed to `user.bad.json` and logged as an error, and none of it is applied (`094 §2.2`). A headless run, such as the tests, neither restores nor saves the user's state, so that neither can affect the other (`094 §1.1`).

## Adding to the state

To add a field to a kind that has state, add it to the kind's record, such as `DoorData`. The new field's initializer says how the kind starts. The kind's state gets a property that reads and writes the field, such as `DoorState.LastAction`. If the game owns the field, that property is public and settable. If Core's rules own it, the property is read-only, and an explicit implementation of Core's view sets the field. A new field needs no other change, because saving, loading and the handling of old saves all follow from the record.

To add a flag to the story, add a property to its beat, such as `TheCallBeat.InnerDoorWontCloseReason`. The flag's property is `{ get; set; }`, with an initializer that says how a new game starts. A new flag needs no other change.

To add a new beat to the story, create a file named for the beat, such as `TheCallBeat.cs`. Define a subclass of `RefCounted` that has the beat's flags and other data. Add a property for it, such as `TheCall`, to `StoryState`, declared `{ get; set; } = new();`.

To add a new kind with state, create a new file that contains the state and the record. The state should extend `EntityState` and override `Saved` to return its record. The record should extend `EntityData`. Add a `[JsonDerivedType]` line in `EntityData.cs` for the record to give the name by which a save identifies the kind. That name must never change after saves that use it exist. Add a case in `GameState.Populate` for the kind that makes the state from the saved record, or otherwise from the configuration.

## Two views of one state

Some pieces of state are owned by Core's rules, such as a door's `LastAction`. Core's view sets such a piece, through an explicit implementation of Core's interface. The game's view can only read it. So the game changes such a piece only by asking for an action. GDScript sees only public members, so it can't set such a piece at all (`063 §1.6`).

The player's abilities and maximum health, and the facility's state, are owned by the game. They are public and settable. Core's view can only read them. The player's health itself isn't game state: it belongs to the world, and Core's rules own it (`080 §6.2`, `§6.4`). The visibility of a member shows who owns that piece of state.

## Conventions

The types of what the game's view contains are usable by GDScript and dialogue files. So the view has no enums: a door's `LastAction` is `"None"`, `"Open"` or `"Close"` in it. The one exception is `GameState.Started`, a public `DateTimeOffset`. Methods are outside this rule, such as `GameState.ToSave`, which receives a `DateTimeOffset` and returns a `SaveData`. The explicit implementation of Core's view is placed at the bottom of each class (`063 §1.10`).

The state class of a kind and its record share one file, and in that file the record comes first.
