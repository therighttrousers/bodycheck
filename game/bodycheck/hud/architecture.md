# `game/bodycheck/hud/`

Relevant decision records:
- [079: The HUD](../../../docs/decision-records/079-hud.md)

## What it is

This directory contains the scripts of the heads-up display, the HUD: the fixed elements drawn over the world while the game is played, such as the save indicator. The HUD's scene, `assets/hud/hud.tscn`, contains its elements, and an artist lays them out in the editor. What the HUD shows, and how it is drawn, is described in [interface.md](../../../docs/designs/interface.md#the-hud) and [rendering.md](../../../docs/designs/rendering.md#pipeline).

## What it is not for

Overlays that mark something in the world, such as the interact prompt, don't belong here, because they move with what they mark. Menus and the dialogue's text box don't belong here either. Deciding when the HUD shows something doesn't happen here: the top-level scene calls the HUD when that happens.

## `HeadsUpDisplay`

`HeadsUpDisplay` is the script of the scene's root. Its methods show what has happened, such as `ShowSaved`. Each method plays an animation of the scene's `AnimationPlayer`, so the artist decides how an element appears and disappears. `ShowSaved` plays `saved` from its start, even while it is already playing.

Every element is visible in the scene, so that the artist can see it while laying it out. The scene's `RESET` animation makes each element visible, because the editor applies `RESET` before it saves the scene, and an element that an animation had hidden would otherwise be saved hidden. When the HUD is ready, it hides the elements listed in its `HideOnStart`, and the animation that shows an element in play makes it visible again (`079 §2.3`).

A test checks that the scene sets what the script requires: the animations, each animation that the script plays, and the elements of `HideOnStart`.

## `HudLayer`

The scene's elements are in `HudLayer`s, which are canvas layers. A layer's `Dithered` setting decides whether the colour pass dithers its elements. A dithered layer has the `World` role, so it is drawn with the world's image, below the colour pass. An undithered layer has the `Interface` role, so it is drawn above the colour pass. 3D elements belong in a dithered layer, and 2D elements, such as pixel art and text, in an undithered one (`079 §1.1`).

The artist anchors each element to its layer, so it is placed relative to the game's viewport, whatever the viewport's size. The project's viewport size is 320x240, so the editor shows the layer at the game's resolution, the size of the viewport at low resolution. At full resolution, the viewport has the window's size, so the layout can be tested at other sizes (`079 §1.4`).

A 3D element is a `SubViewportContainer`, whose `SubViewport` has its own 3D world, camera and light, and a transparent background (`079 §1.2`). The container's size is the size of the image in the game's pixels.
