# 065: Persisted game state

Status: open. Settled: the split into PRs (§0), the player with a constant id (§1.3), the game state outlives worlds (§1.1) and is filled in lazily (§1.2), what moves into it (§1.4), one state for a `Once` and a trigger (§1.6), the test worlds (§1.7), switch states in Core's view (§1.9), names worked out per world (§1.10), putting a door back (§2.3), debug restarts (§4.1), names from LDtk, for every entity (§1.5, §1.8), save points (§2.1), saving (§3), and the playtester's controls (§4.2). Open: what a death restores (§2.2), to be settled once there is death, or else to become an open question when the record is closed.

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

Issue #2, persisted game state, incited this on 2026-11-23. It asks for one typed record of what has happened, which saves, death, world changes, dialogue conditions and the map read. A save file is that record, as typed, validated JSON. The idea to settle is that the world is a function of the LDtk data and the game state. Death is then "build the world again at the last save point", the path F5 and the respawn keys already take, rather than a rewind of its own. The catch: a world change has to be in the state as it happens, or dying would undo it.

What there is now (Claude, from the code):

- `GameState` (`063`) is made fresh from a `World` each time `Play` builds one, so every build, including F5 and the respawn keys, is a new game.
- `GameState` contains each entity's name, the player's abilities, and each door's `LastAction`. Names are derived from the world's data.
- Some state outlives a beat but isn't in `GameState` yet (`063 §1.7`): whether each `Once` has run, in its `OnceRunner`; whether each trigger is on, in its `TriggerRunner`; which world is loaded, in `Play._worldIndex`; and each world's current respawn, in `Play._respawnIds`.
- No death builds the world again yet, because there are no hazards.
- Settled but not built: `GameStart` and `WorldStart` (`064 §2.2`); a `Once` per game in the game state (`064 §2.3`); and which world is loaded in the game state, starting in `Main`, with switching resetting nothing (`064 §2.5`).
- Leaning: debug restarts keep the game state (`064 §2.4`).

