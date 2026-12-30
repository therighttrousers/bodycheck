# 113: Gravity while aiming a phase

Status: closed. The outcome is in [progression.md](../designs/progression.md#ability-phase). Whether the pair should fall (1.2) is in its open questions.

## Context

The inciting event (2026-12-29) was the tuning of phase, issue #61, by the height it gives the player. The main trick is to phase down through a block, which throws the block up (one juggle), then to jump and phase up through it.

Neil's criteria, with good timing:

- One juggle of a block takes the player at least 8 tiles up, but less than 8.75. From 8.75, corner correction could lift the player onto a ledge 9 tiles up.
- Two juggles take the player at least 9 tiles up.

The values being tried were a `PlayerPhaseSpeed` of 14.6 and a `BlockMass` of 1.

Since `024 §1.1`, the aim turned off gravity on the player and the target. Claude measured the trick by playing scripted inputs in the engine, tick by tick. One juggle reached 9.9 tiles, by grabbing the block early, while both rose fast, and holding the aim into the pause. Without gravity, the pair rose at a constant speed through the slowdown, by up to 2 tiles.

Neil doesn't expect players to work that out. Meeting the target at its apex looks like the best way to do the trick, so it should be the best way.

## 1. The grab

- [x] 1.1 What does gravity do to the pair during an aim?

  Options:

  - (a) Nothing, as before.
  - (b) It slows a rising pair, which then hangs at its apex.
  - (c) It acts as usual.
  - (d) It slows a rising pair, and the grab stops any fall.
  - (e) Nothing, and the grab stops the pair at once.

  Measured, as the share of the timings tried that would reach each ledge. Each cell is for an aim released 4 ticks after the grab, then for one held into the pause. Phase was held until it grabbed, so a real tap that ends before the block is in reach would miss, and the shares for taps are optimistic. Reaching a ledge takes about 0.21 tiles less than its height, because of corner correction. Timings that never grabbed the block a last time are left out for two juggles.

  | Option | 1 juggle, 8 tiles | 1 juggle, 9 tiles | 2 juggles, 9 tiles |
  |---|---|---|---|
  | (b) | 97%, 100% | 7%, 0% | 68%, 0% |
  | (c) | 94%, 74% | 0%, 0% | about 57%, 0% |
  | (d) | 94%, 100% | 0%, 0% | about 63%, 60% |
  | (e) | 92%, 82% | 5%, 0% | about 76%, 72% |

  After two juggles, the player meets the block while it falls at about 5 tiles per second, so under (b) and (c) a held aim loses height.

  Decision (Neil): (c). It is the simplest. A tap being better than a long aim is fine, because people expect to be rewarded for doing things quickly. Two juggles rely on tapping, and once Neil knew that, he could do them every time.

  This reverses `024 §1.1`, which turned gravity off to make juggling more effective, and makes `024 §1.2` moot. `Entity.SetGravityScaleAfterPhysicsStep`, which only the phase used, is gone.

- [~] 1.2 Should the grab stop the pair from falling, as in 1.1 (d)?

  It is the option that makes two juggles work however long the aim lasts. Against it: a falling target would stop abruptly, and a cancel would have to restore the fall, or a tap would stop a falling boulder.

  Leaning (Neil): no, for now. He has a change to the jump in mind that may make two juggles easier.

- [x] 1.3 What does the player's friction do during an aim on the ground?

  Found by a test (Claude). Without gravity, the player had no weight on the ground, so its ground friction did nothing during an aim. With gravity, the friction stopped a pair grabbed on the floor, and took about 1.2 tiles per second off a phase thrown along the floor.

  Decision (Claude, for Neil's review): the player slips while it aims and as it throws, as it does while it runs. The target's own friction still acts.
