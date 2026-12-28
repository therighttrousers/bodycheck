# 108: Entities that take part in a cutscene

Status: closed. What ends a cutscene early is left to issue #408.

## Context

The first robots that talk (2026-12-27, issue #143) could walk away in the middle of a dialogue, because the world keeps running during a cutscene. `052 §2.1` had left open what a robot does while it talks.

Goals:

- An entity that a dialogue is about stays, and attends to the player.

Anti-goals:

- Stopping the rest of the world.

## 1. Participants

- [x] 1.1 How does an entity know that it is in a dialogue?

  The `Dialogue` control entity already lists the entities that it is about (Neil).

  Options:

  - (a) No new signal. Robots stop in any cutscene, since controllers can read the game's mode. This also stops robots that have nothing to do with the dialogue, and doesn't say who is talking.
  - (b) The request for the cutscene lists its participants, and a controller asks the world whether its entity is one.
  - (c) The runner tells each controller when the dialogue begins and ends. Each controller would store that, and count dialogues that overlap.
  - (d) The runner sets a flag on each entity. Dialogues that overlap could clear each other's flag.

  Decision (Neil, from Claude's options): (b), as a field of `CutsceneOptions`. Nothing is stored in the entity, and the signal ends with the request, however the dialogue ends. Scripts can use it too.

- [x] 1.2 What does a robot do while it takes part?

  Decision (Neil, as Claude suggested): it stands still and faces the player.

  Built so (Claude, agreed by Neil): it also doesn't attack. A laser that has locked before the cutscene starts still fires. When the cutscene ends, the robot goes on the way it was going. If it went on in the direction it faced, it would walk into the player after every dialogue.

- [x] 1.3 Should other robots stop too, so that they can't push the player during a dialogue?

  Decision (Neil): no. They may bump into the player and move it. Cancelling a dialogue when the player moves too far is a better answer, and is issue #408.
