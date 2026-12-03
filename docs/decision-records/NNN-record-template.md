# NNN: A shout that puts entities back

Status: open. 1.2 and 1.3 are still to be settled.

> **This is a template, not a decision record.** The deliberation below is made up to show the format and the prose, so don't cite it or build from it. In a real record, the `NNN` is the record's number, and this note is left out.

## Context

The inciting event (2026-12-02) was a request from playtesting for a way to put entities back where they started. A playtester had pushed a block somewhere it was no use, and could not finish the puzzle. Death restores everything ([high-level design](../designs/high-level-design.md#experimentation-and-failure-have-low-cost)), but a player who is only stuck has not died.

The idea is a new ability, "shout", which puts every entity near the player back in its starting position.

Goals:

- A stuck player can try a puzzle again quickly.
- A puzzle maker can tell which solutions a puzzle allows.

Anti-goals:

- Changing what death restores.

The goals are in tension. The more the player can reset, the sooner they get unstuck, and the more ways they have to solve a puzzle that its maker did not intend.

## 1. Resetting entities

- [x] 1.1 Shout could make it too difficult for puzzle makers to constrain solutions. What do we do about that?

  The player could shout at any moment. For example, they could carry one block away from where it started, then shout to get a second one at the start. A puzzle maker would have to check every puzzle against every such trick.

  Options:

  - (a) Don't add shout. Reset entities by some means that the puzzle maker controls.
  - (b) Add shout, but it resets only the entities that the puzzle maker marks.
  - (c) Add shout, with a long cooldown, so that tricks are harder to carry out.

  Decision (Neil): (a). The puzzle maker needs fine control over resetting entities, and the player doesn't.

  Rationale (Claude): (b) limits what shout resets, but not when or where the player shouts. (c) makes a trick slower without preventing it, and makes a stuck player wait.

- [~] 1.2 What does the puzzle maker control the reset with?

  Options:

  - (a) A switch that the puzzle maker places and links to the entities it resets.
  - (b) An area that resets its entities when the player leaves it.

  Leaning (Neil): (a), because the player chooses when to start over, and the puzzle maker chooses where that can be done and what it affects. To be checked by implementing entity reset using a script, and building a puzzle with it.

- [ ] 1.3 What happens if an entity's starting position is occupied when it is reset?

  The player or another entity may be standing there. Options:

  - (a) Don't reset that entity until the space is clear.
  - (b) Reset it anyway, and let the physics engine push the two apart.
  - (c) Refuse the whole reset, and show the player what is in the way.
