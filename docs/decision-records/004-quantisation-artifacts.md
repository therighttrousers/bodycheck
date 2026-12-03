# 004: Rings around lights in the colour pass

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event (Neil, 2026-10-13) was that the colour pass of `003 §3.1` leaves rings around light sources and glowing things. Dither covers or spreads most of them, and the palette itself works well. The goal is a colour pass without the rings, that still chooses hue directly. Neil never saw rings when quantising in linear spaces such as YUV, but those spaces didn't hold hue (`003 §3.1`).

Anti-goals: throwing away the HSV pass while options are compared (it stays in the code until then, to go back to and to compare against); and, for now, changing `palette_card.gdshader`, because Neil wants to see it under each shader.

The record was closed on 2026-10-13. The decision is 2.10: a stored palette, the nearest colour in Oklab by search, and dither by an offset. Outcomes and unresolved items are in [rendering.md](../designs/rendering.md). Section 4 was added the same day, before the record landed: with the pass settled, Neil reworked the palette.

Items 1.1 to 1.3 are about the HSV shader, which is gone. They were not settled and need no answer.

The shaders `mode_x_luma`, `mode_x_palette`, `mode_x_lookup`, `mode_x_partner` and `mode_x_lattice`, named in section 2, were tried and removed, and are not in source control. Their items say what each did and why it lost. `mode_x_offset` became `mode_x.gdshader`, replacing the HSV shader of `003`, which is in the history. The shader cycling of 3.2, the shared file of 3.3 and the third pair of keys of 3.4 went with those removed shaders.

How we work on this: Claude writes the shaders, so that options can be tried quickly. The best options stay in the code, with a key to cycle through them. Every shader retains `uniform bool dither`, because rings are easiest to see with dither off.

A second reason for a stored palette (2.6): one of Neil's children is a pixel artist and is interested in the 2D assets and UI. She needs the palette in hand, not hidden in shader arithmetic.

## 1. Where the rings come from

The claims in this section are about `game/look/mode_x.gdshader`, and come from reading it unless marked measured.

- [~] 1.1 Value is not brightness, so a step of saturation is a step of brightness. In support, at full value, blue's luma falls from 0.69 to 0.38 between saturations of 1/3 and 2/3, while yellow's falls from 0.98 to 0.95. Neil sees worse rings around blue, which fits this claim. This is not the whole cause: see 1.4.

- [~] 1.2 Saturation is chroma over value, so it is unstable in the dark. A faint tint in a glow's tail swings across saturation levels.

- [ ] 1.3 Hue, saturation and value share one dither threshold, so they step on the same pixels. This is untested.

- [x] 1.4 The gray ramp and the coloured ramps disagree about brightness.

  Gray has 16 levels and colours have 9. With these differing counts, `floor(v * levels) / (levels - 1)` pushes dark values down by a different amount in grays and in colours. For example, a value of 0.22 is 0.2 as a gray and 0.125 as a colour. Therefore a falloff that crosses a saturation of 1/4 jumps.

  Measured 2026-10-13 on a capture of the yellow lamp (3.1), on one dither phase, going outwards: luma 0.245, 0.122, 0.200, 0.133. The dip to 0.122 is a coloured band inside a gray one. So yellow rings too, and therefore 1.1 can't be the main cause in this scene.

## 2. Options

- [x] 2.1 Option A: retain HSV, and choose value to match the source's luma after hue and saturation are rounded. It tests 1.1.

  It was built as `mode_x_luma.gdshader`. On the capture of 1.4 it gives the same bands around the yellow lamp, and brightens the bluish tail of the falloff into rings of its own. By eye (Neil, 2026-10-13), it removes an overly bright band around the lamp and around the player, but a bright band around the lamp grows as the player approaches the lamp.

  Rejected, because it retains the fault of 1.4.

- [x] 2.2 Option B (not tried; 2.6 was chosen first): hue, absolute chroma (max − min) and luma. It addresses 1.1 and 1.2. The gamut is no longer a box, so codes are wasted or clamped.

