# `game/bodycheck/camera/`

Relevant decision records:
- [010: Camera framing](../../../docs/decision-records/010-camera-framing.md)
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [014: Less disruptive looking](../../../docs/decision-records/014-less-disruptive-looking.md)
- [020: Drawing rooms](../../../docs/decision-records/020-drawing-rooms.md)
- [030: Gameplay speed](../../../docs/decision-records/030-gameplay-speed.md)
- [039: Pausing for the menu and the map](../../../docs/decision-records/039-modes-kept-across-pauses.md)
- [042: The camera clamped by tiles](../../../docs/decision-records/042-camera-clamped-by-tiles.md)
- [058: A map of where the camera may be](../../../docs/decision-records/058-camera-map.md)
- [059: The camera's lead](../../../docs/decision-records/059-camera-lead.md)
- [060: The camera's height through a jump](../../../docs/decision-records/060-camera-height-through-a-jump.md)
- [068: What the map draws, and how it looks](../../../docs/decision-records/068-map-rendering.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)
- [112: Looking with the other stick](../../../docs/decision-records/112-looking-with-the-other-stick.md)

## What it is

This directory contains the camera. `CameraRig` moves the camera. `CameraFraming` frames the player by choosing the centre of the view. `CameraMap` records where that centre may be. How the camera frames is described in [rendering.md](../../../docs/designs/rendering.md#scale).

## What it is not for

Making the image from what the camera sees is a rendering job, not a camera job. Drawing the camera map for debugging belongs to the debugging role.

## The rig

`CameraRig` is a `Node3D` that contains a `Camera3D`, which is the camera itself. The `Camera3D` has a Phantom Camera host, which moves the `Camera3D` to the phantom camera with the highest priority. The rig has two phantom cameras, one for the player and one for the map. Phantom Camera's nodes are GDScript classes. C# uses them through the wrappers that Phantom Camera ships. The wrappers cannot create the nodes, so the rig creates each node from its script.

The player's phantom camera follows a target node with no damping of its own. The rig moves that target every frame. The rig processes while the tree is paused, so that the camera can move.

## Framing the player

Each frame, the rig gives `CameraFraming` the wanted framing, the size of the view and the frame's game time. `CameraFraming` is built from the world when the rig starts following that world. The rig reports the wanted framing, the goal and the centre of the view to telemetry.

The target moves as a critically damped spring toward the point of `CameraMap` nearest the wanted framing, which is above the anchor, ahead of the player in the way last pressed, and up or down with the look (`010 §1.3`, `§2.1`, `042 §5.3`, `058 §7`). The spring runs on game time, so the camera lags a moving player by the same distance at any speed. Its smoothing times are features, so a configuration can tune them (`030 §4.4`, `058 §7.2`).

## Looking

The player can look only while the game is playing, and not while it is paused or in a cutscene. The player can also look only while the input's `IsLooking` is true. The rig reads the look from `Input` on the player's controller, which is the input that the controller acts on.

Two axes look: `YAxis`, which also controls the player, and `LookYAxis`, which only looks. `YAxis` looks only after it has been held for a delay, and `LookYAxis` looks at once. `StepLook` accumulates how long each has been looking, resets that time when its look stops, and eases each look in from its own time. It adds the two looks, so opposite looks cancel out, and the view never jumps from one axis's look to the other's (`014`, `112 §2.1`, `060 §1`).

Looking up or down is driven by the player's hands, so its delay and its pan run on real time (`030 §3.1`).

## The lead

The rig keeps the lead itself, as a separate spring. The lead is driven by the horizontal input in the player controller's `Input`: the player's input while playing, and the controller's `ScriptedInput` in a cutscene (`059 §1.3`).

The rig reads that input for the lead only while playing and in a cutscene. In other modes the lead stays where it is, because the input then either does nothing or aims a phase (`059 §1.6`).

The lead's spring runs on game time, like the framing's spring. The lead's distance, its smoothing times and the delay before it goes back to zero are features.

## The anchor and the offsets

The rig keeps an anchor, which is the height that the view is lifted from. The anchor is worked out from the player's height and whether the player is on the ground (`060 §2`). The rig updates the anchor in every mode, because the anchor follows the world and not input.

The wanted framing has three offsets: the look, the lead and the anchor. Each offset is stepped by its own method, and `MoveTarget` only combines them (`060 §2.7`).

The look eases the wanted height from the lifted height, which is the anchor plus `CameraLift`, toward the player's height plus the look's offset (`060 §2.7`).

## The world as the map

(Neil.) While the map is open, the map's phantom camera takes priority, even if the menu is over the map (`111 §2.1`). It sits over the middle of the world, far enough back that the whole world fits in the view. The host tweens the camera to the map view and back. The tween takes 0.25 real seconds at any gameplay speed. The host's tween runs on game time, so the rig multiplies the tween's duration by the gameplay speed (`030 §3.1`).

The rig tells `GameModeManager` when the player's camera has taken over again. That notice ends the map's mode (`039 §1.1`).

If the menu opens during a move to or from the map, the rig disables Phantom Camera's host and stops changing `MapAmount` until the menu closes. So the camera, and whatever fades with the zoom, stay where they are and then go on (`111 §2.3`). The rig doesn't disable the host when it isn't tweening, so that the view still follows a change of the viewport's size, which the player can make in the menu.

The map is the world itself, drawn as [rendering.md](../../../docs/designs/rendering.md#the-map) describes (`068`). While the map camera has priority or is part of an unfinished tween, the rig sets the `Camera3D`'s cull mask to the render layers that the map draws (`068 §2.1`). The play camera's mask leaves out `MapOnly`, which holds what only the map draws.

The map camera is centred on a whole tile coordinate, where four tiles meet, so that at the greatest zoom-out the centre of each tile falls on a pixel (see the comment in `MoveMapCamera`).

`ViewCentre` is the centre of the play view, which stays with the player's framing while the camera shows the map. `PlayView` is the area that the play view shows at the plane of the tiles' front faces, centred on `ViewCentre`. `MapAmount` is how far the view is into the map, from 0 to 1. It moves at a steady rate in real time, over the same time as the tween. Whatever fades with the zoom reads it.

## Open questions

The rest of the world as the map (Neil) is still open. The map currently pauses the tree, zooms out and draws only the front tiles. It shrouds the rooms the player has not visited, as [rendering.md](../../../docs/designs/rendering.md#the-map-shroud) describes.

Rooms already draw their own tiles (`020 §2.1`). So the remaining work on explored rooms would be to reveal them, perhaps with a cheaper look for each room. Because the map would show explored rooms, a room's look must stay loaded, so caching could unload only its entities and colliders (`013`, Context).

The zoom's tween is linear in distance, so a linear tween does most of the visible zooming early. An exponential transition may feel more even at the sizes of a whole game, which are 16x16 to 32x32 rooms.

Phantom Camera's lookahead and its newer framed-follow features are described only for its 2D camera. Whether those features work in 3D is unverified. Phantom Camera's limits exist only in 2D, so `CameraRig` moves the target instead of using limits (`010 §2.1`).
