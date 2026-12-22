# `game/bodycheck/tests/`

Relevant decision records:
- [031: Tests in the game's project](../../../docs/decision-records/031-tests-in-the-game-project.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)

## What it is

This directory contains all the tests. They use gdUnit4Net, and a plain `dotnet test` runs them. The tests belong to the game's project and are compiled into the game's assembly, because gdUnit4Net runs tests inside Godot and Godot loads only the project's assembly. Only the editor's build, `Debug`, contains the test packages and the tests, and exports leave out the test packages and the tests (`031 §2.3`).

## What it is not for

Measurements that print their findings for use in tuning don't belong here. Those are probes.

## How tests run

A suite marked `[RequireGodotRuntime]` runs inside Godot, and a suite without that mark runs without Godot. Any suite that uses Godot's types must have the mark, because gdUnit4Net's analyzer requires it. This applies even to a suite that only uses Godot's vectors, although vectors work without the engine.

For marked suites, Godot runs headless at a fixed frame rate, so physics ticks faster than real time. Godot runs them under the game's settings, and they can load anything in the game by its `res://` path. Godot loads the main scene but doesn't run it, and the autoloads are in the scene tree (`031 §1.1`). `UserState` neither restores nor saves the user's settings in a headless run, so the tests start with the engine's defaults (`094 §1.1`).

## Levels and worlds

A test reads the game's levels by `res://` path to check that its worlds read.

`RoomRun` builds a world from a single room, with the game's asset library, and steps that world with the player's input. Every suite that frees a world calls `RoomRun.FreeAndFinalize`, which frees the world, then runs the pending finalizers with `Finalizers.RunPending`. This is because Godot can crash on exit if a C# finalizer runs while Godot's .NET shutdown is releasing the same objects, a race inside Godot (godotengine/godot#89188, #92076, #123521). The race is still in Godot 4.8 (`076 §1.1`).

## Exceptions

gdUnit4's `AssertThrown` checks the innermost exception, not the exception that was actually thrown. A reader wraps a parser's exception in an exception of its own, so that the file is named. So a test of a reader gets the thrown exception with `Exceptions.Thrown` and checks it with ordinary assertions.

## Open questions

gdUnit4Net's stated support covers .NET 8 and 9 and Godot 4.4 to 4.5, and the project uses it outside that range. `gdUnit4.api` is a prerelease version. Revisit this when it is released.
