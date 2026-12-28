# 099: The first repair

Status: closed.

## Context

The inciting event (2026-12-22) was taking up issue #143, the slice of the [story](../designs/story.md#story-beats) in which the player wakes its first batch of robots. The player repairs a machine with a battery, the machine thanks it, and robots wake. All of them are benign, and some will chat. The slice also adds the west door of the facility's core, a giant door that the player turns on, and that refuses to open.

The issue guessed at the infrastructure that the slice needs. Part of this record is which of those guesses were right.

The slice is several PRs. This record stays open on `main` until the last of them.

Goals:

- The least new machinery that tells this part of the story well.

Anti-goals:

- Building general systems for later slices before those slices show what they need.

## 1. Which infrastructure the slice needs

- [x] 1.1 Does the slice need conditions in LDtk (#133), such as `ActiveWhen: RobotsAwake`?

  Decision (Neil): no. The robots waking happens once in the story, not once per area, so it works best as a special case (2.1).

- [x] 1.2 Does the slice need a system of entity modes (#134)?

  Decision (Neil): no. In effect, the game already has modes: game state, controllers that read and manage it, and sometimes an initial value from LDtk. Many other modes can be per-entity game state that the entity's controller manages, as a door's being on is.

## 2. Robots that sleep and wake

- [x] 2.1 How does a robot know whether it is awake?

  Options:

  - (a) A piece of game state for all robots, which `RobotController` reads.
  - (b) A saved switch for each robot, which a `Fanout` turns on.

  Claude first suggested (b), which needs no new game state. Its cost is that a robot added to the `Fanout` later stays dormant in a save in which the `Fanout` has already run.

  Decision (Neil): (a). It matches the story, in which all the robots wake at once, and a robot added later is awake in old saves too.

- [x] 2.2 How does a robot know whether to attack the player?

  All robots shoot at the player now, but the first robots to wake are benign, and robots attack only from the next slice (#144).

  Decision (Neil): it is a piece of game state that `RobotController` reads, as in 2.1. Some robots never attack, which is a field of the entity in LDtk.

- [x] 2.3 What sets the state that wakes the robots?

  Options:

  - (a) The machine's dialogue, when it thanks the player. Dialogue can already set the story's state.
  - (b) A script. Scripts can't read or set the game's state yet, though they will probably need to at some point.

  Decision (Neil): (a), but for now it is the console by the west door that sets it (`100 §1.2`).

- [x] 2.4 What is a dormant robot like, and what happens as it wakes?

  The story has dormant robots dimmed, or in a background plane. Issue #134 has them not colliding. The player or a block may then be where a robot becomes solid.

  Settled in `100 §2`: a dormant robot sleeps one tile behind the playable area, where it collides as usual and the player walks past it. As it wakes, it stands up, then walks forward into the playable area.

## 3. Doors that are turned on

- [x] 3.1 What turns a door on?

  The player turns the west door on from a distance, so coming near it must not turn it on.

  Decision (Neil): doors respond to `TurnOn`, `TurnOff` and `ToggleOnOff`, and a door's field in LDtk, `ProximityTurnsOn`, says whether the player coming near also turns it on. This supersedes `081 §1.1`, in which only the player coming near turned a door on.

  The problem that `081 §1.1` found with having both remains, but only for a door whose `ProximityTurnsOn` is true: if the player is near, a route's `TurnOff` is undone on the next tick.

- [x] 3.2 Does turning a door on or off wait for the door to finish opening or closing?

  As first built, the on/off actions shared the queue of `Open` and `Close`, so they waited for a move in progress. The player coming near turned the door on at once.

  Decision (Claude, agreed by Neil): no. They happen at once, as they do for a `Trigger` and a `Once`.

  Rationale (Claude): being on and being open are independent. The door that locks the player in moves while it is off, and turns on afterward. A door that refuses to open does so in its dialogue.

## 4. Prompts that show only once

- [x] 4.1 How does an interact trigger stop showing its prompt once it has done its work?

  The trigger that turns on the west door needs this. A `Once` after the trigger stops the work from happening again, but the trigger stays on, so its prompt still shows.

  Options:

  - (a) The world hides the prompt when the trigger's route has nothing left to do, such as when it leads to a `Once` that is off.
  - (b) A field on `Trigger` makes it turn itself off.
  - (c) The trigger's route turns the trigger off. The world refused this, because its check for cycles followed every step (`052 §1.5`). The check would follow only `Run` steps.
  - (d) A script turns the trigger off.

  Neil doesn't favour (a), because it traces forward from control entities to find whether they can do anything. If the tracing stopped at the first entity, that would be surprising and limited. If it didn't, the world would search the routes on every tick. He would rather not do (d). Claude noted that (b) brings back what `047 §1.2` took off `Trigger`.

  Decision (Neil): (c), because only `Run` can make an endless loop.

  Claude checked the actions to confirm that. `Run` is the only action that makes a control entity run its steps. Turning a trigger on doesn't fire it, even with the player inside it (`052 §1.4`). (c) also changed how the world builds routes. Each runner was built after its targets, so a route that leads back to its own trigger would never have finished building. Now a step finds its target when it runs. This settles `052 §1.5`.

  With (c), the order of the steps decides what a rebuilt world does. If the trigger is turned off last, an interrupted beat can be started again. If it is turned off first, it can't.

## 5. Stadium lights

- [x] 5.1 What is a stadium light?

  Decision (Neil): an entity of a new kind, `BackgroundProp`, which will suit other things behind the playable area too. It has a model, responds to the on/off actions, and has a `ProximityTurnsOn` as a door does (3.1). Its box in LDtk sets its width and height. The first model is a wide lamp.

- [x] 5.2 How is a model stretched if its two ends differ in size?

  `AssetLibrary` stretched a door by moving its two caps by the same distance, and relied on where the slices' origins were. Making models in Blender that meet that requirement is a pain (Neil).

  Decision (Neil): one method stretches both doors and lamps, in X as well as Y, because he wants to play with scale. The caps keep their aspect ratio, nothing changes in Z, and the method assumes as little as it can about the model.

  How (Claude): it transforms each slice in the model's coordinates, so the slices' origins don't matter, and it measures the meshes of the middle slice to find where the slices meet.

  A light's range and energy don't scale with the lamp, because Godot ignores a light's scale. Neil accepts that limitation for now.

- [x] 5.3 How does `AssetLibrary` know the scene of each model, and how to stretch it?

  Decision (Neil): a table maps each model to its scene, a stretch method, the node to stretch and the model's size before stretching. The methods are none, scaling the whole model, and the three slices of 5.2. A model that isn't in the table is drawn as a plain box. The table is a resource, like those of `097 §1.1`.

  Decision (Claude, during implementation): each entry is a resource of its own, `BackgroundPropEntry`, because the inspector can edit a dictionary's values only if they are of a type that Godot knows. A test checks that each entry has a scene and that each model that stretches has a size and a node to stretch, because the inspector can leave them empty.

## 6. Secret entrances

- [x] 6.1 Does hiding the entrance to a secret room need a mechanism of its own?

  Decision (Neil): no. A `CameraBoundary` over the entrance, no light there and obsidian decoration hide it in play. On the map, obsidian blends with the shroud, which Neil checked in the game. It will be harder still to see once the map is large enough to be drawn at one pixel per tile.

  Since then, the player has become able to cross to a background strip (`101`), which gives plenty of ways to hide an entrance. The ways above are for the part of the game before the player gets that ability, which is less than half of it. To be reconsidered only if playtesting shows that it doesn't work.
