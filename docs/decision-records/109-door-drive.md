# 109: Doors that stick

Status: closed. What a blocked door should do is still open in the architecture doc of `Controllers` (`049 §4.1`).

## Context

Sometimes a door starts to open, plays its sound and stops (2026-12-27, issue #304). The first suspicion was that the door's move ends on the first tick on which the door is slow.

The cause is the player's grip. A player that is idle on the ground has its ground friction against everything it touches (`032 §1.6`), so a player that runs into a door and then lets go grips the door. The door had a tenth of its weight to spare as thrust. For a door of 1 by 3 tiles, that is less than the player's weight, so the door couldn't lift free. Ending the move only after several slow ticks didn't help: the door stayed stuck until its time ran out.

Goals:

- A door opens beside a player, whatever the player does and carries.

Anti-goals:

- Tuning the walkers' movement again (Neil).

## 1. Freeing the door

- [x] 1.1 How does a door get free of the player's grip?

  Options, each tried in 42 opens with the player letting go before the door opens, pinned by a block, or walking back into the opening door:

  - (a) The player has no ground friction beside a moving door. It never stuck, but it adds a case to the player's friction.
  - (b) The door's box is narrower while it opens (Neil). It stuck once, when the player walked back into the door.
  - (c) The door pushes the player away (Neil). It stuck when the player was pinned.
  - (d) The door moves by `MoveAndCollide` (Neil). It never stuck, but we would have to write the door's acceleration and collisions.
  - (e) The door has a stronger drive with a top speed, as walkers have (Neil). It never stuck.

  Decision (Neil): (e). The drive is strongest at rest, where it has to overcome the grip, and the top speed stops the door from getting too fast. It is also more realistic. This replaces the thrust of `049 §2.1`.

- [x] 1.2 Is the drive a joint's motor, or a force?

  Neil leaned to a motor if it was simpler. Decision (Claude): a force. A motor needs a joint that is anchored to the world, and has to be turned on and off. Its advantage is pushing back on a moving body, and a door has none to push on.

- [x] 1.3 Decision (Neil): the same drive works in both directions, so that `OpenOrClose` has fewer ways to behave. Gravity isn't cancelled, so a door closes faster than it opens. Closing is meant to be easier for a door than staying open, which is why its face smiles, and the drive gives it a push so that it slams instead of only falling. Cancelling gravity was tried first, and closed the entrance door fast enough, but it closed doors no faster than it opened them.

## 2. The time limit

- [x] 2.1 Decision (Neil): a move may last twice the approximate time that the door takes to open, instead of 2 seconds for every door (`049 §2.2`). A door opens at a nearly constant speed, so the time it needs grows with its travel. The west door, which travels 12 tiles, couldn't have opened in 2 seconds. A second for each tile of travel was tried first, but then whoever tunes the drive would have to make every door open faster than 1 tile per second. The approximate time is calculated from the drive's features.
