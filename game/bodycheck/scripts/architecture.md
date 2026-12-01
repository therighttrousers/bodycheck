# `game/bodycheck/scripts/`

Relevant decision records:
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)

## What it is

This directory contains the scripts that `Script` entities run. It also contains `ScriptLibrary`, the game's script library, which finds a script by its class name without the namespace, so that levels can name scripts briefly.

Core's [`Scripts`](../../../src/BodyCheck.Core/Scripts/architecture.md#scripts) describes what a script is (`051 §2.2`, `§2.3`).

## What it is not for

Code that runs scripts doesn't belong here, and neither does code that gives them their view of the world: both are Core's. A cutscene that runs outside a world doesn't belong here either.