- [x] 2.3 Option C (not tried; 2.6 was chosen first): OkLCh, the polar form of Oklab. It is as B, with even hue steps and a less regular gamut.

- [x] 2.4 Option D (not tried; 2.6 was chosen first): Okhsl or Okhsv. It has a box-shaped gamut, but normalising brings 1.2 back near black.

- [x] 2.5 Option E (tried in Oklab as 2.11, and rejected): a lattice in a Cartesian space. It has no singularities and well-behaved dither, but hue drifts along a shaded ramp, as with YUV in `003 §3.1`. Neil's candidate spaces:
  - YCoCg: of the same family as YUV, exactly invertible and cheap. Its Y weighs blue at 1/4, against 0.07 in luma.
  - IPT: built so that lines of constant hue are straight. Oklab has the same structure, was fitted to retain that property with better lightness, and goes straight from linear sRGB.

- [x] 2.6 Option F: a stored palette, and the nearest palette colour in Oklab, through a 3D lookup texture. It was Claude's pick and Neil's leaning.

  It separates which colours exist, which polar suits, from which colour a pixel gets, which a Euclidean perceptual space suits. The palette of `003 §3.1` can be retained exactly.

  Decision (Neil, 2026-10-13): generate the palette texture at startup for now. When the palette is final it becomes an asset, and the code that generates it becomes the first part of an asset pipeline.

  It was built as `mode_x_palette.gdshader`. `Palette.cs` generates the palette of `003 §3.1` as a 16x16 image, and a second image of the same colours in Oklab. There is no lookup texture yet: the shader compares each pixel with all 256 colours. That is exact, and a change of metric or dither is a change to the shader alone. It used 2.5 ms of GPU time a frame at 320x240 on Neil's machine. A lookup texture can replace the search when the method is settled.

  Lightness has Ottosson's toe (the L_r of Okhsl), because plain Oklab's cube root puts the darkest colours so far from black that the background, at 5/255, would become the darkest gray.

  Dither is between the nearest colour and the second nearest. The share of the second is how far along the line between them the source lies in linear RGB, compared with the 2x2 Bayer threshold. This needs no measure of the palette's spacing.

  Measured 2026-10-13 on a capture of the yellow lamp: the falloff has none of the bright and dark bands of 1.4. Faint bands of hue remain, green and orange around the yellow, where the second nearest colour is of another hue.

  By eye (Neil, 2026-10-13), it was clearly the best yet. There was no apparent value banding, and hues are faithful. Hue banding happens but doesn't bother him. The walls are faintly blue, which is acceptable. The dark background is closer to its true colour.

  Decision: the stored palette, Oklab and the search stand. The dither between two colours was replaced by 2.10.

  Neil tried 9 gray levels in place of 16. With this shader, a thick dark gray band far from the yellow lamp became a thick dark orange one. Rejected, because lights should fall off to gray, not to false colours. With `mode_x.gdshader` the same change removed one band around the player.

  The palette was compared against `mode_x.gdshader`: 6 of the 147 colours in a frame from that shader differed from the palette, each by 1 in one channel, at 127 against 128. The explanation is that a channel of exactly 0.5 is 127.5 of 255, and the shader's arithmetic lands on either side of it. The palette rounds every such channel to 128, so the palette is the one to trust. Nothing was changed.

  Checked 2026-10-13, dither off, one frame: the shader's choice equals the nearest colour computed separately in double precision at all 76,800 pixels. So the Oklab function in the shader and the one in `Palette.cs` agree.

