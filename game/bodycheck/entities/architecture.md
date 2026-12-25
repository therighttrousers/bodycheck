# `game/bodycheck/entities/`

Relevant decision records:
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [035: One shape for actions](../../../docs/decision-records/035-one-shape-for-actions.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)

## What it is

This directory holds scripts that go on the nodes of entities' scenes. The scripts make an entity look and sound the way its state and its cues say it should. The scripts are `CueSounds`, `CrossFlash` and `LaserBeam`.

## What it is not for

Code that decides what an entity does doesn't belong here, since that is Core's. Neither does code that chooses which scene each kind of entity gets.

## The scripts

`CueSounds` plays the sounds for the cues of its entity (see [models.md](../../../docs/designs/models.md#sounds)). It is an `ICuePresenter`, so the entity calls it with each cue. It maps each cue to its sound, and plays them all through one polyphonic stream, so that they overlap. It is used in the player's scene, which the robot's scene inherits, and in the door's. Entities' sounds pause when the tree pauses.

Characters' sounds are `AudioStreamPlayer3D`s. The camera is the listener for these sounds, so it hears them from where the camera is. The camera is in the game's viewport, and `GameView` turns on 3D audio listening there. A `SubViewport` has 3D audio listening off unless it is turned on. With it off, no 3D sound is heard at all, so the camera can hear characters' sounds only because the container turns listening on.

`CrossFlash` is in the player's scene. It plays a flash when the player crosses, on the cue `Crossed`, so that the instant move is easy to follow (`101 §1.1`).

`LaserBeam` is in the robot's scene. It draws the robot's laser from the laser's state every frame, in `_Process`. It plays its sound from the moment the laser locks until the laser stops firing. If the laser gives up before then, it stops the sound. `LaserBeam` drives its sound from the laser's stage, not from a cue, because a sound that lasts as long as a stage is driven by the stage (`035 §6.1`).
