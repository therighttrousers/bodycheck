# 104: Trying the look without dither

Status: closed. Whether to keep dither off (1.2) went to the open questions of [rendering.md](../designs/rendering.md#open-questions).

## Context

The colour pass has dithered since `003 §3.2`, and `004 §2.10` settled how. Whether dither would end up on or off was never settled (`062`, Context). The inciting event (2026-12-25) was that props now have some detail in them, such as the consoles' screens.

## 1. Dither by default

- [x] 1.1 Does the colour pass dither by default?

  Decision (Neil): no, as a trial, to be played with for a while.

  Rationale (Neil):

  - Lighting without dither falls in solid bands, which looks good, and nicely retro.
  - Dither gives up spatial resolution for a little more apparent colour depth. With detailed props, that might not be a good trade.

  As built (Claude): `ColorPass.Dither` is off by default, on the title screen as well as in play. Key 5 still turns dither on in play, and the spreads of `004` are unchanged.

- [ ] 1.2 Is dither left off?

  Neil hasn't decided. The palette was fitted with dither on (`004 §4`), and `004` found that dither covers most of the rings around lights, so both are worth watching during the trial (Claude).
