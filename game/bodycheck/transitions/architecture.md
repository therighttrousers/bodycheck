# `game/bodycheck/transitions/`

Relevant decision records:
- [073: The pause menu](../../../docs/decision-records/073-pause-menu.md)
- [075: The title screen](../../../docs/decision-records/075-title-screen.md)
- [083: Showing damage and health](../../../docs/decision-records/083-showing-damage-and-health.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)

## What it is

This directory contains `SceneExit`, the way out of a top-level scene, to another scene or out of the game. Its rules are easy to get wrong, so every top-level scene leaves through it (`098 §1.2`).

## What it is not for

What only one scene does as it leaves doesn't belong here, such as saving the play time. Changes of world within the play scene don't belong here either.

## Leaving a scene

A scene adds a `SceneExit`, and calls `ChangeScene` or `Quit`. The window's close request calls `Quit` too, so `SceneExit` turns off the tree's automatic quit. Leaving follows these rules:

- **No input is read** from the moment the scene starts to leave. `SceneExit` calls `GameInput.StopReading`, and stops the mouse from reaching the view's controls.
- **The death's fault plays**, and the scene changes or the game quits once the fault has latched (`083 §5.7`).
- **Quitting wins** over a change of scene that has already started, because the change of scene would stop the task that quits.
- **The scene changes on a later frame** than the press that chose it. Godot removes the current scene from the tree at once, so otherwise the low-resolution viewport would go on handling the press outside the tree, and log `Condition "!is_inside_tree()" is true` four or five times (`075 §1.4`).
- **The pending finalizers run before the game quits**, because Godot can crash at exit if a C# finalizer runs while Godot's .NET shutdown releases the same object, as [the tests](../tests/architecture.md) describe (`073 §1.5`).

The steps are a task on a `RealTimeScheduler` that `SceneExit` owns, so they run while the game is paused.

A scene does its own work at two points. `Leaving` is raised once, when the scene starts to leave, for either reason. The callback that `ChangeScene` receives runs just before the scene changes, and not if the game quits. If what `Leaving` starts needs time, such as a fade of the music, the scene sets `MinTime`.

## Open questions

- It is unverified whether running the finalizers before quitting prevents the race at exit that [the tests](../tests/architecture.md) can hit. A crash from this race comes after the last frame, so it loses nothing that must persist, provided nothing that must happen is left to a finalizer. That condition is needed because .NET doesn't promise to run finalizers when a process exits.
