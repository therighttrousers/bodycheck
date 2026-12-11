# Architecture

Relevant decision records:
- [000: Initial design](../decision-records/000-initial-design.md)
- [001: Godot's 3D physics engine](../decision-records/001-godot-3d-physics.md)
- [005: Jolt's joint motors for traction](../decision-records/005-jolt-motors-for-traction.md)
- [009: The first level loader](../decision-records/009-level-loader.md)
- [013: The world as a container of rooms](../decision-records/013-world-of-rooms.md)
- [016: Features](../decision-records/016-features.md)
- [017: The playtesting and puzzle design workflow](../decision-records/017-playtesting-workflow.md)
- [019: Carrying blocks on walkers](../decision-records/019-carrying-blocks.md)
- [022: Actions at the end of a tick](../decision-records/022-end-of-tick-actions.md)
- [027: Engine friction for walkers and carrying](../decision-records/027-engine-friction.md)
- [031: Tests in the game's project](../decision-records/031-tests-in-the-game-project.md)
- [032: Player-only situational friction](../decision-records/032-player-only-situational-friction.md)
- [044: Dialogue](../decision-records/044-dialogue.md)
- [046: Actions as async methods](../decision-records/046-async-actions.md)
- [048: Triggers set off by touch](../decision-records/048-touch.md)
- [052: The talking door](../decision-records/052-talking-door.md)
- [053: Cancelling tasks](../decision-records/053-cancelling-tasks.md)
- [055: Unhandled task failures](../decision-records/055-unhandled-task-failures.md)
- [067: Comment and doc style](../decision-records/067-comment-style.md)
- [071: Every engine step follows a played turn](../decision-records/071-every-step-follows-a-played-turn.md)
- [072: Input across the game's modes](../decision-records/072-input-across-modes.md)
- [076: Upgrading to Godot 4.8](../decision-records/076-godot-4.8.md)

This doc is the top level of the architecture docs. Every directory that has parts of its own contains an `architecture.md`, which describes that directory and how its parts relate. Such a file also links the parts' `architecture.md` files, so a reader can follow those links down to whatever level they want to work at.

## Tools

The engine is Godot 4.8, the .NET build, and it uses the Forward+ renderer. The language is C#, on .NET 10. The game targets desktop only. `scripts/dev-setup.ps1` installs the engine inside the repository, and the engine isn't on the PATH. Modelling is done in Blender.

Tests can run only after the project has been fully imported, which `scripts/dev-setup.ps1` does. The full import is needed because, on a project that hasn't been imported, gdUnit4Net's own import ends too early at Dialogue Manager's editor plugin (`044 §1.4`).

Physics uses Godot's 3D physics engine, Jolt. Gameplay is locked to the XY plane. The engine detects collisions, resolves contacts and moves bodies. The game's rules push bodies using the engine's forces and impulses. Friction is the engine's, using each body's own coefficient. A walker's traction is a motor inside the engine, and so is the player's steadying of the things it carries (`005`, `019`, `027`, `032`). The game's rules set these motors every tick. The player's friction is the exception: the game's rules set it every tick. Drag is implemented by the game, not by the engine.

Positions are single precision, as in Godot's standard builds. Play and drawing both work up to 1e5 tiles from the origin, a range far larger than any world will be (`013 §6.1`). More on physics is at [movement.md](movement.md#physics-engine).

Levels are authored in 2D, in LDtk, and their files are in `game/levels/`. They are turned into 3D when loaded. The game reads LDtk's JSON at runtime, and level loading moves to an asset pipeline only if the loading code turns out too slow, too complex or too fragile (`000 §1.2`).

Ready-made tools are preferred. The camera uses Phantom Camera 0.11.0.3, which is an addon. Dialogue uses Dialogue Manager 4.2.0, which is an addon. The choice of Dialogue Manager is provisional. The game uses its files and its C# API, and the text box is the game's own (`044 §1.3`, `§1.4`). Input uses G.U.I.D.E 0.15.1, which is an addon, through a thin wrapper of the game's own (`072 §2.2`).

## Layout

- [`src/BodyCheck.Core/`](../../src/BodyCheck.Core/architecture.md) contains the game's rules, as a C# library.
- [`game/`](../../game/architecture.md) is the Godot project. It contains the game's scenes, levels and assets. The game's code and tests are in `game/bodycheck/`.
- `docs/` contains design docs and decision records.
- `scripts/` contains scripts for setup and for release builds.
- `build/` contains release builds, which aren't in Git.
- `Godot/` contains the engine, which isn't in Git.

```mermaid
graph BT
    game --> Core["BodyCheck.Core"]
```

The arrow `game --> Core` is for the game building on Core's rules, and putting those rules on screen and into the player's hands. Core has no knowledge of the game's scenes, assets or input devices.

## Conventions

### Ticks and steps

A tick is the game's physics processing, and the engine's step comes after the tick.

When a tick starts, the engine reports on the previous step ("the last step") by calling each entity's `_IntegrateForces`. That report covers the entity's contacts and what it stands on. Then the world runs the actions queued during the previous tick with `IDefer.RunAfterPhysicsStep`. The name for that point is "after the engine's step".

On a played tick, the world calls `Entity.Step` on each entity that is live and can process, not on every entity. On a paused tick it calls `Entity.StepPaused` instead, only while `ControllersEnabled`. `Entity.Step` runs the entity's controller only while `ControllersEnabled`. Controllers see the world as it was after the last step.

After all entities have been stepped, the world runs the actions queued in this tick with `IDefer.RunAfterEntitySteps`. The name for that point is "after the entity steps".

On a played tick with `ControllersEnabled`, and not on the world's first tick, the world fires triggers and runs its `TickScheduler`, after the actions queued with `IDefer.RunAfterEntitySteps`. The triggers fired are those the player has fired since the last check, by entering them or by pressing up inside one, and also, on the first check, the `TriggerFiredBy.WorldStart` triggers. Trigger checks use the state as of the last step (`048 §1.4`, `052 §2.3`). After the triggers, the `TickScheduler` resumes the tasks whose waits have ended, such as async actions (`046 §1.2`).

The engine then steps; this is "this tick's step". Forces, impulses, motors and friction set during the tick take effect in that step. The engine doesn't step on a paused tick. So the engine steps on a tick exactly when the world plays it: only `GameModeManager` pauses and unpauses the game, and only in its physics tick, before the world's turn (`071 §1.1`). A force that doesn't change from step to step, such as a door's thrust or a platform's cancelling of its weight, is a constant force, which lasts until it is removed, rather than a force applied for one step.

Godot may draw frames between ticks, and drawing calls `_Process`. A frame may follow several ticks, or no tick may separate two frames. Because of that, the simulation is meant never to wait for a frame, but some things it depends on do. A dialogue waits on frames for its lines to be fetched and typed out, and its cutscene lasts until the dialogue ends. Leaving the map waits for a camera tween, after which `CameraRig` calls `GameModeManager.NotLookingAtMap`. Physics interpolation is on, so Phantom Camera's host finishes the tween in a physics tick, after the world's turn. The manager ends the map on its next physics tick.

The phrase "next step" is ambiguous in this context, so code calls the step about to run "this tick's step" and the step whose results it reads "the last step".

Godot runs `CallDeferred` calls made during the physics process before the engine's step, mixed with other deferred work. The game therefore queues its own actions on `IDefer`, which gives a known order (`022 §2`).

### Timing in names

A method that changes state makes the change at the time of the call, and the engine then acts on the change in this tick's step. If a change happens at another time, the method's name says when. `AfterEntitySteps` in a name marks a change made after the entity steps, and `AfterPhysicsStep` marks one made after the engine's step.

### `_Process`

In anything the simulation runs, `_Process` changes only what is drawn or heard. There it may read state, but it never changes physics state or calls what a controller would call. This rule exists so that work done between ticks cannot affect the simulation.

### Catch what you expect

Code handles only the exceptions it expects (Neil). Code never swallows all exceptions, for example with `catch (Exception)`, because catching everything hides bugs. Catching everything also stops the cancellation that unwinds a task when the task's scheduler stops (`053 §1.4`). Catching everything is acceptable if the code cleans up and rethrows. It is also acceptable if the code passes what it caught to a sink for failures that nothing else handles. The task scheduler does this with a scope's condition.

### Reading data is typed and validated

Data from files is read into types that state what the data must be (Neil). Anything that doesn't fit is an error, and the error reports where the problem is. Examples of errors are a missing value, a null value, a name outside a fixed set, and a number where a name belongs. Checks that types can't express are made immediately after reading.

Nothing is silently defaulted or skipped, except in the cases below.

Parts of a format that the game doesn't read are skipped. Saves also skip members the game doesn't know, and give a missing property that has an initializer its initial value. An LDtk entity's `Name` field may also be absent, which leaves the entity unnamed.

For JSON, reading uses `System.Text.Json`'s source generator over records. Nullable annotations are respected, and enums are read only by name (`009 §3`). The records' properties are not all `required`. LDtk's properties are all `required`. A save's properties are either `required` or settable with an initializer, though a nullable one such as `SaveData.WorldName` needs neither. `Features`' properties have defaults.

A configuration names only the features that it changes, and every other feature keeps its default. A name in a configuration that isn't a feature is still an error (`017 §2.2`).

### Comments and docs

Comments, docs and decision records are written as the "Writing comments and docs" section of the root [`AGENTS.md`](../../AGENTS.md#writing-comments-and-docs) says, with the [prose guideline](../../.agents/skills/rewrite-prose/guideline.md) for detail.

Agents imitate the prose they read, so a style spreads once it is common in the repository (`067 §2.5`). Instructions alone don't outweigh that prose (`067 §3.4`). Prose that has drifted is therefore rewritten, with the [`rewrite-prose`](../../.agents/skills/rewrite-prose/SKILL.md) skill, by a writer who can't read the old prose (`067 §3.6`).

## Exports

`scripts/build-release.ps1` exports the game into `build/windows_release_x86_64/`, using the "Windows Desktop" preset. CI runs the script on every PR, so CI fails if the export fails, and also if the export changes a file in the repository. Exporting through the script is the only supported way. The preset has no export path, because the editor doesn't create the directories that a path needs. `scripts/dev-setup.ps1` installs the Windows export templates into Godot's user data (`031 §2.1`).

The export's C# build configuration is `ExportRelease`, which leaves out the tests, the test packages and the probes, and so does `ExportDebug` (`031 §2.3`).

The pack contains all resources, and also the levels and configurations, which Godot doesn't import (`009 §4.1`). The pack excludes the tests, the test adapter's runner, the probes' sources and LDtk's backups. The build outputs are embedded in the executable, and so are their debug symbols, so that a release build's stack traces name files and lines (`031 §2.2`).

The playtester still plays from the repository, not from an export (`017 §1.1`).

## Open questions

- It is undecided where graphics settings live and what their lifecycle is (`016 §3.3`).
- It is undecided how graphics settings are saved on each machine (`016 §3.3`).
- It is undecided whether graphics settings get their own record, like `Features` (`016 §3.3`).
- It is undecided how the playtester's maps and configurations get into the repository (`017 §1.2`).
- One suggested way is Git through a GUI such as GitHub Desktop, on the playtester's own branch, with PRs as usual (`017 §1.2`).
- It is not established why agents write in the style that drifted into the repository: imitation, a trained habit, watermarking, or some mix (`067 §2.1`).
- It is untested whether framing doc comments as requirements and provisions removes most of the grammar problems (`067 §1.3`).
- It is unknown how the mitigation ages as models change, and whether a new model still needs it (`067 §3.2`).
