# 114: The phase's speed and a block's mass

Status: closed. The outcome is in [progression.md](../designs/progression.md#ability-phase) and [movement.md](../designs/movement.md).

## Context

This is the tuning of phase, issue #61, by the height it gives the player. It follows `113`, which gives Neil's criteria and describes the trick: phase down through a block or a robot, which throws it up (one juggle), then jump and phase up through it.

Neil's goal is that a greater height takes more skill. With good timing, a height of 7 tiles or more should be easy, 8 moderate, and 9 hard. An exceptional single juggle may get close to 9 tiles, or just over.

Claude measured heights by playing scripted inputs in the engine, tick by tick, and searching for the best timing. Neil measured them by playing. All heights are how far the player's feet rise above the floor.

## 1. The values

- [x] 1.1 The phase's speed and a block's mass.

  Decision (Neil): `PlayerPhaseSpeed` is 14.7 and `BlockMass` is 1. This replaces the provisional speed of 12.7 (`015 §5.23`) and the mass of 2. A block now has the mass of the player and of the spawned block.

  At a speed of 15, single juggles above 8.75 tiles were too easy (Claude). At 14.7, the heights are:

  | Trick | Neil's best | Highest found |
  |---|---|---|
  | Single, block underfoot | 8.42 | 8.77 |
  | Single, block underfoot, jumping one tick before the first phase | 8.69 | 9.07 |
  | Single, block on the player's head | 8.63 | 8.94 |
  | Single, block on the player's head, jumping before the first phase | 8.89 | 9.38 |
  | Single, block beside the player | 8.29 | 8.57 |
  | Double, block | 9.29 | 9.52 |
  | Single, robot underfoot | 8.94 | 9.35 |
  | Single, robot on the player's head | 8.97 | 9.34 |
  | Single, robot on the player's head, jumping before the first phase | 9.30 | 9.78 |
  | Single, robot beside the player | 8.55 | 8.99 |
  | Double, robot | 9.66 | not searched |

  Jumping with a block on the head before a single juggle reaches 9 tiles with loose timing. Neil doesn't count that as a problem: it is a little easier than a double juggle, and not as effective, so height still grows with difficulty.

- [x] 1.2 A lighter block tips more under a player who runs across it. Is that acceptable?

  The block tips up under the player like a seesaw. A jump is relative to the ground's velocity, so a jump from the rising block goes higher. The jump rises up to 5.4 tiles, where a jump from still ground rises 4.5. The player gets up to 6.7 tiles above the floor that the block is on, so a ledge 6 tiles up near a block doesn't stop the player. With a mass of 2, the jump rose at most 4.7 tiles.

  This is not the boost that was fixed before, which added the jump's speed to the player's own upward speed. The test for that boost now allows a rise of 5.5 tiles. With the old fault put back, 11 of its 24 cases fail.

  Decision (Neil): yes. A block with a mass of 1 is worth it, and the extra height might even make a puzzle.

- [x] 1.3 What else does the lighter block change?

  Measured (Claude):

  - Drag slows a lighter block more. A block that falls 2 tiles onto the head of a player running at full speed lands slipping back about 1 tile per second faster than when it was let go, where a block of mass 2 gains half that. The player still catches a block that lands slipping at 5 tiles per second.
  - The player pushes the block faster, at up to 8.3 tiles per second instead of 6.1, so it sinks further into a wall it hits: up to 0.12 tiles instead of 0.08. When the player presses it against the wall, the player and the block can overlap for up to 11 ticks instead of 7. The overlap shrinks by about 30% each tick.

  Decision (Claude, agreed by Neil): accept both. Three tests in `BodiesTest` had limits that fit only the heavier block, and are adjusted.

## 2. With the spawned block

- [x] 2.1 Does being able to spawn a block make phase less useful?

  Jumping off a block spawned in the air reaches about 8.75 tiles without a phase, so a ledge 8 tiles up no longer needs a juggle. But the spawned block gives the player something to phase through anywhere. The player can juggle it, phase up through it, then spawn it again at the top and jump off it.

  Measured (Claude), from a flat floor with nothing but the spawned block:

  | Juggles | Highest found | Ledges reached |
  |---|---|---|
  | Single | 13.0, or 13.3 when jumping one tick before the first phase | 13 tiles |
  | Double | 13.77 | 13 tiles |

  No timing tried reached a ledge 14 tiles up, but the double was only about 0.02 tiles short of where corner correction would lift the player onto it. So 14 tiles is not a safe barrier, and 15 is.

  The spawn's cooldown of 1.5 seconds means that a player who juggles only once must wait on the block for a moment before starting.

  Neil played it on a real ledge, in the `PhaseTests` level. A ledge 13 tiles up is tight, but doable with some consistency, and one 12 tiles up is comfortable. The scripted inputs leave out a difficulty for people: the last jump goes highest when the player lets go of jump, then spawns the block and presses jump again as soon as possible. Neil recalls from an earlier study that the time this takes loses about half a tile of height.

  Decision (Neil): no. On the whole, the block makes phase more useful. The trick is a good one, and the game will require it of players.
