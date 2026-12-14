# `game/bodycheck/look/`

Relevant decision records:
- [003: Rendering pipeline for the Star Fox SNES look](../../../docs/decision-records/003-snes-3d-look.md)
- [004: Rings around lights in the colour pass](../../../docs/decision-records/004-quantisation-artifacts.md)
- [038: Vertices on a grid, for the jitter of mid-1990s 3D](../../../docs/decision-records/038-vertex-grid.md)
- [083: Showing damage and health](../../../docs/decision-records/083-showing-damage-and-health.md)

## What it is

This directory is for the rendering aspects of the game's unique look. It also contains the tools for manually evaluating the look.

- `LowResViewportContainer` is the low-resolution view, of the world in play and of the title screen.
- `ColorPass` quantizes color output to a small palette.
- `mode_x.gdshader` is the shader of `ColorPass`.
- `Palette` is the palette, which `ColorPass` reads.
- `MonitorSignal` simulates the signal from the VGA card to the monitor, and plays a `SignalFault` on it, such as a loose cable makes, or shows a sustained fault for continuous damage. A caller can await a fault on a tick, to start what follows the fault once it stops playing. `signal_fault.gdshader` is its shader, and a `SignalState` sets the shader's uniforms.
- `AnimationStepper` steps animations.
- `nearest_textures_import.gd` is a post-import script that gives models nearest filtering.
- `LookSwitches` and `LookProps` are for judging the look by eye.

The pipeline, the palette and the tools are covered in [rendering.md](../../../docs/designs/rendering.md).

## What it is not for

- Where the camera is.
- What is drawn over the image for the player.
- What is drawn over the image for debugging.