- [x] 2.8 Option: a lookup texture in place of the search. It arose because Neil asked whether the shader could avoid converting to Oklab.

  It was built as `mode_x_lookup.gdshader`: a cube of sRGB colours, each texel containing the places in the palette of the nearest and second nearest colours. The shader then does no Oklab arithmetic and reads three texels a pixel. Only `Palette.cs` knows the metric.

  At 64 to an axis the cube is built in 0.1 s and uses 1.7 ms of GPU time a frame, against 2.5 ms. It is not exact, because a texel represents a block of 4x4x4 colours, so a colour almost as near to one palette colour as to another can go the other way. Measured with dither off: 17,503 of 76,800 pixels differ from the search, nearly all of them the walls. The walls' colour (68, 74, 91) is 0.038 from a pale blue and 0.040 from a gray. The search gives the blue and the lookup gives the gray.

  128 to an axis needs 0.4 s to build and is still not exact. 256 to an axis is exact: 33 MB, and by extrapolation about 6 s to build. So it belongs in the asset pipeline and not at startup.

  By eye (Neil, 2026-10-13), the inexactness shows. The lookup gives thin dark bands that the search doesn't, obvious with dither on.

  Decision: retain the search and find other ways to make it cheaper. 2.5 ms and 1.7 ms are whole frames, so the search costs about 0.8 ms more than the lookup.

