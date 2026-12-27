# `game/bodycheck/scripts/`

Relevant decision records:
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [070: Resetting entities](../../../docs/decision-records/070-resetting-entities.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [105: Creating entities while the game runs](../../../docs/decision-records/105-creating-entities.md)

## What it is

This directory contains the scripts that `Script` entities run. It also contains `ScriptLibrary`, the game's script library, which finds a script by its class name without the namespace, so that levels can name scripts briefly.

Core's [`Scripts`](../../../src/BodyCheck.Core/Scripts/architecture.md#scripts) describes what a script is (`051 §2.2`, `§2.3`).

`ScriptLibrary` receives the game's state and the event cues of the music. A script's constructor parameter of type `GameState` or `MusicCues` receives them, so that the script can read and change the story, and cue music ([music.md](../../../docs/designs/music.md#scripts-and-music), `091 §1.3`).

`RunRightOffLedge` starts the call with the Voice: the run off the ledge at the spawn, and the call's music until the third plea (`091 §4.2`).

`PlacePowerCell` receives a dock, and creates a power cell at the node named `PowerCellMarker` in the dock's model. It derives the power cell's id from the dock's, and restores the power cell when a saved game is loaded (`105 §1.2`, `§2.1`).

## What it is not for

Code that runs scripts doesn't belong here, and neither does code that gives them their view of the world: both are Core's. A cutscene that runs outside a world doesn't belong here either.

## Open questions

`ResetEntities` is a proof of concept for resetting puzzles (`070`). It can't reset a door: a door is frozen except while it opens or closes, so the reset unfreezes it, and it falls. Resetting doors may require changing their game state, and is left for an implementation in Core (`070 §3.1`).
