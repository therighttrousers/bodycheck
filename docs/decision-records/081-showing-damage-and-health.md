# 081: Showing damage and health

Status: open. Nothing is settled yet.

## Context

The inciting event (2026-12-12) was carving a first piece out of issue #137, damage and health. The issue asks for basic visuals, a HUD or health bar or a more ambient indicator, NPC health bars, and basic audio, such as an electrical buzz or pop. It also states a principle: show every change of the game's state in two ways visually and one way aurally. Advanced visuals and audio get an issue of their own, so what is chosen here must not prevent them.

Neil (2026-12-12): show damage and health diegetically where possible. At 320x240, a diegetic display of health is unlikely to be precise or quick to read. Smoke rising from the player, for example, gives only a rough idea of health, and takes a couple of seconds to read. So the HUD or overlays will probably be needed as well, but whatever isn't diegetic should be unobtrusive.

Constraints:

- A tile is 16 pixels, so the player, 0.8 by 1.8 tiles, is about 13 by 29 pixels. Its eyes are a few pixels each.
- The palette has 256 colours, with dither.
- Everything that moves has eyes ([high-level design](../designs/high-level-design.md#art-direction)), so eyes are something the player and every NPC share.
- The HUD already shows a save by playing an animation that an artist edits, and hides the element when it ends (`079`).

Two things are shown: damage, an event that lasts an instant, and health, a state that lasts. Healing, which starts after a delay standing still, is a change of the state that the player waits for.

## 1. What health is

- [ ] 1.1 Is health a few whole units, or a continuous amount? Options:

  - (a) A few whole units, such as 4. A hit costs at least one. A beam costs one for each interval it touches. Healing restores one at a time.
  - (b) A continuous amount, which each display shows at a few levels.

  (a) makes every display exact, even at low resolution, because each state looks different from the next. (b) allows finer tuning of damage, but a display at a few levels hides changes smaller than a level.

## 2. Damage

- [ ] 2.1 How is a hit shown? Candidates:

  - A burst of sparks, or an electrical arc, from where the hazard touched the body.
  - A flash of the body, for two or three frames, in one of the palette's light colours.
  - A pause of the game for a few ticks, a hit-stop.
  - A pop or a buzz, as the issue proposes.

  Leaning (Claude): sparks and a flash, with a pop. That is two ways visually and one aurally, all of them on the body that was hit, so they work for NPCs too.

- [ ] 2.2 How is the move to a hazard respawn shown (`080 §3.3`)? Candidates: the player breaks up into dither and disappears, the camera cuts, and the player forms again from dither at the hazard respawn. The dither is already part of the look, so this costs little art.

## 3. Health

- [ ] 3.1 How does health show on the body? Candidates:

  - (a) The eyes. Their colour, brightness or flicker changes with health. The eyes are where a player looks, and every NPC has them, so the same rule shows everyone's health. A few pixels can show 3 or 4 states by colour.
  - (b) A strip of lights on the body, one segment per unit of health. It is exact if units are few, but each segment may be a single pixel. The models would need it.
  - (c) Sparks or smoke, more often as health falls. It is slow to read, as Neil says, but it adds to the others.
  - (d) The animation, such as a stutter in the walk. It shows only while the body moves, and it doesn't change the physics.

- [ ] 3.2 How does health sound? Candidates: a hum or a servo whine that rises as health falls; a chime when health is full again.

- [ ] 3.3 What shows health precisely, outside the world? Candidates:

  - (a) A battery on the HUD, a 3D model in the style of the 1980s like the cassette, with one cell per unit of health. It appears when health changes, stays while health is low or healing, and fades away at full health. An animation decides when it shows, as for the cassette.
  - (b) A small bar over the body that changed, shown for a short time after each change. The same bar serves NPCs, which the issue asks for.
  - (c) An overlay over the whole image at low health, such as compression artefacts, a shift of the palette, or noise. It is hard to miss, so it suits only health that is nearly gone.

  (a) is in a corner, so it is unobtrusive, but it is far from where the player is looking. (b) is where the player is looking, and it is the same for the player and NPCs, but it covers part of the world.

- [ ] 3.4 Which combination? Leaning (Claude): the eyes (3.1 a) as the display on the body, for the player and NPCs alike. The battery (3.3 a) shows the player's health precisely, and only when it matters. A hum (3.2) shows that health is low. The issue's advanced visuals, such as an aura when almost dead or compression artefacts, add to these later.

## 4. Healing

- [ ] 4.1 How does the player know that healing has started, how far it has got, and that it has finished? Candidates: the battery appears and fills cell by cell; the eyes brighten a step at a time; a tone rises; a chime and a flash of the eyes when health is full.
