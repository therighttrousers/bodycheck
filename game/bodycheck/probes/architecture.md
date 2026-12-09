# `game/bodycheck/probes/`

Relevant decision records:
- [031: Tests in the game's project](../../../docs/decision-records/031-tests-in-the-game-project.md)

## What it is

This directory contains the probes. Each one is a measurement that follows a script. Probes are run headless. Every probe loads a world made of a single test room, and it drives that world one physics tick at a time. On each tick, the probe acts ahead of the world's own tick. A probe prints its findings.

## What it is not for

Verifying that something is true doesn't belong in a probe. Such verification is the work of a test. A probe's purpose is to measure. The measurements serve tuning and design decisions.

## How probes run

A probe is chosen on the command line, with `--probe=` followed by its name. `Play` runs that probe and quits once it has finished. The main scene is the title screen, so Godot must start the play scene instead, with `--scene res://scenes/play.tscn`.

Only the editor's build, `Debug`, has the probes. Godot defines `TOOLS` in that build, and probes are absent from exports (`031 §2.3`).

Nothing pauses the game on a probe's behalf, so the world keeps running while a probe's player aims a phase.
