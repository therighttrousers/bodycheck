# `game/bodycheck/content/`

Relevant decision records:
- [009: The first level loader](../../../docs/decision-records/009-level-loader.md)
- [017: The playtesting and puzzle design workflow](../../../docs/decision-records/017-playtesting-workflow.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)

## What it is

This directory contains the code that finds and reads the game's content that Godot doesn't import: the levels and the configurations. It remembers which world and which configuration are current, so that a playtester can edit the files, read them again, and continue in the same place.

## What it is not for

The files themselves don't belong here. Neither does parsing them, which is Core's job, or building a world from what was read. Saves and the user's state are files too, but they are the game's state, not its content.

## Its parts

- `WorldList` contains the worlds in `levels/main.ldtk`, in its order, one of which is current.
- `ConfigurationList` contains the names of the configurations, one of which is current and sets the `Features`. The first is the defaults, which has no file. The rest are the files in `game/configurations/`, in alphabetical order.
- `ContentFile` reads a file's text by its `res://` path, which also works in an export.

Both lists find an item by name, ignoring case, and use the first if there is none of that name. After the files are read again, the current item is found again by name.

## Errors

A file with an error doesn't stop play, so that a playtester can correct it and read it again. Each list logs the error and sets its `Error`, which the play scene shows:

- After an error in the levels file, the list keeps the worlds from the last good read. If there has been none, the only world is an empty room.
- After an error in a configuration's file, the current configuration and the features stay as they were.
