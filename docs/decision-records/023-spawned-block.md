# 023: The player's spawned block

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

The record was closed on 2026-10-22. Outcomes and unresolved items are in the design docs: [progression.md](../designs/progression.md) and [architecture.md](../designs/architecture.md).

## Context

Boost, as built on branch `boost-ability`, was underwhelming (2026-10-22). As first built, it was added to the player's momentum in any direction, which let a jump plus a boost reach a ridiculous height, built speed over time, and by itself barely moved the player. It was then changed to top up the player's speed along the direction held, with the engine's bounce for a while after. In that form it worked as designed, but Neil didn't like it more. Phase is the game's most interesting ability, and Neil would rather have one that beats it in interest or makes it better. Boost is parked on that branch.

Phase's main limit for traversal is that it needs an entity: none may be near a high passage, or the only one may be too dangerous to get close to. Neil's choice of replacement, from a brainstorm, is a block the player spawns, to phase through, stand on, hide behind and carry. It looks useless, and with phase it may be overpowered.

Puzzle isolation: the game has none yet, and will need it. It is easy to move an entity far from where it started, so it is hard to make a puzzle that needs a fresh target. Neil wants to isolate puzzles by gameplay rules and level design rather than by limits on distance or triggers that remove things, though heavy-handed ways may still be needed. He wants to use The Talos Principle's approach: some isolation the player can get around with effort and understanding, and rewards for doing it. So there will be three kinds of isolation:

- Absolute isolation: known to be impossible to get around while Godot and Jolt behave.
- Strong isolation: believed impossible.
- Weak isolation: takes effort, understanding and persistence.

A block the player spawns lets the player break puzzles it has already solved.

Neil's constraints:

- At most one block at a time.
- A limit in space rather than time, so that taking time to think isn't punished.
- One button, with no direction, since his laptop's keyboard doesn't register Z with up and a side held.

## 1. The block

- [x] 1.1 How many blocks?

  Decision (Neil): one. Spawning it again takes it from wherever it was. Maybe two later, though he doubts it.

  As built: `WorldNode` builds the one block with the world, disabled and hidden, which removes it from the engine's space, and gives it to the player's controller. Spawning enables and shows it. Since it is one entity for the world's whole life, it needs no code to create or free entities while the world runs.

- [x] 1.2 Is the block removed when it is far from the player?

  Decision (Neil): no. With at most one, the player can't lose it, and removing it would undo what the player built in a puzzle.

- [x] 1.3 The block's body.

  Decision (Neil): a block's size, with mass 1, which is the player's mass, to start with. The existing blocks are cumbersome to carry, and this one should be less so. It is to be tuned by playing.

- [x] 1.4 Its looks.

  Decision (Neil): a ghost of a block, for now: the block's model, see-through. The block's model is a cube like Portal's companion cube without its markings. As built: at 40% opacity.

- [~] 1.5 Neil: the block talks. It is the only thing in the world that can't move by itself, and talks. Even doors open and close. It has to accept whatever life throws at it, or whatever throws it at life.

  Not built: there is no speech yet. The block raises a cue when it is spawned, for whatever reacts.

## 2. Spawning

- [x] 2.1 Where does the block appear?

  Decision (Neil): always under the player, so that spawning needs no direction.

- [x] 2.2 How does it make room?

  Options:

  - (a) Check first that the player and the block fit, 1 tile by 2.8, and fail if not.
  - (b) From Neil: move the block through entities from the player's center downward, without a check.

  Decision (Neil): (b). The check would be complicated to predict. Two-tile-high tunnels, where (b) would leave the player and block overlapping, will be rare, since they are hard to traverse while carrying and keep the player from jumping.

  Measured (2026-10-22): on the floor, the block stopped at the floor, inside the player's feet, and the engine never pushed them apart. The block is wider than the player, so their least overlap is sideways, and any push would have been sideways too.

  As built: after the block's move, the player moves up through entities by as much as the block fell short, onto the block. In the open air that amount is nothing, and on the floor it is the block's height. Either move stops at a tile.

- [x] 2.3 How does the block move when spawned?

  Options:

  - At rest, so a player in the air lands on it and pushes it down.
  - With the player, so a player in the air stands on it at once and can jump off it: a double jump that leaves a block behind.

  Decision (Neil): build both, start at rest, and choose by playing. The feature is `PlayerSpawnMotion`.

- [x] 2.4 The button.

  Decision (Neil): Z, which was boost's button, and which becomes `spawn`. Also L, and the right trigger on a gamepad.

- [x] 2.5 How is spawning prevented from becoming flight?

  Decision (Neil): a cooldown on spawning. It may be long, since spawning isn't a movement ability. It limits spawning only, not phasing through the block or jumping off it, unless playing shows they need limiting too. The feature is `PlayerSpawnCooldownTime`, in game time.

  Measured (2026-10-22), with probes that played the obvious strategies for 12 seconds, starting from the floor:

  - First strategy: jump, holding it for a full jump; spawn as soon as the player falls; jump off the block on landing; repeat. With the block at rest and a cooldown of 1 second, the player climbed about 1.75 tiles a second without end: flight. With 1.25 seconds or more, the best was about 9.9 tiles. With the player's motion and 1 second, the best was 9.4.
  - Second strategy: jump; spawn as soon as the player falls; phase up through the block; repeat. With the block at rest, with cooldowns from 1 to 2.5 seconds, the best was 7.3 to 8.3 tiles. Nothing paused the game for the aim.

  As built: 1.5 seconds, for a margin over 1.25.

## 3. Open

- [ ] 3.1 Puzzle isolation by the block's size. A block wider than a tile can't go into a one-tile shaft. If spawning needed room, such a block couldn't be spawned in one. Raised by Claude; not decided.

- [ ] 3.2 Puzzle isolation by lasers that destroy the block when it crosses them. A clever player may get around this by hiding behind it or baiting a robot. Raised by Claude; not decided.

- [ ] 3.3 Does boost come back, in some form, or does the block replace it?
