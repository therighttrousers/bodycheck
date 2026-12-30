# 116: Warping space when an ability teleports

Status: open. How the effect looks may be tuned more (2.1), and an effect for cancelling a phase is still to be tried (3.2).

## Context

Phase has no effects yet (issue #62): the throw is an instant cut. Every one of the player's abilities involves teleportation somehow, so Neil wants an effect that suggests warping the fabric of spacetime. The throw comes first. `115 §2.2` has the first thoughts about it.

Neil's idea (2026-12-30): a transparent sheet with a high refractive index lies over the screen. After a throw, someone pinches the sheet at the center of mass of the two entities, and plucks it. This makes waves through the sheet that last a short time: 0.5 seconds, or 0.25 if that is too distracting.

Goals:

- The effect hides the cut, and shows which two places the bodies went to.
- Several plucks at once combine, because a throw has no cooldown (`115 §1.4`).
- The same effect serves other abilities, with other shapes and strengths.

Anti-goals:

- Covering what the player needs to see to act next, such as the next target.
- Distorting the interface.

## 1. How it is built

- [x] 1.1 What shape is the pinch?

  Decision (Neil): a line, from where the throw placed the player to where it placed the target on its first tick. A point is a line whose ends are the same, so an ability that moves one body can use the same effect.

- [x] 1.2 How are the waves computed?

  Options:

  - (a) Simulate the sheet's height on a grid, one step per frame.
  - (b) Draw the height of every pluck into a texture, and refract with it in a second pass.
  - (c) Calculate each pluck's slope from a formula for each pixel, and add the slopes, in one pass.

  Decision (Claude, for Neil's review): (c). It stores nothing between frames, and plucks add up as waves do. (a) would let waves reflect off walls, which nobody has asked for.

  The formula is that of a plucked string that is let go from rest. If the pinch has the height f(d) at a distance d from the line, then at the time t its height is the average of f(d - ct) and f(d + ct), for waves with the speed c. So the pinch splits in two and moves away from the line on both sides. The whole fades out over the pluck's duration.

  A refracting sheet shifts what is behind it in proportion to its slope. So a pixel shows the image at a place shifted along the line's normal, which draws the image in toward a pinch.

- [x] 1.3 Where in the pipeline is it?

  Decision (Claude, for Neil's review): on a canvas layer below Godot's default one, which is drawn just after the 3D world. So it warps the world, and not the HUD, the letterbox or the aim marker, which are drawn later. It comes before the colour pass, so its result has the palette's colours.

- [x] 1.4 Which time does it use?

  Decision (Claude, for Neil's review): game time, as for the world's other animations (`103`). So a new aim slows the waves with everything else, and holds them still in the pause.

- [x] 1.5 How does the game learn of a throw?

  A cue has no place, and names a moment that the entity's own scene presents (`083 §5.4`). The effect needs the places of both bodies after they have moved, which can be short of where the phase sends them, because tiles stop them.

  Decision (Claude, for Neil's review): an event on the player's controller, raised after the bodies have moved, with where each is.

- [x] 1.6 How long is the pinched line?

  Decision (Neil): the line between the bodies is stretched about its center by the parameter `Stretch`. He wanted an obviously elongated wave, which the other parameters couldn't give. A stretch of 0 makes the line a point.

- [x] 1.7 Do the waves have a highlight?

  Decision (Neil): yes, on the crest, even where the background is light enough to show the waves.

  It is white light, added to the image after it is shifted (Claude, for Neil's review). Multiplying the image's brightness instead would show nothing on black.

- [x] 1.8 What shape are the waves from a line?

  Options:

  - (a) A pill, straight along the line and round at the ends. It is the shape of a real wave from a line, which is as far from the line everywhere.
  - (b) An ellipse whose foci stay at the ends of the line. At first, its sides move much faster than its ends.
  - (c) An ellipse whose two half-axes both grow at the speed of the wave, starting from the line.

  Decision (Neil): a true ellipse, after he saw (a). Of the two, (c) (Claude, for Neil's review), because it opens evenly. The distance that a wave has travelled to a pixel has no simple formula, so the shader approximates it with one step of Newton's method. Neil tried one step, and it seemed enough. For a phase's throw at 320x240, one step is off by at most 1.9 pixels (Claude, measured). The wave bulges slightly between its ends and its sides, with a corner there that is about 40 degrees in the first frames and fades to under 10. A second step would leave at most 0.5 pixels, and almost no corner after the first frames.

## 2. How it looks

- [~] 2.1 The duration, the speed, the width and the strength of a throw's waves are to be tuned by eye.

  Start (Claude): 0.5 seconds, 12 tiles per second, a width of 0.6 tiles, and a shift of at most 0.75 tiles. Neil added a stretch of 3, and Claude a highlight of 0.25. At 0.4, the highlight covered the bodies with a bright bar in the first frames. Before the stretch and the highlight, in captured frames, the ripple stopped being visible after about 0.35 seconds. It shows well on textured tiles and on the bodies, and little on plain or dark backgrounds, because refraction only moves what is there.

  Neil's tuning, which he is pretty happy with, and may change more: 0.3 seconds, a width of 0.2 tiles, a shift of 2 tiles and a stretch of 2, with the speed and the highlight as they were.

  - What makes the warp distracting is mainly the number of pixels that it affects. So lowering the width helped more than lowering the shift, and a greater shift made up for the lower width.
  - The duration matters next.
  - An ellipse shows the direction of the throw with less stretch than a pill needs.

## 3. Other uses

- [x] 3.1 Which other abilities pluck the sheet?

  Decision (Neil): these two, each with a pluck at a point.

  - Spawning the block, at the block's center.
  - Crossing to the other strip, at the player's center.

  Each has settings of its own (3.3). The game plucks on the cues `Spawned` and `Crossed`, which are raised on the body after it has moved, so no new events are needed.

- [ ] 3.2 What effect does cancelling a phase have?

  Neil's first idea was possibly a small pluck. A cancel doesn't teleport anything, so without a pluck, a warp always means that something jumped (Claude).

  Leaning (Neil): try a fault in the monitor's signal (`083`), in a change of its own.

- [x] 3.3 How do the plucks of the spawned block and of crossing look?

  Decision (Neil), tuned by eye, starting from the settings of the throw:

  - Block: the waves move at 1 tile per second instead of 12. The block looks as if it leisurely fell out of a wormhole.
  - Crossing: it lasts 0.15 seconds, with waves at 15 tiles per second. It has to be the least distracting of all the effects, because players will have to cross repeatedly while jumping over hazards that are in only one strip, and because it is right on top of the player.

- [x] 3.4 Does crossing still need its flash?

  Decision (Neil): no. The blue box that flashed at the player was always a placeholder, and together with the warp it was too distracting. `CrossFlash` is removed.
