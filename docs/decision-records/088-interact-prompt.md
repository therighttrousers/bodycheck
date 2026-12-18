# 088: The interact prompt's button and text

Status: closed. The outcomes are in [the interface's design doc](../designs/interface.md), [rendering.md](../designs/rendering.md), [dialogue.md](../designs/dialogue.md) and [the overlays' doc](../../game/bodycheck/overlays/architecture.md). The unsettled items moved to the interface's open questions.

## Context

The inciting event (2026-12-17) was issue #252, which replaces the interact prompt's placeholder speech bubble with the image of a button and translatable text. `063 §3.6` had settled that the prompt is the up arrow's glyph and a word, and that the word is a label translated in code. Issue #280 has since moved all input to G.U.I.D.E (`072`), which bundles icons of keys and buttons.

Neil added a goal that no record or doc stated: each prompt can have its own text, such as "Talk" above a door, or "Fix" or "Insert battery", whatever the story and setting need.

Goals:

- The prompt shows the Up key's icon and a translated word, in white with a black outline.
- The word comes from the level data.
- The icons stay swappable, since a family artist may draw our own.

Anti-goals:

- Showing the player's own binding, or a gamepad's button when a gamepad was used last.
- Extracting the level data's text into the translation template.

## 1. The icon

- [x] 1.1 Where does the Up key's icon come from?

  Options:

  - (a) G.U.I.D.E's bundled icons, Xelu's Free Controller & Key Prompts. They are 100x100 and smooth, so at 320x240 they would be scaled down to about 12 pixels, would lose their detail, and would clash with the look.
  - (b) G.U.I.D.E's formatter, `GUIDEInputFormatter`, which renders an action's current binding. It renders a key as its name, such as "Up", on a keycap, in a `SubViewport`, asynchronously, scaled to a height, and caches the result on disk. The result isn't pixel-exact, and the formatter's icons are its own renderers' rather than ours.
  - (c) A pixel-art atlas under CC0, such as Kenney's ("Asset Jesus").
  - (d) A placeholder drawn by Claude.

  Decision (Neil): (c), Kenney's Input Prompts Pixel 16×. Its icons are 16x16, the height of a line of 12-pixel text, and it has gamepad icons for later. Neil also downloaded Kenney's Input Prompts Pixel 1-Bit, in case the coloured pack turns out too colourful. Only each pack's packed tilemap and licence are kept, because each pack's directory of single tiles repeats the tilemap in 816 files.

  The icon is an `AtlasTexture` cut from the tilemap, so another icon, pack or artist's drawing needs no code.

## 2. The text

- [x] 2.1 Where does `Translatable` belong, now that the overlays need it as well as the state?

  Options: the overlays use the state, which adds `overlays --> state` to the graph of the game's parts, or `Translatable` moves to the root namespace, `BodyCheck`, which is for things that more than one part needs.

  Decision (Claude, during implementation): the root. The overlays have nothing to do with the game's state, and more than one part now needs `Translatable`.

- [x] 2.2 How does a trigger name its prompt's text?

  Decision (Neil): from an LDtk enum, `Prompt`, whose values are the prompts, such as `Interact` and `Talk`. The text is data that needs translating, like a name given in LDtk (`063 §3.6`). The enum gives level designers a fixed list of words, and translators a fixed list of texts.

  A value of an LDtk enum is an identifier, so the reader turns its underscores into spaces: `Insert_battery` is "Insert battery". The text is translated where it is shown, in the context `interact prompt`.

- [x] 2.3 Must a trigger fired by touch, or at the world's start, have a prompt?

  Options:

  - (a) The field is nullable. It must be set on a trigger fired by interacting, and must be null on every other trigger.
  - (b) The field isn't nullable, and its default in LDtk is `Interact`. Other triggers ignore it.

  Decision (Neil): (b).

- [x] 2.4 What font is the text?

  Decision (Claude, during implementation): Fusion Pixel at 12 pixels, as all of the interface except dialogue is (`074 §1.2`). The issue suggested the dialogue's 10-pixel font, but dialogue is meant to be the only exception. An outline size of 2 gives a one-pixel black outline.

- [x] 2.5 Which translation gets the prompts first?

  Decision (Claude, during implementation): Simplified Chinese, which has the interface's other translations. "Interact" is 互动 and "Talk" is 交谈. No native speaker has checked them.

## 3. Drawing it

- [x] 3.1 Is the prompt drawn above or below the colour pass?

  `052 §3.2` put the speech bubble below the colour pass, as the aim marker is. Below it, the colour pass dithered the key's light grey into a checkerboard of white and cyan, and the arrow was hard to see.

  Decision (Claude, during implementation): above, in a canvas layer with the interface's role, as the menus, the dialogue box and the HUD's 2D elements are. It is interface, and the dither changes even the palette's colours.

- [x] 3.2 Who lays it out?

  Decision (Claude, during implementation): an artist, in the scene `game/assets/prompts/interact_prompt.tscn`, as with the menus (`087 §4.1`). The code finds its label by the unique name `Text`, sets the text, and places the scene's root, centred above the trigger at whole pixels. The rest of the scene is free to change.

## 4. Left open

- [ ] 4.1 How does the level data's text, the prompts and the names given in LDtk, reach the translation template? Until it does, the PO files list the prompts by hand, as they do text set in code.
- [ ] 4.2 Does the prompt show the player's own binding, and a gamepad's button when a gamepad was used last? That needs our bindings mapped to our icons, or G.U.I.D.E's formatter given pixel-art styles.
- [ ] 4.3 Does the game use the coloured icons or the 1-bit ones?
