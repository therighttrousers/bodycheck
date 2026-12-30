# `game/bodycheck/look/`

Relevant decision records:
- [003: Rendering pipeline for the Star Fox SNES look](../../../docs/decision-records/003-snes-3d-look.md)
- [004: Rings around lights in the colour pass](../../../docs/decision-records/004-quantisation-artifacts.md)
- [038: Vertices on a grid, for the jitter of mid-1990s 3D](../../../docs/decision-records/038-vertex-grid.md)
- [083: Showing damage and health](../../../docs/decision-records/083-showing-damage-and-health.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)
- [103: The time that shaders use](../../../docs/decision-records/103-shader-time.md)
- [116: Warping space when an ability teleports](../../../docs/decision-records/116-warping-space.md)

## What it is

This directory is for the rendering aspects of the game's unique look. It also contains the tools for manually evaluating the look.

- `GameView` is the view that every top-level scene shows itself in. It draws a viewport at the game's resolution, scaled up to the window, with a `ColorPass` and a `MonitorSignal` (`098 §1.2`).
- `ColorPass` quantizes color output to a small palette.
- `mode_x.gdshader` is the shader of `ColorPass`.
- `Palette` is the palette, which `ColorPass` reads.
- `MonitorSignal` simulates the signal from the VGA card to the monitor, and plays a `SignalFault` on it, such as a loose cable makes, or shows a sustained fault for continuous damage. A caller can await a fault on a tick, to start what follows the fault once it stops playing. `signal_fault.gdshader` is its shader, and a `SignalState` sets the shader's uniforms.
- `SpaceWarp` warps the image of the 3D world with the waves of each `SpacePluck` that it receives. `space_warp.gdshader` is its shader. The top-level scene adds one to each world, so the waves end with the world.
- `AnimationStepper` steps animations.
- `ShaderClock` advances the time that the world's animated shaders use, which they read through `game_time.gdshaderinc`.
- `nearest_textures_import.gd` is a post-import script that gives models nearest filtering.
- `LookSwitches` is for judging the look by eye.

The pipeline, the palette and the tools are covered in [rendering.md](../../../docs/designs/rendering.md).

## What it is not for

- Where the camera is.
- What is drawn over the image for the player.
- What is drawn over the image for debugging.
