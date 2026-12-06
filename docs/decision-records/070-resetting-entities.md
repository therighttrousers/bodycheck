# 070: Resetting entities

Status: closed. What is left is in the open questions of the [high-level design](../designs/high-level-design.md#open-questions) and of the [game's scripts](../../game/bodycheck/scripts/architecture.md#open-questions).

## Context

The inciting event (2026-12-06) was Neil investigating ways to reset puzzles. One of the main candidates is a trigger, with some kind of visual, that puts a puzzle's entities back where they were when the world was loaded. Dying already restores everything, but a player who has only pushed a block somewhere useless has not died.

To try it, Neil wrote `ResetEntities`, a script that moves its entities back to where they started and stops them moving. It is a proof of concept. If it works, something like it may move into `BodyCheck.Core`.

The script didn't work. A script is made just before each run, so it had no chance to record where its entities started.

Goals:

- A puzzle maker can build puzzles in which the player moves a block to get places, and can reset them.
- What a script is stays unchanged, unless that is necessary.

## 1. Recording where entities started

- [x] 1.1 How does a script find where its entities started?

  Options:

  - (a) Make scripts when the world is built, just after the controllers restore the game state, and keep one instance for each `Script` entity (Neil).
  - (b) Keep making a script for each run. The world records each entity's transform at that moment, and the script reads it from the entity (Claude).

  Decision (Neil): (b).

  Rationale (Claude): with (a), runs of a script that overlap would share its fields, and every script would have to allow for that, for the sake of one. Where an entity started is a fact about the entity, not about one script. Kept in a script, it would serve only that script, and a second script that resets the same entities would record its own copy.

- [x] 1.2 When is the transform recorded?

  Decision (Neil): at the start of the world's first tick, after every controller has restored the game state, and before anything moves. A door that the game state opened starts open, and a world rebuilt at a respawn records its transforms again.

  The entity's property is `InitialTransform` (Claude). `Loaded` was avoided, because `LoadedMass` uses it to mean "with what the body carries".

## 2. Moving entities back

- [x] 2.1 Does an entity jump back, or move back over time?

  The first version made each entity jump back at once. Neil tested it with the player carrying the block, standing on it, and neither, and it worked.

  Decision (Neil): it moves back over time. Its position is interpolated linearly, and its rotation spherically. Neil added easing, steep at both ends, and set the duration to 1 second, which feels fast enough.

- [x] 2.2 What does an entity collide with while it moves back?

  Decision (Neil): nothing.

  Claude found that clearing only the collision mask is not enough, because the engine makes two bodies collide if either one's mask contains the other's layer. The script clears both, and restores them from the entity's tuning when the move ends. It also freezes the body in kinematic mode, so that gravity and forces don't move it between ticks. It moves the body with `Entity.MoveTo`, which also turns off the motors that steady a carried body, so that the body doesn't pull its carrier along. A `finally` block undoes all of this, so a reset that is cancelled leaves no body frozen.

- [x] 2.3 What happens if something is where an entity started?

  Decision: the engine pushes the two apart. Neil tested it with a second block in the reset block's starting place, and Jolt pushed it gently aside.

- [x] 2.4 What happens when a reset starts while another reset is moving the same entity?

  Options:

  - (a) A `ReentrantTask` with `Reentry.Join` in the script (Neil). It does nothing, because each run is a new script with its own `ReentrantTask`.
  - (b) Leave alone any entity that is already frozen, because a frozen entity is one being reset (Claude).
  - (c) A static set of the entities that are being reset. A run claims each entity by adding it, skips an entity already in the set, and removes what it claimed when it ends (Neil).

  Decision (Neil): (c).

  Rationale: (b) relies on nothing else ever freezing a body. (c) is equivalent to a flag on each entity. Entities are compared by reference, and a rebuilt world makes new ones, so stale entries can't match. A world that is stopped unwinds its scripts through their `finally` blocks, so the set empties.

  A second run skips what the first is moving, and finishes without waiting for it.

## 3. Left open

- [ ] 3.1 Resetting doors. A door is frozen except while it opens or closes, so the reset unfreezes it, and it falls, without a sound. Resetting doors may require changing their game state. To be done in the implementation in Core.

- [ ] 3.2 Whether a reset trigger is how puzzles reset, and whether it moves into Core. Neil tested the script with a platform and a block on it, and with blocks the player carries and stands on. It is good enough for puzzles in which the player moves a block to get places.