- [x] 2.9 Choosing the colour to dither with. The search of 2.6 dithers the nearest colour with the second nearest, whatever its hue, and that is where the bands of hue come from.

  It was built as `mode_x_partner.gdshader`. The search retains the four nearest colours. The partner is whichever of the other three makes the mix closest to the source in Oklab, at the share of 2.6. It is always among the nearest, so the dither can't become coarse.

  Measured 2026-10-13 on one frame: the average of each 2x2 block is off the source by 2.93 of 255 a channel, against 3.43 for the second nearest. 8,891 of 76,800 pixels differ between the two. The walls become a dither of pale blue and gray, and the lamp's falloff has less green and orange in it. It costs no more than the search of 2.6, within the noise of the measurement (2.2 ms a frame against 2.6 ms in the same session).

  By eye (Neil, 2026-10-13), it is good in motion, but against the search of 2.6 it adds a dark band around the yellow lamp, plainer once the player has moved. Neil doubts the ordering: the fourth nearest colour can be far from the nearest. A possible cause of the band, unchecked: the partner is chosen for its ideal share, and a share under 1/8 never shows with a 2x2 pattern, so the pixel stays at the nearest colour.

  Rejected for 2.10, which has no second colour to choose. Untried behind this option: weighting chroma more heavily in the distance, and four colours to a 2x2 block (Knoll's pattern dither), at about four times the cost of the search.

- [x] 2.10 Option (Neil): dither by an offset before the search. Add `mode_x.gdshader`'s offset to the source in Oklab, and take the nearest palette colour to the sum. It does one search, and there is no second colour to choose.

  It was built as `mode_x_offset.gdshader`.

  Scale: on a lattice the offsets span one step. The palette is not a lattice, so the span has to be about the distance between neighbouring colours. Measured 2026-10-13 in Oklab: grays are 0.06 to 0.08 apart in lightness, coloured ramps 0.04 to 0.13, and a colour's nearest neighbour is 0.047 away at the median (0.026 and 0.062 at the quartiles). So no one span fits everywhere: too small leaves bands, and too large mixes colours that are far apart.

  Direction: lightness, a and b each get the 2x2 pattern, shifted by a pixel for a and by a row for b. So a block's four pixels search around four different points and can land on up to four colours.

  There are two uniforms, `lightness_spread`, starting at 0.07, and `chroma_spread`, starting at 0.035. Keys change them (3.4).

  Measured on one frame at those settings: 2x2 block averages are off the source by 3.54 of 255 a channel, against 3.43 for 2.6 and 2.93 for 2.9. Everything is dithered, the back wall included, and the walls are bluer. It was not judged by eye at that point.

  By eye (Neil, 2026-10-13), it is lovely. He likes a lightness spread of 0.07 with a chroma spread of 0.015 or less. Walls and background are nearer the right hue with less chroma spread.

  Measured on the same frame, at lightness spread 0.07, as the error of 2x2 block averages against the source (sRGB of 255 a channel, Oklab lightness, Oklab chroma), in one frame of a dark, mostly gray room:
  - Chroma spread 0.035: 3.54, 0.0059, 0.0118.
  - Chroma spread 0.015: 3.21, 0.0055, 0.0099.
  - Chroma spread 0.010: 3.15, 0.0059, 0.0093.
  - Chroma spread 0.005: 3.03, 0.0060, 0.0099.
  - Chroma spread 0: 3.02, 0.0063, 0.0097.
  - For comparison, 2.6: 3.43, 0.0111, 0.0120.
  - For comparison, 2.9: 2.93, 0.0068, 0.0112.

  Decision (Neil, 2026-10-13): a chroma spread of 0.015, with the lightness spread at 0.07.

  Decision (Neil and Claude, 2026-10-13): this (2.10) is the colour pass. Rationale:
  - It fixes the value banding that began the record.
  - It does one search with no second colour to pick, which is where 2.8 and 2.9 went wrong.
  - Neil judged it the best in motion: the only one that would have made him ask how it was done with 256 colours.

  If one span can't be made to fit: scale the offset by the spacing around the nearest colour, which needs a second search, or a coarse texture of spacing.

- [x] 2.11 Option (Neil): a lattice in Oklab. Round lightness, a and b each to evenly spaced levels, with no stored palette. This is E of 2.5, which Neil feels he didn't give enough attention. If an allocation of levels looks good, a palette for art can be generated from it later. The palette shaders stay in the cycle.

  It was built as `mode_x_lattice.gdshader`. Lightness has levels from 0 to 1. The levels of a and b are spaced evenly about 0, to 0.28 and 0.32 either side, so an odd number of levels retains gray. Keys change the three numbers (3.4). Dither uses the offsets of 2.10, spanning exactly one step on each axis, which is what those offsets were made for. Most combinations of levels are outside sRGB. Those move towards the gray of the same lightness until they are inside, which retains hue.

  Colours were counted 2026-10-13 over a 40x40x40 grid of sRGB colours. For levels given as lightness x a x b, the numbers of combinations reached without and with dither are:
  - 16x5x5: 124 and 192.
  - 12x7x7: 167 and 241.
  - 10x7x9: 169 and 238.
  - 8x9x9: 172 and 250.
  - 16x7x7: 220 and 303.
  - 12x9x9: 249 and 347.

  The shader starts at 12x7x7. Measured on the same frame at those levels: 97 colours were in the frame, and 12 exact grays. 2x2 block averages are off the source by 3.80 of 255 a channel, against 3.21 for 2.10. The gray ramp is clean. The yellow lamp and the cyan player come out as dithers of paler colours, because the lattice has no colour that vivid at that lightness. The lamp's falloff is speckled with teal and orange.

  By eye (Neil, 2026-10-13), rejected. No allocation with a reasonable number of levels gave an accurate impression of the true colours. Odd banding appears with 7 or more levels of b, and stays until the other two are raised a good deal. The cause of that banding was not looked into, since fixing it would not reduce the levels needed. Searching a palette minimises squared error, which is hard to beat.

- [x] 2.7 Linear RGB. Oklab and IPT start from linear RGB, and the colour pass reads sRGB.

  Decision (Neil, 2026-10-13): convert in the shader. HDR 2D might be fine, since there are no other shaders or UI yet, but it waits.
  - Option, chosen: convert in the shader. It is a few lines, and nothing else changes.
  - Option, waiting: turn on the project's HDR 2D setting. The screen texture is then linear, and the shader must write linear. The engine converts to sRGB when it copies to the screen. It changes what every 2D shader and the UI see.

## 3. Tools

- [x] 3.1 A pure yellow lamp is in the "Look" room (Neil), to test 1.1 before building 2.1. It is an emissive ball with a light inside it, out of reach of the torus's light.

- [x] 3.2 Cycling shaders. Decision: `ColorPass` lists the shaders, and the minus key switches to the next. The window's title names the shader in use.

- [x] 3.3 Shared shader code is in `game/look/color_pass.gdshaderinc`.

- [x] 3.4 There are keys for a shader's own settings, down and up: `[` and `]` for the first, `;` and `'` for the second, K and L for the third. The offset shader has a lightness spread and a chroma spread. The lattice shader has levels of lightness, a and b. The window's title shows them.

## 4. The palette, once the pass was settled

Measurements in this section are of one frame of the "Look" room, as in section 2. The error figures are of 2x2 block averages against the undithered source, given as: sRGB of 255 a channel, then Oklab lightness, then Oklab chroma. GPU times are whole frames at 320x240, averaged over 40 frames, and vary by about 0.1 ms between runs.

- [x] 4.1 The palette card. Decision (Neil): draw the palette's own image, stretched over the screen, in place of sweeps through HSV. `palette_card.gdshader` is gone. The image shows the colours there are; the sweeps showed what the pass did with colours there aren't.

- [x] 4.2 Baseline: the palette of `003 §3.1`, with the pass of 2.10. Error: 3.21, 0.0055, 0.0099. Lightness is off by -0.0003 on average where the source is darker than 0.25, and by -0.0037 where it is lighter. 128 of the 256 colours appear in the frame. GPU time is about 2.1 ms.

- [x] 4.3 Option: a palette of 128 (Neil), to speed up the search and to suit pixel art drawn by hand. It has 8 grays, 4 evenly spaced values to a ramp, saturations raised to the power 1.5 to tell them apart, and a lightness spread doubled to 0.14.

  Rejected for 4.4. Error: 5.74, 0.0178, 0.0102. Chroma was maintained, and lightness error tripled, to worse than the search of 2.6. Nearly all of that is one bias: dark areas come out too bright, by 0.0239 on average, against 0.0022 in light ones. Likely cause, not checked directly: the step from black to the first level is large, the dither mixes two colours in equal steps of perceived lightness, and the eye averages light, so a few fairly bright pixels on black read as brighter than was meant. 4.4 fits this likely cause. GPU time is about 1.7 ms, close to what a pass with no search uses.

- [x] 4.4 Option: the same 128 with the values moved (Neil). A ramp's values are steps 2 to 5 of 5 evenly spaced lightnesses, by CIE L*, each turned into luminance. The grays stay as they were. Neil found it looked best with a lightness spread of 0.12, not the 0.14 that the grays' step suggests.

  It is retained in the history as a commit, and was set aside for 4.6. Error: 4.56, 0.0088, 0.0138. Lightness error halved against 4.3, and the bias in dark areas went, to 0.0010. Light areas now come out a little dark, by 0.0109. Chroma error rose by a third. The cause of neither was looked into. GPU time is about 1.6 ms.

- [x] 4.5 Taking the lightness spread from the palette. Decision: `Palette.LightnessSpread` works it out, and the keys change it from there.

  For each colour it takes the step of lightness to the nearest colour up or down the lightness axis, that is, one that differs less than half as much in a and b together as in lightness. The spread is three quarters of the mean step.

  The 0.07 of 2.10 came from one step of the gray ramp, 1/15, which sat in the middle of the coloured ramps' steps. That rule fails when the grays and the ramps have different steps, as in 4.4. The three quarters was fitted to Neil's two choices by eye: it gives 0.068 for the palette of 4.2 and 0.121 for that of 4.4. Two points are few, so it is a starting value. The chroma spread stays at 0.015, set by hand. There is one choice by eye to go on.

- [x] 4.6 Going back to 256, with what the smaller palettes showed. Decision (Neil, 2026-10-13): 16 evenly spaced grays as before, the saturations of 4.3, and ramps of 8 values, which are steps 2 to 9 of 9 lightnesses by the rule of 4.4. The image is 8 wide and 32 high, one ramp to a row, so that a row has one hue and one saturation.

  Error: 2.49, 0.0032, 0.0078. This is the best of any palette or pass in this record. Against 4.2, lightness error is down by about 40% and chroma error by about 20%. Both lightness biases are under 0.001. 173 of the 256 colours appear in the frame. The computed lightness spread is 0.07. GPU time is about 2.0 ms.

  So where the levels sit matters more than how many there are. Against this palette, the 128 of 4.4 costs about 80% more sRGB error and nearly three times the lightness error, in exchange for about 0.4 ms and half as many colours to draw with.
