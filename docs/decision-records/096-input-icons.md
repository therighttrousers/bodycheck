# 096: Icons for keys and buttons

Status: closed. The outcomes are in [interface.md](../designs/interface.md#icons-of-keys-and-buttons) and [the input's doc](../../game/bodycheck/input/architecture.md#icons). The unsettled items moved to the interface's open questions.

## Context

The inciting event (2026-12-21) was issue #334, which lets the player remap the controls, and shows the icon of the bound input wherever the interface names one. This record covers only the icons (Neil).

Goals:

- A table maps keys, and the buttons and stick directions of each family of gamepads, to Kenney's icons (`088 §1.1`).
- An artist can edit the table.
- The interact prompt shows the Up key's icon from the table, so that the table can be tested by hand.

Anti-goals:

- Remapping, making interact an action of its own, and choosing which binding or which gamepad's icons to show.

## 1. The table

- [x] 1.1 What form does the table have, and where does it live?

  Options:

  - (a) A resource that maps each input to a region of the tilemap.
  - (b) A resource that maps each input to a texture, which is an `AtlasTexture` for an icon cut from the tilemap.
  - (c) A table in code.
  - (d) A table that someone else has published for Kenney's pack.

  Decision (Claude, during implementation): (b), with its type in `input/`, as the issue suggested. The inspector shows each icon beside its key, and an artist can replace one icon with an image of their own. With (a), every icon would have to come from one image, which the PlayStation symbols can't (2.2). An artist couldn't edit (c).

  Rationale against (d): a search found only one, in a game under the GPL, which this repository can't copy from. Ours was made from the tilemap, and then compared with that one.

- [ ] 1.2 What is shown for an input that has no icon? The issue suggests a blank keycap with the key's name in Fusion Pixel. The coloured pack has blank keycaps of 16 and 48 pixels.

## 2. Icons that don't fit one tile

- [x] 2.1 What is the icon of a key that is larger than a tile?

  Kenney draws keys with long names across two tiles, and Enter across four, in the shape of the ISO key.

  Decision (Claude, during implementation): the whole key, so an icon can be up to 32 pixels wide. A wide icon fits in a line of text.

  Decision (Neil), for Enter: an icon of our own, 32 pixels wide and 16 high. Kenney's is 32 pixels high, and looked comically large in the interact prompt. Neil made ours from the Backspace key, and gave its arrow the tail of Enter's. It is in a separate tilemap, `tilemap_alternates_packed.png`, so Kenney's stays as it was downloaded.

- [x] 2.2 Where do the icons of a PlayStation controller's face buttons come from?

  Kenney draws each symbol as two halves in neighbouring tiles, to be drawn one over the other, so no region of the tilemap contains a whole symbol.

  Options:

  - (a) Put the halves together in an image of our own.
  - (b) Put them together in the tilemap.
  - (c) Put them together in code.

  Decision (Claude, during implementation): (a), `playstation_face_buttons.png`. (b) would be lost if the pack were downloaded again. (c) is code for four icons. If the game switches to the 1-bit pack, the image must be made again from that pack.

- [x] 2.3 Which label does a Nintendo controller's icon show?

  Decision (Claude, during implementation): the label at the button's position. Godot names a button by its position on an Xbox controller (`093`), so the icon of `JoyButton.A`, the bottom button, shows a B.
