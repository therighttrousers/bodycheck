# 007: Running over one-tile gaps is not a design goal

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

This came up on 2026-10-16. Issue #28 retuned the game so that 1.0x plays like 0.75x did, with every speed ×0.75 and gravity and forces ×0.5625. Afterwards, the test of the design goal "At top speed, the player runs over a 1-tile gap without falling in" failed at 2 of its 3 drags.

Holding Right over six separate 1-tile gaps with the new tuning, the player falls into at least one at 8 of 13 drags from 0.20 to 0.80. The old tuning, with a top speed of about 15 tiles per second, fell in at none of the 13.

The failure starts when the player is wholly over a gap, with its left edge past the near tile and its right edge short of the far one, and sinks slightly or arrives level with the tile tops. On the next tick, the engine can resolve the far tile's corner against its side face rather than its top. That stops the player dead, and it falls in. Which tick lands where depends on speed, so the outcome looks random.

Closed on 2026-10-16. The outcomes and the unresolved item are in [movement.md](../designs/movement.md).

## 1. Keep the goal?

- [x] 1.1 Should running over a 1-tile gap be consistent?

  Options:
  - A wider player, over 0.81 tiles. That figure is a guess from a first theory that 1.2 disproves.
  - A higher top speed.
  - A physics fix at the far edge.
  - Dropping the goal.

  Decision (Neil): drop the goal. Levels don't put 1-tile gaps on running paths, because crossing one is chancy.

  Rationale: the goal was always a "nice to have", in case a 1-tile gap exists. Getting *up* through such a gap is hard anyway, because the player is 0.8 tiles wide, and allowing it would take more physics hacks. Movement inspirations, such as Hollow Knight and Prince of Persia: The Lost Crown, avoid the issue by not having gaps one player wide. The one inspiration that has them, Animal Well, inspires the puzzles, not the movement.

  Downside: a comb-shaped floor (1-tile gaps back to back) can't easily be a puzzle where the player realises it can be crossed.

- [x] 1.2 Does enough external speed make a comb crossable?

  Neil asked this, since driving doesn't slow a player who is over top speed. The first theory was that above 12 tiles per second, a tick covers more than the 0.2 tiles of slack, so the player can never catch. This was wrong.

  With the new tuning, the player is pushed to speeds from 12 to 30 tiles per second, in steps of 0.5, then holds Right over a comb of 7 one-tile gaps. It crosses in 19 of 36 runs and catches on a far edge in 17. There is no threshold: it fails at 13, 22 and 30, and crosses at 12, 20 and 29.

  Conclusion: the far-edge catch happens at any speed, depending on where the ticks land.

- [ ] 1.3 How long must a comb be for the chance of crossing it to fall below 1%, and what would make crossing reliable?

  This is left until a level wants a comb that the player has to work out how to cross. The candidates for reliable crossing are bevelled or rounded bottom corners on the player's shape, so that a corner contact pushes up, and our own handling of the far edge.