Principles that bear on it ([high-level-design.md](../designs/high-level-design.md#experimentation-and-failure-have-low-cost)): save points are frequent; quitting saves at the last save point, with no loss of world state or inventory; and death restores everything.

Goals:

- A world built again, from a restart, a death or a load, is whole: every beat the player is past stays past, and nothing is halfway.
- There is one source of truth for what has happened (`063 §1.7`: a single class first, a separate save file only if it fails).
- Devs, whose levels and state classes change often, aren't bitten by saves that no longer fit (`063 §1.7`).

Anti-goals:

- Hazards and death themselves, beyond the rebuild a death will require.
- Save slots, a title screen, and menus for saving and loading, unless they are needed to test the rest.

## 0. How the work is split

- [x] 0.1 Neil requested smaller PRs: first get ready to persist, then persist in a later PR. Claude gave this order:
  1. The player as a control entity's start, with a constant id (§1.3). It is small, and the next PR leans on it.
  2. The game state outlives worlds, in memory only. It includes §1.1, §1.2, §1.4, §1.6, a door put back by its state (§2.3), and debug restarts that retain the state, with a key for a new game (§4.1). A door has to be put back in this PR, not the saving one: once F5 retains the state, a door whose `LastAction` is `Open` is built closed.
  3. Names from LDtk (§1.5), whenever, but before saving.
  4. The save file (§3), and death once there are hazards.

  `GameStart` (`064 §2.2`) needs none of these, and can be part of any of them, or on its own.

  Decision (Neil): this split.

- [x] 0.2 Neil found more PRs while planning the second one:
  - Replacing `Default` with actions that name what they do. It comes before the second PR, since a `Once` that answers switching actions needs it (`066`).
  - Removing `RoomLibrary` (§1.7).
  - `GameStart` and `WorldStart` (`064 §2.2`), in a PR of their own.

## 1. What the game state is

- [x] 1.1 Lifetime.

  Decision (Neil, as Claude suggested): the game state outlives worlds. It is made once for a new game or, later, read from a save, and is handed to every world built, as `064 §2.5` implies.

- [x] 1.2 Entity states across worlds. They are made from a world's data now.

  Options:

  - (a) Filled in for every world when the game starts, from all of them.
  - (b) Filled in for a world the first time it is entered, and retained after.
  - (c) Only what differs from the world's data is stored, and the rest is derived each build.
  - (d) Each build fills in the states its world's entities lack, from their data, and retains those it has.

  Claude found that (b) becomes (d) as soon as a level is edited, because `Reload` reads the files again, and a new entity has no state. Claude also found that (d) is one path for a new game, a world entered the first time, an edited level and a load.

  Decision (Neil): (d), lazy.

- [x] 1.3 The player's state is the game's, not a world's.

  Claude found that every world has a player entity of its own, with its own id, so abilities stored under the player's id would differ from world to world. Neil was already considering this change: `PlayerStart` becomes a control entity, marking where the player starts, rather than the player itself. Under it, the player gets a constant id, `player`, like the player's block, which has `player-block` and is on no map. A few `EntityConfig.Player`s made in code change their ids.

  Decision (Neil): do so, in the first PR of §0.1.

  Claude built the following. `EntityKind.Player` and `EntityConfig.Player` became `EntityKind.PlayerStart` and `EntityConfig.PlayerStart`, a control entity that responds to no action. The world builds the player itself, as the first of its entities, so that it is stepped first. The player is built at the current respawn or else at the `PlayerStart`, and its look comes from the asset library's `GetPlayerVisual`. The player's id and the player's block's id are `Constants.PlayerId` and `Constants.PlayerBlockId`. The game state makes the player's state itself, not from a configuration.

  Neil moved the LDtk project's `PlayerStart`s to the `Control` layer, tagged `Control`. Nothing refers to one of them by its `iid`. Neil notes, and accepts, that the intro's run off the ledge can now be started at the game's start only by a trigger.

- [x] 1.4 What moves into the game state: whether each `Once` has run (`064 §2.3`), whether each trigger is on, which world is loaded, and each world's current respawn.

  Decision (Neil): all four, including a trigger's being on. An enum is to be used rather than a bool, if either has more than two states (§1.6).

- [x] 1.5 Names.

  Claude found that an entity's serial is the shortest start of its id that tells it from the others of its kind in its world. So adding an entity to a level can lengthen another entity's name, and a name that is saved, or written in a dialogue file, goes stale. Neil said this is evidence against naming entities automatically.

  Option: a `Name` field on entities in LDtk. The kind and the start of the id would be a convention for what to write there, not a rule in code. It is possibly easier to translate, since names are then data a translator sees. Claude found that nothing finds an entity by name yet; names only show a speaker, and find its avatar.

  Decision (Neil, as Claude suggested):

  - There is an optional `Name` field on every kind of entity in LDtk. The kind and the start of the id, such as `Door a6d1`, is a convention for what to write there, not a rule in code.
  - An entity with no name is known by its kind's name, such as `Door`. It can't be found by name, so no name is made up, and none goes stale.
  - Names are unique across the project, not just in a world, and the reader checks that they are, because dialogue files are the game's, not a world's, so a line may query an entity in another world. This supersedes §1.10.
  - A name is translated whole when it is read, rather than from the `{kind} {serial}` pattern. Getting names from LDtk into the translation template stays unbuilt.

- [x] 1.6 Merging a `Once`'s state with a trigger's.

  Neil asked what the issues are. Claude found that the two behave alike: a trigger that is off finishes at once when set off, a `Once` that has run finishes at once when it is reached, and while either runs, what reaches it joins the run. The only difference is who switches it. A trigger is switched by actions (`TurnOn`, `TurnOff`, `ToggleOnOff`) and its `StartsOn`; a `Once` switches itself off by running. So one state, on or off, stored per control entity by id, would do for both. The issues:

  - When a `Once` turns off: as it starts or as its step finishes. If it turns off as it starts, a world built again in the middle, by a death or a load, never finishes the beat, which is halfway. If it turns off as it finishes, the beat runs again from its start, which is whole as long as a beat's steps can run twice, as requesting a door to open again can (`063 §1.2`). Claude: turn off as it finishes. Its running is the runner's, in memory, and is never saved, so it needs no third state.
  - Whether a `Once` answers `TurnOn` and the rest once merged. Answering them arms it again, which is new power for level designers, such as a beat once per something. Refusing them preserves `Once` meaning once. Claude: it answers them, since uniformity is cheap here, and a `Once` that no one switches behaves as it does now.
  - Control entities have no state in the game state now; only entities with bodies do, with names. Control entities would get one, with an id and whether it is on, and no name.
  - A third state. Claude can't find one: a trigger that is on but hidden, or spent but showing, is presentation, not state. So a bool for now, and an enum if a third state turns up.

  Decision (Neil): merged, as Claude suggested. A `Once` turns off as its step finishes. It answers `TurnOn`, `TurnOff` and `ToggleOnOff`, as a trigger does. Control entities get states of their own in the game state. The state is a bool, since neither Neil nor Claude can find a third state. Neil: `Reentry.Once` is to be removed, rather than made more elaborate, because a reentry policy shouldn't read or write the game state.

- [x] 1.7 The test worlds' state (`064 §2.6`).

  Claude found that ids don't clash: LDtk's ids are unique across the project, and the room library's ids are the room's name and a tile, such as `Test 7,2`, unique among its rooms. Neil said that playtesters' test state in the save could help, and asked whether worlds' states should be isolated from each other. That would make test state easy to leave out of a save, at the cost of a dictionary per world in `GameState`. Claude answered that the only thing that is a world's own is its current respawn, a dictionary by world name. Every other state is found by an id that no other world uses, so `GameState` needs no level of worlds. Claude: isolation, if wanted, is `Play` owning more than one `GameState` and choosing which one a world is given, such as one per library room, with no change to `GameState`. Until isolation is wanted: one game state for every world.

  Claude found, at Neil's question, that the only test worlds `Play` builds with the game's state are `RoomLibrary`'s, `Phase` and `Look`. Tests and probes build their own.

  Decision (Neil): remove `RoomLibrary`, in a PR of its own. `Look` moves into the LDtk project. The `Phase` room isn't needed for playing, and stays only where the phase probe needs it, among the rooms that tests and probes measure in. Then every world `Play` builds is from LDtk, and one game state for all of them is the game's.

- [x] 1.8 Names for control entities, raised by Neil.

  A dialogue should be able to query whether a trigger is on, to know whether the player can do something. Finding the trigger by its `iid` is awful. Leaning (Neil): every control entity can be named, along with §1.5's names for entities with bodies.

  Decision (Neil, as Claude suggested): every entity can be named. One lookup finds any entity's state by name, switches included, as `GetEntityNamed("Bridge trigger").IsOn`. So every entity, control entities included, has a state, as a character. This supersedes §1.9's state with no name.

- [x] 1.9 Core's view of a `Once`'s or a trigger's state (§1.6).

  Decision (Neil, as Claude suggested): one `IGameState.ISwitchState`, with `IsOn`. It is found by id with `GetEntity<T>`, as every other entity's state is. Its only writer is its runner. On the game's side, it is a state with no name, since a control entity isn't a character. Neil considered an `ITriggerState` and an `IOnceState`, which can come if they are needed.

- [x] 1.10 Names under lazy filling (§1.2).

  Decision (Neil, as Claude suggested): each build works out the names of its world's entities again, and checks that they are unique within that world only. This holds until names come from LDtk (§1.5).

## 2. Death and save points

- [x] 2.1 What is a save point?

  Options: (a) every `Respawn`, which the player reaches by coming near, so save points are frequent by construction; (b) a kind of its own. Claude: (a) for now.

  Decision (Neil, as Claude suggested): (a).

  Neil said that saving only at save points makes it easy to save in a good state. Saving whenever the state changed would save in the middle of a dialogue that changes it. A crash then could leave a game with no way to win, and nothing to tell the player it is broken.

- [ ] 2.2 What does a death restore? Under the issue's idea, the world is built again from its data and the game state, at the current respawn. So blocks and platforms go back to where the data puts them. World changes stay, since they are in the state as they happen. Nothing is snapshotted.

- [x] 2.3 A beat that ends with something moved, such as a door opened, is put back by its state, not by replaying how it got there. A door moves straight to the stop of its `LastAction` (`063 §1.7`). How do controllers take part? It is a step in their life cycle, such as one run when the world is built, after `Ready`.

  Claude gave the options:

  - (a) The door moves straight to that stop, by `MoveAndCollide`, in a new step of its controller's life cycle, run once the world is built, as `063 §1.7` sketched. So something under the door can still stop it.
  - (b) The door is built at that stop.

  Decision (Neil): (a). Controllers will generally need to do things of their own to make their entities agree with the game state, so the hook is built now.

## 3. Saving and loading

- [x] 3.1 When is the save written?

  Options: on quit; whenever the current respawn changes; whenever the state changes. Claude first said on quit and when the current respawn changes, so that a crash loses no more than a death would.

  Decision (Neil, as Claude then suggested, from Neil's reason in §2.1): write only at save points, when the current respawn changes. Writing on quit or on a world switch could catch a beat halfway, as writing on every change would, and the high-level design says quitting saves at the last save point.

  Quitting writes nothing, because the file has the last save point already. If a cutscene is held when the respawn changes, as when a script carries the player past one, the write waits until no cutscene is held. A once whose step is running is saved on, and so replays (§1.6). A new game (§4.1) is written at once, as a state known to be good. The debug keys that restart at another respawn write nothing. A passage between worlds, when there is one, gets a save point of its own.

- [x] 3.2 Format.

  The format is typed, validated JSON, by `System.Text.Json`'s source generator (architecture.md, conventions). `GameState` and its entity states are `RefCounted`, for GDScript and dialogue files. The source generator would see Godot's own public members too.

  Options: (a) serialize them, ignoring Godot's members; (b) a plain record type for the file, which `GameState` is made from and writes. Claude: (b), as the file's own type, and the game's only other shape of the state. It fails `063 §1.7`'s "single class first" in letter, though not in spirit, because the file is written from the state and never read by anything but its constructor.

  Decision (Neil, as Claude suggested): (b).

  The file contains only what the levels' data can't make again: which world is being played; each world's current respawn; and what is saved of each entity with state of its own, namely the player's abilities, each door's `LastAction` and each switch's `IsOn`. Names come from the data.

  Claude built it first as a map per kind, by id, read into and written from `GameState` by hand. Neil objected that tracking something new then means changing the file's record, the state's class, `GameState`'s constructor and its writing, which humans will have trouble keeping in step. It was then changed (Neil, as Claude suggested). Each kind's state stores what is saved of it in a record of its own, which is all the state has besides its id and its name, and the state's properties read and write the record's fields. The file has one map of these records by id, with polymorphic JSON saying each record's kind. A record's initializers are how its kind starts, so a save from before a field was added reads with no new version. A new field is then one record field and one property, side by side in one file. A new kind is that file, a line naming its record's kind for JSON, and a case in `Fill`, as before. Neil: the state classes moved out of `GameState`, one file per kind.

  The story, which the dialogue reads and sets, was first kept the same way: a Godot state and a plain record for each beat, since the serializer writes a Godot object's engine members too. It was then changed (Neil, as Claude suggested): the save is read and written with the generated code changed to leave out of a Godot object what the engine declares. So the story and its beats are saved as they are, and a flag is one property. Entities retain their records, since a state is made from its configuration too.

  A saved type's properties are `{ get; set; }` with their starts as initializers, or `required`. They are never `init` alone, because the source generator skips the initializers of `init` properties for a field that a file lacks. A test checks every type a save contains (Neil found the problems, Claude).

  Saves and configurations are read with the same options, from one place in Core (Neil, Claude): nulls only where allowed; enums by name only; comments and trailing commas allowed; and the properties' own names, as configurations already had them, rather than camel case. One difference: a save skips a property the game no longer has, where a configuration rejects it (Neil, as Claude suggested), so that removing a state's property doesn't lose saves. This is safe because only the game writes saves, so such a property can't be a typo. A kind the game no longer has is still an error.

  Making `GameState` itself the file's type, or a view of it by reflection, was set aside, because the source generator would see Godot's members, and dialogue files and GDScript need real properties, with the visibility that says who owns each.

  The file also has a version, 1, from the start, and when the game was started and when it was last saved. A loaded save doesn't make states itself. `Fill` makes each state an entity lacks, as now, from the save's value for its id if there is one, else from the data, so loading is the lazy path of §1.2 too. Saved values for worlds not filled in yet are written again as they are.

- [x] 3.3 A save that no longer fits: an entity id no longer in the world; an entity with no state in the save; a field renamed.

  Options:

  - (a) An error, as for any data, and devs start a new game.
  - (b) Entities gone from the world are dropped and new ones start as their data says, as configurations are forgiving of what they leave out (`017 §2.2`).
  - (c) A version number, and migrations once there are players.

  Claude: (b) for ids, (a) for anything else, and (c) once a build goes to someone outside.

  Decision (Neil, as Claude suggested): (b) for ids, which lazy loading does by itself. An id in no level is never used, but stays in the file, harmless, because telling it from an id in a world not entered yet would require every level, and a level with an error, which leaves an empty world, would then drop the save's state. A new entity starts as its data says. A respawn that is gone means the `PlayerStart`, and a world that is gone means the first world.

  A file that doesn't parse, or isn't version 1, is an error. It is logged, and the file is renamed aside, so the game starts a new one and nothing is lost unseen, rather than the game refusing to start. Migrations (c) come once a build goes outside.

- [x] 3.4 Where the save goes: one file in `user://`, for now.

  Decision (Neil, as Claude suggested): `user://saves/default.json`. It is written to a temporary file and then renamed over the old one, so that a crash while writing leaves the last save whole.

  Launching the game, from the editor too, continues the save; Neil said he'll want this more as the world grows. Ctrl+F5 starts a new game. Probes neither read nor write the save, so that they measure the same thing each time.

- [x] 3.5 Several save files, later (raised by Neil).

  Decision (Neil, as Claude suggested), on what is cheap now:

  - A save is a slot, `user://saves/<slot>.json`, with one slot, `default`, so that slots are a folder to list.
  - Reading and writing a slot is a store's job, apart from the state, which only turns itself into the file's record and back.
  - The file says what a menu of slots would show: when the game started, when it was last saved and its world, and play time when a menu wants it.
  - `Play` owns the current slot.
  - A new game is one in the current slot.

  Remembering the last slot, which needs a settings file, waits for a second slot.

## 4. Debug restarts and new games

- [x] 4.1 `064 §2.4` was leaning (a): F5, `;` and `'` keep the game state. Then a key for a new game is needed, and, once there is a save, one to drop the save.

  Decision (Neil): those keys retain the game state, which settles `064 §2.4` as (a).

  F5, which reads the levels again, retains it too, with what changed filled in lazily (§1.2). Ctrl+F5 starts a new game, as a browser's hard refresh does. Starting a new game is mostly something for an in-game menu to have.

- [x] 4.2 What the playtester's controls do with saves, so that a playtest of a puzzle starts from a known state (`017`).

  Neil said snapshots would restore more finely, but are a lot of extra work; a save is the finest restore there is. Claude said a save is a known state already, since one is written only at a save point. So it starts a puzzle at its respawn with the world as it was then. It also outlives edits to the level, since the state is filled in lazily by id, where a snapshot would go stale.

  Decision (Neil and Claude): saves are the playtest's checkpoints, with no snapshots. The playtester gets fine control of save slots, named ones too. Starting from a checkpoint copies it into the slot being played, so that playing doesn't overwrite it. A checkpoint changes only when it is saved on purpose. A slot's name is checked, so that it stays in the saves' folder and clashes with nothing the store writes, such as a slot's file kept aside.

  This needs a way in, which waits for an in-game developer menu, rather than a console, which would need a language of commands. Until then, a slot's file can be copied by hand.

## 5. Built in the second PR

- [x] 5.1 Claude found these while building, and built them so.
  - A door is put back only when something has requested it to open or close since the game started. Claude built it first so that a door was put back only when its `LastAction` differs from the action its place in the data counts as (`StartsClosed`). Neil found in play that the first door the player meets starts half open and must stay so until it is first requested, whichever stop it is nearer. Neil changed it: `OpenableAction.None` is a door's `LastAction` until it is first requested, which supersedes `063 §1.2`'s start from the data's place.
  - `StartsClosed` now only says which way a door's first toggle goes.
  - `LastAction` says what was last requested, not whether the door is open, since something in the way may have stopped the door. Dialogue and scripts have one more value to check, but learn more: whether a door has ever been requested.
  - `RestoreGameState` runs at the start of the world's first tick, on either path, played or paused, rather than when the world is built, because `MoveAndCollide` needs the world in the engine's space.
  - Ctrl+F5 does what F5 does, with a new game's state. That state has no world yet, so it starts in the first world, `Main`, at its `PlayerStart`, as a new game does (`064 §2.5`).
  - A dialogue's speakers are found among the Voice and the entities of the world last filled in, since names are unique only in a world (§1.10).
  - `Reentry.Once` is gone (§1.6). A `Once` joins, as a trigger does, and its switch says whether it runs.

## 6. Built in the third PR

- [x] 6.1 Claude found these while building names (§1.5, §1.8), and built them so.
  - `Name` is the one field an entity may leave out of its data. An entity without it, such as one of a kind whose definition lacks it, or a test's entity, has no name, as one whose `Name` is null does.
  - A name mustn't be blank, or start or end with white space.
  - Every entity has an `EntityState`. A trigger's and a once's is a `SwitchState`, a door's is a `DoorState`, and every other entity's is a plain one.
  - All states are found by id in one way.
  - A dialogue's speakers are found among the Voice and the entities of every world filled in so far, since names are unique across the project. This supersedes the speakers bullet of §5.1.
  - Entities with no names share their kind's name, and so their avatar, so any of them will do.
  - A name that a state still has from before an edit goes to the entity whose data gives it now, when that entity's world is filled in.
  - An entity named as the player is, `B-CON`, is an error.
