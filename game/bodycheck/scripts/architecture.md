# `game/bodycheck/scripts/`

Relevant decision records:
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [070: Resetting entities](../../../docs/decision-records/070-resetting-entities.md)

## What it is

This directory contains the scripts that `Script` entities run. It also contains `ScriptLibrary`, the game's script library, which finds a script by its class name without the namespace, so that levels can name scripts briefly.

Core's [`Scripts`](../../../src/BodyCheck.Core/Scripts/architecture.md#scripts) describes what a script is (`051 §2.2`, `§2.3`).

## What it is not for

Code that runs scripts doesn't belong here, and neither does code that gives them their view of the world: both are Core's. A cutscene that runs outside a world doesn't belong here either.

## Open questions

`ResetEntities` is a proof of concept for resetting puzzles (`070`). It can't reset a door: a door is frozen except while it opens or closes, so the reset unfreezes it, and it falls. Resetting doors may require changing their game state, and is left for an implementation in Core (`070 §3.1`).
