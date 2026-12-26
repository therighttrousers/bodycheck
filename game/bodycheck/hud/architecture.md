# `game/bodycheck/hud/`

Relevant decision records:
- [079: The HUD](../../../docs/decision-records/079-hud.md)
- [083: Showing damage and health](../../../docs/decision-records/083-showing-damage-and-health.md)

## What it is

This directory contains the scripts of the heads-up display, the HUD: the fixed elements drawn over the world while the game is played, such as the save indicator and the health bar. The HUD's scene, `assets/hud/hud.tscn`, contains its elements, and an artist lays them out in the editor. What the HUD shows, and how it is drawn, is described in [interface.md](../../../docs/designs/interface.md#the-hud) and [rendering.md](../../../docs/designs/rendering.md#pipeline).

## What it is not for

Overlays that mark something in the world, such as the interact prompt, don't belong here, because they move with what they mark. Menus and the dialogue's text box don't belong here either. Deciding when the HUD shows something doesn't happen here: the top-level scene calls the HUD when that happens.

## `HeadsUpDisplay`

`HeadsUpDisplay` is the script of the scene's root. Its methods show what has happened, such as `ShowSaved`. Each method plays an animation of the scene's `AnimationPlayer`, so the artist decides how an element appears and disappears. `ShowSaved` plays `saved` from its start, even while it is already playing.

Every element is visible in the scene, so that the artist can see it while laying it out. The scene's `RESET` animation makes each element visible, because the editor applies `RESET` before it saves the scene, and an element that an animation had hidden would otherwise be saved hidden. When the HUD is ready, it hides the elements listed in its `HideOnStart`, and the animation that shows an element in play makes it visible again (`079 §2.3`).

A test checks that the scene sets what the script requires: the animations, each animation that the script plays, the health bar, and the elements of `HideOnStart`. It also checks that every track of every animation names a node of the scene, so that renaming or moving a node can't silently stop an animation.

`ShowHealth` passes the player's health, its maximum health, and how many sources of continuous damage are on it to the scene's `HealthBar`. `Play` calls it every frame, and the bar redraws only when what it shows changes.

## `HealthBar`

`HealthBar` is the script of the health bar's scene, `assets/hud/health_bar.tscn`, which the HUD's scene contains. The bar has one segment per unit of maximum health, as [interface.md](../../../docs/designs/interface.md#the-hud) describes. Its images are in `assets/hud/health_bar/`, and are pixel art, so it is in an undithered layer (`083 §3.5`).

The scene is made of three parts that an artist lays out in the editor, for 4 units of health. The frame is a `TextureProgressBar` that draws only its under texture, because its nine-patch stretch keeps the frame's edges and corners intact at any width. The unlit segments and the lit segments are two `TextureRect`s, one over the other, which tile their textures. A segment's texture is one segment wide, including the gap to the next segment, so a segment's width is its texture's width. To change the look while keeping segments, an artist replaces the textures, sets the frame's stretch margins, and moves the edges of the three parts.

`SetHealth` sets the width of the unlit segments from the maximum and that of the lit segments from the health. It makes the frame as much wider than the segments as it is in the scene, so the bar grows to the right, and is anchored by its top-left corner. Under continuous damage, the bar makes the lit segments narrower by one segment for each source, for every other 62 milliseconds of real time, so the rightmost lit segments flicker together at 8 times a second (`083 §3.6`).

## `HudLayer`

The scene's elements are in `HudLayer`s, which are canvas layers. A layer's `Dithered` setting decides whether the colour pass recolours its elements, and dithers them when dither is on. A dithered layer has the `World` role, so it is drawn with the world's image, below the colour pass. An undithered layer has the `Interface` role, so it is drawn above the colour pass. 3D elements belong in a dithered layer, and 2D elements, such as pixel art and text, in an undithered one (`079 §1.1`).

The artist anchors each element to its layer, so it is placed relative to the game's viewport, whatever the viewport's size. The project's viewport size is 320x240, so the editor shows the layer at the game's resolution, the size of the viewport at low resolution. At full resolution, the viewport has the window's size, so the layout can be tested at other sizes (`079 §1.4`).

A 3D element is a `SubViewportContainer`, whose `SubViewport` has its own 3D world and a transparent background (`079 §1.2`). The `SubViewport`'s only child is an instance of the element's own scene, which contains its camera, its light and its model. The editor's 3D view doesn't draw a `SubViewport`'s own 3D world, so the artist edits the element in its own scene, where the camera's preview shows what the HUD draws (`079 §1.5`). The animations in the HUD's scene reach into that instance, for example to turn the cassette. The container's size is the size of the image in the game's pixels.
