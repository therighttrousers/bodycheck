# 105: Creating entities while the game runs

Status: closed.

## Context

Work on issue #143, the first repair, incited this on 2026-12-26. A script will place a power cell in a dock. The power cell is an entity of its own, so that the game can do more with it than show it. That needs part of issue #136, which is to create entities while the game runs.

Neil wrote `IScriptWorld.CreateEntity(EntityConfig)`. While reviewing it, Claude found that a created entity isn't readied and has no state in the game state. Neil then asked what creates the entity again when a saved game is loaded.

What there is now (Claude, from the code):

- A world is built from its levels' data and the game state (`065 §1.1`). Nothing records that a script created an entity, so a load, a death or a restart loses it.
- Removal has the same gap. An entity from a level that a script removes is back when the world is built again.
- `GameState` retains saved data for an id that no world has populated yet, and uses it when a state with that id is created. So an entity that is created again with the same id can get its saved state back.
- `WorldStart` triggers are fired in the world's second tick, so what they create is missing from the first frames.

Goals:

- A world that is built again contains the entities that scripts created, from the first frame (`102`).
- The code that restores a created entity is in the script that creates it (Neil).
- Editing a level doesn't leave a created entity in the wrong place.

Anti-goals:

- One script that runs at the world's start and creates again everything that other scripts created (Neil).
- Restoring entities that don't last, such as rockets.

## 1. Creating an entity

- [x] 1.1 Can a script create a control entity?

  Decision (Neil, as Claude suggested): no. A script can already sequence, branch and wait. The world checks routes only when it is built, and the targets of routes are fixed then.

- [x] 1.2 What happens if the id is already in use?

  Decision (Neil): `CreateEntity` throws. A script either creates only one entity, ever, or derives the new entity's id from the id of an existing entity. For example, the power cell's id is derived from the dock's.

- [x] 1.3 When is a created entity readied?

  Decision (`050`, which this follows): at once, as `IController.Ready` already promises.

- [x] 1.4 How does the game state get a state for a created entity?

  Neil: `IGameState` has to cooperate in creating entities. `GameState.Populate` already does what is needed for each configuration, including reading the saved data.

  Options:

  - (a) `IGameState` gets a method that receives an `EntityConfig`. `Entities` then uses `WorldData`, which is a new arrow but no cycle. Every controller can see the method.
  - (b) `Simulation` defines an interface that extends `IGameState` with that method, and `WorldNode.Build` receives it. There is no new arrow, and controllers don't see the method.

  Decision (Neil, as Claude suggested): (b), as `IGameStateStore`.

- [x] 1.5 Scripts now use `WorldData`, for the configuration that they pass to `CreateEntity`. `056 §2.6` decided against that for now, so that what scripts do depends on the live world and not on the level's data.

  Built so (Neil): `CreateEntity` receives a configuration.

  Claude: a script still can't read the level's data, so the reason in `056 §2.6` still holds. This supersedes only its rule that `Scripts` doesn't use `WorldData`.

## 2. Restoring created entities

- [x] 2.1 What creates the entity again when the world is built again?

  Options:

  - (a) The game state saves the configuration and the place of each created entity, and the world builds them with its own. Scripts do nothing. But the save then contains configurations, whose types change often, and a place that goes stale when the level is edited. Removals must be recorded too, and entities that don't last must be left out.
  - (b) The script restores what it did. `IScript` gets a second method, `Restore(IScriptWorld)`, which does nothing by default. The world calls it while it is built, if the script has finished in this game. `Run` and `Restore` can call the same method to create the entity. It isn't `async`, so it can't wait. It can also remove an entity again, which closes the gap in removal.
  - (c) The script runs for as long as the world does, from a `WorldStart` trigger. It creates the entity at once if the game state says so, and otherwise waits for the event that leads to it. This needs nothing new. But the entity is missing from the first frames, and each script needs a flag of its own in the game state.
  - (d) The entity that the created one belongs to restores it. The dock becomes a kind with a controller and a saved `HasPowerCell`. This suits a dock, but it moves the work from the script into Core, and it doesn't suit an entity that belongs to no other.
  - (e) Nothing is created. The level contains the power cell, hidden and disabled as the player's block is, and the script shows it. This suits entities that are known in advance, but it needs a second entity placed for each dock, and it doesn't suit a swarm.

  Decision (Neil, as Claude suggested): (b).

  Rationale (Claude): it follows `065 §2.3`: what a beat did is put back by state, not by replaying the beat. It also does for scripts what `Ready` does for controllers.

- [x] 2.2 Under §2.1 (b), how does the world know that a script has finished?

  Options:

  - (a) A `Script` entity gets a saved state, `HasFinished`, which its runner sets when a run finishes.
  - (b) The world always calls `Restore`, and each script reads the game state to decide what to do.

  Decision (Neil, as Claude suggested): (a). A script that must know how many times it has run stores the count in the game state itself, in a field created for that script (Neil).

  Rationale (Claude): (a) needs no flag for each script. A script that is cut short isn't restored, and its `Once` runs it again from the start, as now (`065 §1.6`). A script that never finishes, such as `Test_NBodySimulation`, isn't restored either, and creates its entities each time it runs. A script whose effects can later be undone, such as by taking the power cell out, must still read the game state in `Restore`.

- [x] 2.3 Under §2.1 (b), when does the world call `Restore`?

  Options:

  - (a) In the world's `_Ready`, before the controllers are readied. Created entities are then readied with the rest, lowest first (`102 §2.1`).
  - (b) In the world's `_Ready`, after the controllers are readied. A script then sees every other entity in its restored place, and a created entity is readied at once, as it is during play. But an entity from the level can't come to rest on a created one.

  Decision (Neil, as Claude suggested): (b), because scripts derive the places of what they create from other entities.

- [x] 2.4 Can a script run again after it is restored?

  Found while building (Claude): yes. A `Once` turns off only when its whole step finishes. If its step is a `Sequence` that starts with a script, and the game is saved while a later step runs, the script has finished but the `Once` is still on. After a load, the world restores the script, and the player can then set off the whole `Sequence` again. `CreateEntity` then throws, because the id is in use.

  Built so (Claude): `Run` must check whether the entity exists before it creates it, and the contract of `IScript.Restore` says so. The alternative was for `CreateEntity` to return the existing entity, but that would hide the mistakes that §1.2 is meant to catch.

## 3. Configurations

- [x] 3.1 How does the compiler reject a control entity's configuration in `CreateEntity`?

  Neil tried an abstract `EntityConfig.Body`, but found no way to make an enum that is a subset of `EntityKind`. The code relies on switches over the enum, because the compiler checks that they cover every kind.

  Options:

  - (a) `EntityConfig.Body`, with `EntityKind` as it is. Switches over bodies still need an arm that throws for control entities.
  - (b) Two families of configurations, for bodies and for control entities, each with an enum of its own. Both contain an `EntityPlacement` record with the `Id`, `MapOrigin`, `MapSize` and `MapColor` (Neil). It is the record that issue #362 proposes.

  Decision (Neil, as Claude suggested): (b), as `BodyConfig` and `ControlConfig`, with `EntityConfig` as a small common base for the placement and the name.

  Rationale (Claude): `ConfigsById`, names and the game state treat both families alike, so they need the base. `HasBody` and the arms that throw are then no longer needed.
