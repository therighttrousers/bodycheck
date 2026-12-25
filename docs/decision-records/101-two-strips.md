# 101: A second strip to play in

Status: open. 1.3, 1.5, 2.5, 3.4, 3.6 and 4.1 are still to be settled.

## Context

The inciting event (2026-12-24) was Neil's idea for an ability that moves the player between the playable area and the area just behind it, where sleeping robots, lamps and lampflies are. Lamps would become platforms, holes behind the playable area would become ways through, and lampflies could be phased.

This record is about the prototype of that ability, which is meant to show whether crossing is fun and readable before levels are designed for it.

Goals:

- The player's Z says which strip it is in, with no other state to keep in step with it.
- Where the two strips have the same tiles, nobody has to lay them out twice.

Anti-goals:

- Free movement along Z.
- Choosing where each block or robot starts along Z. An LDtk field for that can come later.

## 1. Crossing

- [x] 1.1 Does the player move continuously along Z, or between two places?

  Decision (Neil): two places, one tile apart: the foreground strip at Z = 0 and the background strip at Z = -1. The player is teleported, not glided, so that its Z is always one or the other. An effect covers the jump.

  Rationale (Claude): a body between the strips would touch what is in both, and there is no spare input for depth.

- [x] 1.2 Where can the player cross?

  Decision (Neil): wherever there is room, including in the air, with as few restrictions as possible.

  Rationale (Neil): a difference between the strips takes effort to lay out, so each one gets some thought, and the ability exists early enough to have in mind when placing background props.

  Rejected: only at access points that a level's designer places.

- [ ] 1.3 What happens to what the player carries?

  In the prototype, it stays in its strip and falls.

- [x] 1.4 What if something is in the way?

  Decision (Claude, and Neil agrees): the player doesn't cross. An experiment showed that a player that crosses into a block with their centres aligned stays stuck inside it. The press is remembered for 0.1 seconds, and the player crosses if the way becomes clear in that time. There is no cooldown, because each crossing needs a new press.

- [~] 1.5 What is the input?

  Decision (Neil): a button of its own, V on a keyboard, which crosses to the other strip. On a gamepad, he wants to try the left trigger.

  Rejected after playing it (Neil): up crosses to the background, and down to the foreground. The user often presses a direction just before phase, and crossed instead, which made juggling harder. Up also talked to a lampfly when the user meant to cross. Delaying the crossing, or acting when the key is released, would fix the first, but every ability should be as snappy as possible.

  The case for up and down was that the user needn't remember which strip the player is in. Seeing which one it is should make that unnecessary (3.5).

## 2. What is in each strip

- [x] 2.1 How are the background's tiles laid out?

  Decision (Neil): in a layer of exceptions, `BackgroundExceptions`. An empty cell means the same tile as the foreground's, `Open` means no tile, and any other value is a tile. LDtk needs an IntGrid's values to be contiguous, so `Open` is 1, and each tile is one more than its `TileIndex`.

- [x] 2.2 What are the tiles' colliders?

  Decision (Claude): each strip has its own side faces, and there are faces between the strips where only one of them is solid. Without those, a cast along Z reports that the way into a tile is clear.

- [x] 2.3 How do doors and platforms block both strips?

  Decision (Neil): their bodies and models are deep enough for both, and centred between them at Z = -0.5, so that a body is still given by its half sizes.

- [x] 2.4 What about spikes, respawns and robots?

  Decision (Neil): spikes hurt only in their own strip. A respawn is in the foreground, so it moves the player back there. An awake robot is always in the foreground, and its laser reaches both strips, which puzzles can use.

- [~] 2.5 Are lampflies and background props solid?

  In the prototype, they are, for a body in the background. Their bodies move there, as #381 asks. A prop's collider is its whole box in LDtk, so a tall lamp is a wall in the background as well as a platform.

  Neil wants a few boxes for each prop later, laid out in the editor to match its model. For now, the whole box is fine, and so is a solid lamp post.

## 3. Seeing the player

- [x] 3.1 How is the player shown behind the foreground's tiles?

  Decision (Neil): the tiles are cut away around the player by blending, once they cover it completely. He tried three ways. Blending is the most legible, and it looks good even without the colour pass's dither. The player should have to move into the hidden space before the user sees it.

  Rejected: cutting them away by dithering, which is less legible, and darkening them in the player's shape, which shows only the player and not the way ahead.

- [x] 3.2 Where is the player's light?

  Decision (Claude): at a fixed Z in front of the foreground's tiles, so that it is never inside them. Those tiles cast no shadow from it while the player is in the background, or the player would be dark in a cutaway.

- [x] 3.3 Does the map change?

  Decision (Neil): not for now.

- [~] 3.4 When does the map show the background?

  Leaning (Neil): only once the player has the ability.

- [x] 3.5 How can the user tell which strip the player is in?

  Decision (Neil): the tiles of the strip that the player isn't in are darkened, in place of a constant darkening of the back tiles. The player's light reaches everything, and entities aren't darkened. In play (Neil), it works really well.

  Decision (Claude): the tiles' materials are darkened, as the constant darkening did.

  Decision (Neil): both strips are darkened by 0.6, and the change is instant. The symmetry helps show that the background strip is a real place too, and the strip that the player isn't in looks muted. An instant change isn't jarring, and it grabs attention.

  Obsidian is so dark already that it barely changes. Neil accepts that, because rooms made only of obsidian should be rare, and shouldn't contain surprises anyway: their shapes are hard to read.

  Decision (Neil): the back wall brightens with the background strip, but stays darker than its tiles: it is darkened by 0.8 while the player is in the foreground, and by 0.4 while the player is in the background. The change gives more contrast between the two. At full brightness, the wall looked like tiles that the player could stand on.

  Rejected:

  - Leaving the front tiles out of the player's light. In play (Neil), it usually made the strip obvious, but not always.
  - A negative light, which would subtract the same amount everywhere, so dark rooms would turn black.
  - A fullscreen shader, which would have to tell entities from tiles.

- [~] 3.6 How does a cutaway work with water?

  Two see-through things that overlap need an order, and a thing that is seen through refracting water must not itself be see-through.

  Leaning (Neil): dither the water, because crossing will be a bigger part of the game.

## 4. The story

- [~] 4.1 Why does everyone else stay in the foreground?

  Leaning (Claude, and Neil likes it): they don't cross, rather than they can't, because the player watches sleeping robots walk out of the background. It is the service space behind every room. Light and talk cross between the strips, and bodies don't. The player was a maintenance robot, and remembers how. Jokes about it are deadpan, from characters who find it ordinary.
