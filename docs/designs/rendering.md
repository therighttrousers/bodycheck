# Rendering

Relevant decision records:
- [000: Initial design](../decision-records/000-initial-design.md)
- [003: Rendering pipeline for the Star Fox SNES look](../decision-records/003-snes-3d-look.md)
- [004: Rings around lights in the colour pass](../decision-records/004-quantisation-artifacts.md)
- [008: Telemetry, and a debug overlay drawn at the window's resolution](../decision-records/008-telemetry-and-overlay.md)
- [009: The first level loader](../decision-records/009-level-loader.md)
- [010: Camera framing](../decision-records/010-camera-framing.md)
- [011: Stitching LDtk levels into one world](../decision-records/011-stitched-levels.md)
- [012: Subsystems in `BodyCheck.Core`](../decision-records/012-core-subsystems.md)
- [014: Less disruptive looking](../decision-records/014-less-disruptive-looking.md)
- [015: The phase ability](../decision-records/015-phase.md)
- [024: Playtesting feedback](../decision-records/024-playtesting-feedback.md)
- [038: Vertices on a grid, for the jitter of mid-1990s 3D](../decision-records/038-vertex-grid.md)
- [039: Pausing for the menu and the map](../decision-records/039-modes-kept-across-pauses.md)
- [044: Dialogue](../decision-records/044-dialogue.md)
- [050: The cutscene mode](../decision-records/050-cutscene-mode.md)
- [040: No vertex snap](../decision-records/040-no-vertex-snap.md)
- [042: The camera clamped by tiles](../decision-records/042-camera-clamped-by-tiles.md)
- [052: The talking door](../decision-records/052-talking-door.md)
- [058: A map of where the camera may be](../decision-records/058-camera-map.md)
- [059: The camera's lead](../decision-records/059-camera-lead.md)
- [060: The camera's height through a jump](../decision-records/060-camera-height-through-a-jump.md)
- [061: Environments per room](../decision-records/061-room-environments.md)
- [062: Background layers](../decision-records/062-background-layers.md)
- [068: What the map draws, and how it looks](../decision-records/068-map-rendering.md)
- [069: The map shroud](../decision-records/069-map-shroud.md)
- [073: The pause menu](../decision-records/073-pause-menu.md)
- [074: The interface's text, and translating it](../decision-records/074-interface-text-and-translation.md)
- [075: The title screen](../decision-records/075-title-screen.md)
- [079: The HUD](../decision-records/079-hud.md)
- [081: Faces on doors](../decision-records/081-door-faces.md)
- [083: Showing damage and health](../decision-records/083-showing-damage-and-health.md)
- [087: Save slots, user state, and menus for an artist](../decision-records/087-save-slots-user-state-and-menus.md)
- [088: The interact prompt's button and text](../decision-records/088-interact-prompt.md)
- [092: Deleting saves, and confirming it](../decision-records/092-deleting-saves.md)
- [095: Drop-down lists in low resolution](../decision-records/095-low-resolution-drop-downs.md)
- [097: Tables in resources](../decision-records/097-tables-in-resources.md)
- [101: A second strip to play in](../decision-records/101-two-strips.md)
- [103: The time that shaders use](../decision-records/103-shader-time.md)
- [104: Trying the look without dither](../decision-records/104-trying-without-dither.md)
- [112: Looking with the other stick](../decision-records/112-looking-with-the-other-stick.md)
- [116: Warping space when an ability teleports](../decision-records/116-warping-space.md)

The image is Mode X with modern lighting. It is 320x240, like a VGA card of the mid-1990s. The image is drawn with shadows, ambient occlusion, reflections and bloom. Its references are Mode X for the image, and Star Fox, Quake and Descent for geometry. (`003`)

## Environments

Every room has an environment, which means its lighting and its sky. The room's LDtk level names the environment. (`061 §2.2`) Each environment is a scene in `game/assets/environments/`, built and tuned in the editor. The table `environment_scenes.tres` in the same directory maps each environment to its scene. (`097 §1.1`) The scene has a `WorldEnvironment` node named `WorldEnvironment`, and a `Node3D` named `Lighting`, which contains the environment's lights. (`061 §1.1`) The scene's background is either a `ProceduralSkyMaterial` or a colour. Anything more elaborate belongs in the environment's backdrop. (`061 §1.3`) The game itself turns on the post effects of [the pipeline](#pipeline), so environments don't. (`061 §1.2`)

Where rooms with different environments meet, the game blends the environments across a band on their shared edge, according to the position of the play view's centre, which stays put while the camera shows the map. In the blend, lights fade by energy, environment settings are mixed, and backdrops fade by transparency. ([`game/bodycheck/environments/`](../../game/bodycheck/environments/architecture.md), `062 §2.4`)

An environment scene may contain a backdrop, a `Node3D` named `Backdrop`. Its layers are flat pictures placed at various depths behind the tiles, for example distant mountains and clouds. (`062 §1.1`, `§2.1`) The game moves `Backdrop` to the centre of the bounding box of the rooms that have the environment, so the scene's origin represents the middle of those rooms, so that layers stay put when rooms of other environments are added or moved. (`062 §2.13`)

Each layer is a `BackdropLayer`. A layer is a quad that uses the mesh's own UVs and an unshaded material with alpha. It is placed and sized (scaled if necessary) so that it shows one copy of its picture where that copy belongs. Each layer states whether its picture repeats horizontally, vertically, both ways or neither. For example, a horizon such as mountains repeats only horizontally, and a single cloud repeats neither way. Unless the layer says otherwise, its picture repeats on both axes. (`062 §2.11`, `§2.12`, `§2.15`)

In game, along each repeating axis, the quad is stretched to cover the view at its depth and moves along with the camera. Its UVs are set so that the picture, repeated, stays where it was authored. Along a non-repeating axis, the quad stays as authored, with its UVs inset by half a texel at each edge. The inset is needed because the texture repeats, so a pixel on the quad's edge would otherwise show the opposite edge of the picture. (`062 §2.11`, `§2.12`, `§2.15`)

The picture stays fixed in the world, so parallax comes from the camera's perspective. A layer `b` tiles behind the front faces of the tiles moves at this fraction of the tiles' speed: `16.1 / (16.1 + b)`. With a perspective camera, Godot orders transparent objects by straight-line distance from the camera, which would sort a near layer that is far above or below the view behind a deeper layer. So each layer offsets its sort value to its depth along the view, and layers are ordered by depth. (`062 §2.7`, `§2.8`)

An environment scene may also contain decorations: a node named `Decorations` of type `RoomDecorations`. That node lists decorators. Each decorator adds something to every room of the environment. What a decorator adds is generated procedurally from the room, with settings that are tuned in the editor. The decorators are `Tiles`, `BackWall`, `GrassBlades` and `Fireflies`. (`062 §3.4`)

Every environment must draw its rooms' back tiles, which `Tiles` does. A body in the background strip, such as a sleeping robot, stands on them. (`100 §2.5`)

`BackWall` is a wall behind the tiles that has holes in it. It is drawn with the ground's mesh, which is darkened while the player is in the foreground (`101 §3.5`). Each of its tiles gets a random depth and a random quarter-turn rotation. The wall covers whatever any of its growths covers. Each growth is a `BackWallGrowth`. A growth begins as the room's tiles of a single kind, `Ground` by default. It then grows a few times: each of its tiles spreads by chance into each empty neighbour that lies in one of the growth's directions. So the growth is densest close to the starting tiles, and it doesn't go behind tiles of other kinds, such as grass. A growth's directions are flags (up, left, down, right), so a wall can grow farther in some directions than in others. (`062 §3.1`, `§3.5`, `§3.9`)

Every environment has a `BackWall` with two growths, which have the same settings: one spreads from `Ground` and the other from `Obsidian`, so that the wall fills in behind obsidian as it does behind ground. By default, a growth goes in all directions, 3 times, with a chance of 0.4. The `Default`, `Testing` and `DarkCave` environments use the default. (`062 §3.8`) The outside's growths go only up and down, with a chance of 1, so that most of the crossfade into the dark cave takes place while the player can't see the sky. The `OutsideToDarkCave` environment, used by the room between the outside and the dark cave, has the outside's growths. (`062 §3.10`)

`GrassBlades` grows blades of grass, about a third of a tile tall on average, on top of the `Grass` tiles in both strips, wherever the tile above in the same strip is empty. The blades cover the whole depth of a tile, so a body in the strip stands among them. They sway gently, and gusts of wind travel over them. The grass is a cold-weather one: a muted blue-green, which contrasts with the player's model, with some blades drier and yellower. The shader's default colours are less blue, and would contrast with a blue-white player. The grass's colours and its wind are settings of the material in `game/assets/tiles/grass/grass_blade.tres`, and its density and the size of its blades are settings of the decorator. The grass is darkened and cut away with the tiles that it grows on. It casts no shadows, and the map doesn't draw it. Only the outside's decorations have it.

`Fireflies` fills the air above the same `Grass` tiles with fireflies, in both strips. They drift, blink, and fade out to reappear elsewhere. They are the particles of one `GPUParticles3D` for each room, so they stop while the game is paused. How they look and move is set in the scene `game/assets/environments/fireflies/fireflies.tscn`, which previews them in the editor. How many there are, and how high they appear, are settings of the decorator. A firefly is about two pixels wide and glows, but it doesn't light what is around it. Fireflies aren't darkened or cut away with the tiles, they can fly through things, and the map doesn't draw them. Only the outside's decorations have them.

Environments that share decorations instance the same scene as their `Decorations`, so that a change to the decorations applies to all of them. `Default`, `Testing` and `DarkCave` instance `cave_decorations.tscn`, and `Outside` instances `outside_decorations.tscn`. `OutsideToDarkCave` inherits `DarkCave`'s scene, and replaces its decorators with the outside's.

A decorator's result depends only on the room and the decorator's settings. Its random numbers are seeded from the room's name and positions within the room, so a room is decorated the same way on every run, wherever the room is in the world. (`062 §3.6`)

See [`game/`](../../game/architecture.md).

## The map

The map is the world itself, seen from far enough back to fit it all. It draws only the front tiles of each room, and the debug drawings. (`068 §1.1`)

What the map draws is chosen by render layer, which the game's `RenderLayer` names. As with physics layers, the project settings give the layers the same names, and a test checks that they agree. There are four layers: `Default`, which is Godot's own default, `InMap`, `FrontTiles` and `MapOnly`. The play camera draws every layer but `MapOnly`, and the map draws every layer but `Default`, so a new thing in the world stays out of the map unless it is put on another layer. On `FrontTiles` are the front tiles, so that the player's light can exclude them from its shadows (`101 §3.2`). On `InMap` are the map markers, the lights and backdrops of every environment, and the debug drawings. On `MapOnly` is the shroud. Code assigns the layer, so artists don't have to. A light that the camera leaves out doesn't light what the camera draws, so the player's light doesn't show in the map. The camera switches to the map's layers as the zoom out starts, and back when the zoom in ends. (`068 §2`)

The map has an environment of its own, `assets/environments/map.tscn`, with the same parts as a room's. It has an even light, and a backdrop that is one dark off-grey wall close behind the front tiles. It isn't the shroud's colour, so that the shroud reads against it. The environment fades in as the camera zooms out and fades out as it zooms back, the same way environments blend at the edges of rooms. (`068 §1.2`, `§1.3`)

## The map shroud

The map hides the rooms that the player hasn't visited. A shroud, which is one black sheet over the whole world, is drawn in front of everything else on the map. The sheet is clear over every visited room. (`069 §1.1`) Lights have no part in it, so a room with no lights, such as one outdoors, is shrouded as well.

The sheet is larger than the world, and is opaque past the world's edge, so that during the zoom out, when the view is larger than the world along one axis, the sky and backdrops of the rooms don't show beyond it. Over the world, it is one texel for each tile, but the texture it draws is the image shrunk to two thirds of its size with a cubic kernel. The sheet's linear filtering stretches it back, which blurs the edge of a clear room across about 1.5 tiles, whatever the size of the world. Before blurring, a texel is either black or clear. It is on the `MapOnly` layer, so the play camera never draws it. It is fully opaque from the first frame of the zoom, except inside the area that the play view shows at the plane of the tiles' front faces. There the player has already seen what the sheet covers, so the sheet only dims it, up to half opacity, as the zoom proceeds, and undims it on the way back. The edge of the area is soft, over two tiles. The play view never disappears altogether, and the dimming shows that what is unshrouded there is provisional: it isn't a visit. Elsewhere the sheet never fades, because a fade there would show parts of unvisited rooms to a player who opens and closes the map repeatedly. (`069 §1.5`) For the same reason it isn't part of the map's environment, which fades everything with the zoom.

A room is visited when the player's centre first enters it. The game's state records the visited rooms by name, and the shroud is clear over each of them from the start of the next game. (`069 §1.2`, `§1.3`) A room is clear at once, with no transition. A secret area is a room of its own, because a visit clears the whole of its room, including what the camera boundary walls off. (`069 §1.4`)

## Pipeline

1. **Low resolution:** `GameView` draws the game into its own viewport of 320x240. (`003 §1.1`, `§2.1`) The title screen draws its art and menu in one too, so the resolution doesn't change when a game starts. (`075 §1.1`) Its colour pass recolours the art but not the menu. (`075 §2.3`) The window's own viewport has the window's size. So anything drawn there, outside the game's viewport, is at full resolution and skips the colour pass, such as the debug overlay. (`008 §2.3`)
2. **Lighting:** The effects are shadows, ambient occlusion, screen-space reflections, screen-space indirect lighting and glow (Godot's name for bloom). All of them except the indirect lighting were chosen by eye at the target resolution. (`003 §4.2`, `061 §1.2`) The lights and sky come from each room's environment (see [Environments](#environments)). No anti-aliasing is used. (`038 §1.3`)
3. **Space warp:** `SpaceWarp` bends the image of the 3D world where an ability has plucked space (see [Warping space](#warping-space)). It changes none of the items below, which are drawn after it. (`116 §1.3`)
4. **Colour pass:** `ColorPass` covers the screen with a rectangle. The rectangle's shader, `game/bodycheck/look/mode_x.gdshader`, reads what is behind it. It writes every pixel back as a palette colour. It can also dither, but dither is off by default, as a trial. (`003 §3.3`, `004 §2.10`, `104 §1.1`)
5. **Scaling:** `GameView` scales the image up to the window by the largest integer factor that fits. It samples with nearest-neighbour filtering. The rest of the window is filled with black bars. The window's starting size is 1280x960, a factor of 4. It comes from the window size overrides in the project's settings. The project's viewport size is 320x240, the game's resolution, so the editor lays out the interface and the HUD at the size they have in play. The stretch mode is disabled, so the viewport size has no other effect. (`079 §1.4`)
6. **Monitor signal:** `MonitorSignal` sets the material of `GameView` to `signal_fault.gdshader`, which simulates the signal between the VGA card and the monitor as the container draws its viewport. With a clean signal, it changes nothing. During a `SignalFault`, it shows faults such as a loose VGA cable makes: a dropped colour pin, lost vertical or horizontal hold, jitter, and a reflection in the cable. It applies to everything in the game's viewport, the interface included, at the window's resolution, and its colours aren't limited to the palette, because it simulates the hardware that the game runs on (`083 §2.4`). A fault plays in real time (`083 §2.5`). A dropped pin never flickers, because flicker over the whole screen is what most affects photosensitive players (`083 §2.6`). A dropped pin means a respawn, so a fault for damage drops none (`083 §2.10`). A fault can latch: it shows its last state until the next fault plays, which drops the same pins, so that the failure at death can stay on the screen while the player moves, and the recovery can continue it (`083 §2.11`). `Play` shows `SignalFault.Damage` when the world raises `PlayerDamaged`, and `SignalFault.HazardRespawn` when it raises `PlayerHazardRespawned`. Spikes raise both, damage first, so the hazard respawn's fault replaces the damage's. When the world raises `PlayerDied`, `Play` plays `SignalFault.Death`, and rebuilds the world once that fault has latched on its line. Whenever `Play` builds a world at a save point, as on loading a saved game, or builds one while a fault is latched, as after a death, it plays `SignalFault.Recovery`. The recovery hides the first frames of a new world, which are janky, and continues the death's fault with the same pins (`083 §5.5`). The title screen plays `SignalFault.Recovery` when it starts. It plays `SignalFault.Death` when the player chooses a save slot, and switches to the play scene once it has latched, without a recovery for a new game (`083 §5.7`). Quitting, from the title screen or the play scene, and returning to the title screen also play `SignalFault.Death` first. Opening and closing a submenu plays the faults that `MenuStyle` names, "damage" and "hazard respawn", but opening and closing the pause menu plays none (`087 §4.5`). The chosen faults are "hazard respawn" for a hazard respawn, "death" then "recovery" for death, "recovery" for loading a saved game, and "damage" for damage that doesn't move the player (`083 §2.12` to `§2.14`). Continuous damage, such as a beam, shows a sustained fault, whose strength the game sets on every tick through `MonitorSignal.SustainedStrength`. A rise shows at once, and a fall shows over at most a quarter of a second, so the fault dies away when the damage stops. At a strength of 0.25, its jitter and colour separation match "damage". As the strength rises, it jitters more, and short streaks of interference fade in. `SignalFault.SustainedStrengthAfter` makes the strength grow from 0.25 to 0.5 over the time that a robot's laser fires. Stronger faults are too severe. A fault that is playing or latched is shown in place of the sustained fault (`083 §2.16`). `Play` sets the strength from the time that the player has been under continuous damage without a break, such as under a robot's laser. Losing a unit of health to continuous damage plays no fault, because the sustained fault already shows it (`083 §2.17`).

Besides the world, the game's viewport draws the items below, and they are scaled together with it. All of these items except the letterbox and the pause menu are placeholders. The pause menu works, but isn't decorated yet (`073`). (`039 §2.1`, `§2.3`) Each canvas layer sets its layer from its role, which `CanvasRole` names: a post-process of the 3D world alone, such as the space warp, then the world's image, then a post-process such as the colour pass, then the interface, then a modal overlay such as a confirmation, then debugging, from bottom to top (`092 §3.1`). So the interface draws above the colour pass in any viewport that has one, and in a viewport without one it draws unchanged.

- `PhaseAimMarker`, which shows the aim of a phase, is drawn above the world and below the colour pass, so it is recoloured along with the game's image. Its line sizes are given in pixels at 320x240.
- `Letterbox` is black bars along the top and bottom that signal that the player's control has been taken away. It is a canvas layer below the colour pass, so the bars belong to the game's image, sit under every overlay, and receive the palette's darkest colour. Each bar is 24 pixels high at 320x240. The bars slide in and out in whole-pixel steps over a quarter of a second of real time. They appear in a cutscene whose holds request them, for instance the cutscene of a script that drives the player. They don't appear in a dialogue's cutscene. (`051 §3.6`)
- The HUD ([interface.md](interface.md#the-hud)) is a scene with a canvas layer for each role that its elements need. Its 3D elements are in a layer with the world's role, below the colour pass, so they are recoloured with the game's image. Its 2D elements belong in a layer with the interface's role, above the colour pass, so that dither, when it is on, doesn't change their colours. So far it has only 3D elements. Each 3D element is drawn in a `SubViewportContainer` that is anchored like any control. Its `SubViewport` has its own 3D world, camera and light, and a transparent background, so the element is drawn at the game's pixel size, is lit apart from the rooms, can't be hidden by the world, and isn't moved by the map's zoom. (`079 §1.1`, `§1.2`)
- `InteractPrompt`, which shows that the player can interact ([interface.md](interface.md#the-interact-prompt)), is a canvas layer above the colour pass, so dither, when it is on, doesn't change the colours of its icon. It is placed at whole pixels at 320x240. (`088 §3.1`)
- `PauseMenu`, the menu, is a canvas layer above the colour pass, so it isn't recoloured. The menu is also above the aim marker. It is laid out at the viewport's size and centred, so when low resolution is off it is small but remains centred. It uses the menus' theme, with the pixel font Fusion Pixel at 12 pixels, without antialiasing, as all of the interface except dialogue does. ([`game/bodycheck/menus/`](../../game/bodycheck/menus/architecture.md), [interface.md](interface.md#text))
- `DialogueBox`, the text box, is a canvas layer above the colour pass, along the viewport's bottom edge. It uses a pixel font at 10 pixels without antialiasing, and its layout comes from the font's metrics. (see [dialogue.md](dialogue.md#the-text-box))

`GameView` processes always, so that it forwards input to the game's viewport during a pause. The viewport itself is paused when the game is paused, and so is everything in it that inherits its process mode. Anything that has to run during a pause, such as the camera, declares that itself. ([`game/bodycheck/modes/`](../../game/bodycheck/modes/architecture.md#the-modes)) The container can't take the focus, so that a click beside a menu's controls doesn't take it from them.

The input to the colour pass is tone-mapped sRGB, and its output goes to the screen with no further conversion. This is true as long as the project's HDR 2D setting is off, the default. (`003 §3.3`)

## Scale

At 320x240, the face of a tile is 16x16 pixels, so one screen is 20x15 tiles. An LDtk level can be any size that is a whole number of tiles. (`024 §4.1`) The 16 is contained in `Constants.TilePixels`. (`009 §5.1`) The camera's distance is the one at which a tile's front face measures 16 pixels, regardless of room size. At the window's native resolution, available through a switch, the view is still 15 tiles tall, so the framing is the same. (`009 §5.2`)

**Camera following and lift:** The camera follows the player with some lag. The view is centred 3 tiles above the player, which places the player 70% of the way down the screen. This is the feature `CameraLift`. (`010 §1`)

**The anchor through a jump:** The 3 tiles are measured from an anchor, which keeps the view's height steady through a jump. While the player is airborne, the anchor stays put as long as the player is not below it and not more than 6 tiles (twice the lift) above it. When the player leaves that range, the anchor is pushed along. A jump is at most 4.5 tiles high, so jumping doesn't move the view. When the player falls below the anchor, the view follows at once, to show where the player will land. On a higher rise, for example on a platform going up, the view follows, keeping the player as far above the view's centre as the lift puts the player below it at rest. After such a rise, the view stays high until the player falls back down to the anchor. Both edges of the range are smooth, so the hold is never cancelled. On the ground, the anchor is the height where the player stands, so stepping down moves it immediately. Landing higher raises the anchor by exponential smoothing, so the view pans. The time constant of that smoothing is 0.25 game seconds, the feature `CameraLandTime`. (`060 §2`)

**Looking up and down:** The player looks with the inputs for up and down that are used for movement, or with the analog stick that doesn't move them. They look only while there is no other input: no moving, no jumping and no phase held. (`010 §1.3`, `014 §1.1`, `015 §5.15`, `112 §1.4`) The movement inputs also control the player, so they look only after a delay of 0.5 seconds. The look stick looks at once. The view then eases over 1 second to a position where the player's centre is 5.625 tiles from the view's centre, on the 1/8 or 7/8 line. A fractional push of a stick gives a fractional look. If the player looks with both kinds of input, the two looks add up, so opposite looks cancel out. (`112 §2`) When any other input begins, the view returns at once, as quickly as the damping permits. (`014 §1.2`, `§1.3`) The look is measured from the player rather than from the 3-tile lift, so for now looking up does little.

**The lead:** The view also leads the player horizontally, according to the horizontal input that the player's controller acts on: the user's input during play, and a script's during a cutscene. (`059 §1.3`) While there is input, the wanted framing moves toward a point 2.5 tiles ahead of the player in the pressed direction. The target is 2.5 tiles however far the input is pushed. That distance roughly compensates for the camera's lag behind a player running at full speed. The lead moves as a critically damped spring with a smoothing time of 0.5 game seconds, so a tap shifts it only slightly. Pressing against a wall also produces a lead. When input stops, the lead settles in place and stays there, so stopping doesn't drag the view back. After 3 game seconds with no input, the lead returns to 0 with a smoothing time of 1 game second. In other modes the lead doesn't change. (`059 §1.4`-`§1.8`) The lead and the look are separate offsets, because a look moves the view after a delay and returns immediately, while the lead moves immediately and returns after a delay. (`059 §1.4`-`§1.8`) The lead's features are `CameraLead`, `CameraLeadTime`, `CameraLeadReturnDelay` and `CameraLeadReturnTime`.

**The camera boundary and the map:** The view keeps the camera boundary out of sight, measured at the front faces of the tiles. The boundary consists of the tiles painted in a level's `CameraBoundary` layer, plus everything outside the rooms. The view may show a 1-tile margin of boundary at each edge, so that the face of a painted wall shows, since designers paint the boundary on the wall's own tiles. (`042 §5.3`)

At world load, `CameraMap` works out where the view's centre is allowed to be. Allowed places are those where the view shows no more boundary than the margin. In a space narrower or lower than the view, the allowed place is a line down the space's middle, where boundary shows equally on both sides. The map is made by thinning the non-boundary space, scaled by 3 horizontally and 4 vertically so that it thins in the view's aspect ratio. For now only 4:3 is supported. Thinning preserves all connections, so any gap at all in a painted band connects the spaces on its two sides, as though the player could see through it. Designers should paint a band solid wherever the player shouldn't see through. (`058 §1`, `§4`) The ends of a line come no closer to the ends of their space than half the view's size minus the margin, the same as in a space wider than the view. A space smaller than the view keeps only its middle point. Lines that run into dead ends shorter than that distance are removed. (`058 §8`)

**Framing each frame:** On every frame, `CameraFraming` picks a goal: the map point closest to the wanted framing. The goal jumps when the wanted framing crosses a gap in the map or goes round a corner of it. The view's centre moves toward the goal like a critically damped spring, which may carry it off the map for a while. While following, the spring's smoothing time is 0.15 game seconds. After a jump, the smoothing time is long enough that the pan's top speed is 5 tiles per game second, and then it shortens, so the pan speeds up toward its end. The features for these are `CameraMinSmoothTime` and `CameraPanSpeed`. (`042 §6.4`, `058 §7`)

When a jump would cross the camera boundary, the goal is instead the point nearest the wanted framing among those that can be seen from the old goal, so the view doesn't pan from one space into another through a band. In open space, the goal equals the wanted framing, so the lift behaves as intended. Looking up or down moves the wanted framing, and the spring brings the view back smoothly once the look ends. (`042 §6.4`, `058 §7`)

The whole player is always in view, with the player's centre at least 1 tile inside the view's edges. This rule takes priority over the map. When a world starts, the view's centre is put straight on the goal. (`042 §6.4`, `058 §7`) F1 draws the map, the wanted framing, the view's centre and the goal. See [`game/bodycheck/debugging/`](../../game/bodycheck/debugging/architecture.md#the-tools).

## Textures

Vertices are not snapped to whole pixels. Snapping was tried and then removed, because at 320x240 it was barely noticeable, and it required replacing every material at runtime with a shader that reimplemented it. (`038 §1.1`, `§1.2`, `040 §1.1`)

A post-import script, `nearest_textures_import.gd`, gives imported models nearest filtering, because smoothed textures needed hardware that games with this look didn't have. The script is the default for new models, set in `project.godot`. It affects only materials embedded in a model. A material saved in its own file must set nearest filtering itself. The import warns when such a material doesn't.

## Animation steps

`AnimationStepper` advances animations 10 times per second of real time, and each step advances them by the game time that has passed. It steps in real time so that slow motion doesn't make the animations choppier. (`038 §4.1`) A mixer in the group `unstepped_animation` advances every frame instead. The trees that flicker faces and lights are in it, because a lit display isn't a stored pose. (`081 §2.1`, `§2.2`) See [models.md](models.md#animation).

## Shader time

Shaders that animate things in the world run on game time, as entities and particles do. They slow down with the game, stop while it is paused, and then continue from where they stopped. The engine's `TIME` doesn't do that: it follows the engine's time scale, but keeps running while the tree is paused. So such a shader includes `game/bodycheck/look/game_time.gdshaderinc`, and calls `game_time_or_real()` instead of using `TIME`. (`050 §3.1`, `103 §1.1`)

`ShaderClock` advances the time, which is the global uniform `game_time`. Where there is no clock, such as in the editor, `game_time_or_real()` returns `TIME`, so shaders are still animated there. (`103 §1.2`)

The grass and the consoles' screens use it. The fire on the title screen uses `TIME`, because the title screen is never paused. (`103 §2.2`)

## Warping space

When a phase throws, `SpaceWarp` makes the world look as if it were seen through a transparent sheet that someone pinched and let go. The pinch is a line through the places where the throw put the player and the target. It is longer than the distance between them, so that the shape of the waves shows the throw's direction. Waves run outward from it as growing ellipses and fade out, in a fraction of a second. Their crests shine, so that they show on plain and dark backgrounds too. (`116 §1.1`, `§1.2`, `§1.6`, `§1.7`, `§1.8`)

Spawning the block and crossing to the other strip warp space too. The pinch is then a point, at the center of the block or of the player after the move, and its waves are circles. The waves of a spawned block barely move, so the block seems to fall out of a hole in space. Crossing has the least distracting warp of the three, because the player may cross again and again while avoiding hazards, and the warp is on top of the player. (`116 §3.1`, `§3.3`)

A `SpacePluck` contains a pluck's duration, how much its line is stretched, and the speed, width, strength and highlight of its waves. For each pixel, the shader calculates the slope of the sheet from a formula, and shifts the image in proportion to it. Nothing is stored between frames. The waves of several plucks add up, so throws in quick succession combine. (`116 §1.2`)

The waves run on game time, so they slow down as a phase is aimed, and stop while the game is paused. They stay at their places in the world as the camera moves. (`116 §1.4`)

## Palette

`Palette.cs` generates the palette as an sRGB image at game startup. (`004 §2.6`) The colours are defined in HSV. (`003 §3.1`, `004 §4.6`) The palette has 128 colours: 8 grays and 4 values per ramp. (`004 §4.3`, `§4.4`)

| Saturation | Hues | Values | Colours |
|---|---|---|---|
| 0 (gray) | 1 | 8, black to white, evenly spaced | 8 |
| 0.19 | 6 | 4 | 24 |
| 0.54 | 12 | 4 | 48 |
| 1 | 12 | 4 | 48 |

Differences of hue are hard to see in pale colours, so the palest ring gets half as many hues. The six hues are the primary and secondary colours, and the set of twelve adds the colours in between. The three saturations are 1/3, 2/3 and 1, each raised to the power 1.5, because that makes colours that differ in saturation easier to distinguish.

A coloured ramp's values are steps 2 to 5 of 5 evenly spaced CIE L* lightnesses. Each lightness step is converted to the luminance that has that lightness. The resulting values are about 0.11, 0.28, 0.57 and 1. Most of a ramp is dark, because evenly spaced values made dithered dark areas come out too bright. (`004 §4.3`, `§4.4`)

The palette image is 4 pixels wide and 32 high. Its two top rows contain the grays. Every row below them is a single ramp, with the darkest colour first, so each row has one hue and one saturation, and is easy to judge by eye.

## Colour pass

Every pixel is replaced with the closest palette colour. (`004 §2.6`, `§2.10`) Distance is Euclidean in Oklab, with Ottosson's toe applied to lightness (the L_r of Okhsl). The toe is needed because in plain Oklab, the darkest colours are too far from black.

The shader converts each pixel from sRGB to linear RGB and then to Oklab. (`004 §2.7`) `Palette.cs` also makes a second image of the palette in Oklab, so the shader only has to convert the pixel. The Oklab conversion function exists in both places, and the two must agree.

The shader searches by comparing each pixel with all 128 colours of the palette. Using a lookup texture instead of the search was tried, and it produced visible bands. (`004 §2.8`)

Dithering is optional, and off by default, so that light falls in solid bands and detailed props keep their full resolution. (`104 §1.1`) It adds an offset to the pixel's colour in Oklab before the search. Lightness, a and b each receive a 2x2 ordered (Bayer) pattern aligned to the low-resolution pixel grid. (`003 §3.2`) The pattern is shifted by one pixel for a and by one row for b, so the four pixels of a block search around four different points. The offsets span roughly the distance between neighbouring palette colours. A smaller span leaves bands. A larger one mixes colours that are far apart.

For lightness, `Palette.LightnessSpread` calculates the spread from the palette. It is three quarters of the mean lightness step between a colour and its neighbour above or below on the lightness axis. For the current palette that comes to about 0.12. (`004 §4.5`) For a and for b, the spread is 0.015 each, chosen by eye.

Other methods of choosing colours were tried and set aside: quantising in HSV, a lattice in Oklab, and two methods of picking a second colour to dither with. (`004 §2`)

## Tools

`LookSwitches` assigns each part of the pipeline to a number key, and the window's title shows the state of the switches. The README lists the keys.

Dither spread: keys 7 and 8 adjust the lightness spread, and keys 9 and 0 the chroma spread. They have an effect only while dither is on, which key 5 toggles. (`004 §3.4`, `024 §5.2`) The window's title shows both spreads while dither is on. Palette card: key 6 draws the palette image behind the colour pass in place of the game, stretched to fill the screen. (`004 §4.1`)

Signal faults: the equals key chooses the next of `SignalFault.All`, the named faults, and plays it, and the minus key plays the chosen fault again. Holding the backslash key shows the sustained fault, as continuous damage would for as long as the key is held. The window's title names the chosen fault. (`083 §2.7`)

The rendering is judged by eye in the game's main world, `Main`.

## Open questions

The trees' leaves don't sway. The Cosmo Tree Gen addon has a shader for leaves that sway, `leaves.gdshader`, which none of our trees use. It uses `TIME`. If a tree uses it, the leaning is to change it to use game time, and to make that change again whenever the addon is updated. (`103 §2.1`)

The map doesn't yet show where the player is. It doesn't show the background strip. Whether it should is open: it could show the strip once the player can cross, or never, so that secrets are harder to find. (`101 §3.4`) The colours of the map's wall and light were picked from captures, and haven't been judged in play.

The width of the shroud's blur was set by eye. (`069 §2.1`) A bought map that shows an area dimly needs a third value for the texels, and isn't built. (`069 §2.2`)

The map should show no more than 320x240 tiles, so that it stays legible. (`069 §1.6`) A world larger than that needs a zoom bound and a way to pan the map, which aren't built.

Lights that the player brings to the world, and that show in play and not on the map, aren't designed yet. (`069 §2.3`)

Background layers (issue #202) are under deliberation in [062](../decision-records/062-background-layers.md). What a cave's backdrop should show, given that the camera can go anywhere, is open. (`062 §2.9`) The back wall's settings still need tuning by eye. (`062 §3.1`) Previewing decorations in the editor, and hand-placed set dressing, are for later. (`062 §3.7`, `§4`)

Flat or smooth shading for models and tiles is open. Flat shading comes from a mesh's normals, so it is a modelling rule rather than a setting of the pipeline. (`003 §4.1`) Transparency and refraction have not been judged separately. (`003 §4.2`)

The resolution of the game's UI is open. UI stays outside the colour pass, because the pass's dither, when it is on, alters even colours that were taken from the palette. The pause menu is drawn at 320x240, on a canvas layer above the colour pass, in the game's viewport (`039 §2.1`, `072 §1.1`). It is undecided whether all game UI is drawn this way, at 320x240 in the game's viewport, or at the window's resolution. At 320x240, 8-pixel text in system fonts can't be read, but a 3x5 pixel font can. (`008 §2.1`, `§2.6`) The dialogue box is drawn at 320x240 with the pixel font Fusion Pixel at 10 pixels, without antialiasing, and the pause menu with the same font at 12 pixels. (`044 §4.1`, `074 §1.2`) Drop-downs' lists are drawn in the game's viewport too. (`095 §1.1`)

How to draw water together with front tiles that are cut away is open. Overlapping transparent surfaces must be drawn in depth order. The leaning is to dither the water, so that it isn't transparent. (`101 §3.6`)

The look of a phase's aim is open. Claude leans toward making it part of the game's image, like Ori's bash arrow, which belongs to its world; it could be a 3D model, a billboard or 2D sprites. (`015 §5.7`, `039 §2.3`)

Framing that depends on the area is open. Examples: centring underwater and in platforming challenges; placing the player to one side on ledges that face challenges; and camera distances suited to the geometry. Phantom Camera's approach is one phantom camera for each area, activated by trigger areas. This is postponed until areas exist. (`010 §3.1`)

How to look when up and down also have another meaning, such as climbing or aiming, is open. On a gamepad, the stick that doesn't move the player looks. (`112 §1.1`) The leaning for the keyboard is separate keys. (`014 §1.1`) Any input that controls the player must stop a look. Interacting is a press of up. Because looking with up has a delay, it leaves the press of up free, so interacting can use it. (`052 §2.3`)

Looking with the stick that moves the player is open. Each axis has a separate dead zone of 0.2, so a stick pushed all the way up still looks up within about 11.5° on either side of vertical. Beyond that angle, the player moves and the look stops. Many games allow a wedge of ±22.5°. This has not been judged on a gamepad. (`014 §1.1`)

The camera boundary needs tuning in play: both the constants of `CameraMap` and the painting in LDtk. To watch for: whether the view pans smoothly through a gap 4 or 5 tiles wide between painted areas, for example a short passage between two rooms. (`042 §6.2`) Not yet done: when drawing, hiding the boundary that shows in spaces narrower than the view. (`042 §4.6`)

The camera's anchor through a jump needs tuning in play. To check: whether a slack of twice the lift is right, and whether the pan on landing, with its 0.25 game second time constant, is fast enough. (`060 §2.4`, `§2.6`)

Whether the camera's lead should return to 0 after some time without input is open. Some games do this and others don't. For now it returns after 3 game seconds, and this needs playtesting. (`059 §1.8`)

How to allow looking up and down without letting the player see into other rooms is open. A look moves the wanted framing, so it can move the goal round a corner of the map or across a gap, into a space that the player can't see. It can also look slightly sideways. (`058 §7.6`, `§7.7`)

The map supports only 4:3. Building it takes time proportional to the world's area: 90 ms for `Testing` in a Debug build. (`058 §1.3`, `§4.2`)

An earlier version of the framing weighed how much boundary each candidate view would show. Hard visibility from the player was also tried, and it was parked. (`042 §6`)

When the camera should depart from the 16-pixel distance is open. The leaning is to zoom out for cinematics, or to show something important that is hard to see at the normal distance. Contextual zoom may prove better after both are tried. (`009 §5.2`)

On a 16:9 monitor there are black bars at the sides of the image. It is undecided whether to fill them, and with what.

The palette is meant to become an asset. It is generated at startup until it is final. Then it becomes a file, and the generating code becomes the first piece of an asset pipeline. (`004 §2.6`)

The cost of the search is an open matter. A frame of a small test room, which has since been removed, took about 1.6 ms of GPU time at 320x240 (`004 §4.4`). The work grows with the pixel count, so with low resolution off it is about 16 times as large. Untried: a coarse texture that lists, for each part of the colour cube, the few colours that can be nearest, with the exact search done over just those.

Whether dither stays off is open. It is off as a trial, to be judged in play. To watch for: rings around lights, which dither mostly covered, and how the palette looks, since it was fitted with dither on. (`104 §1.2`)

Dither spreads that fit the whole palette are open. The palette's colours are unevenly spaced, so a single lightness spread is a compromise. The rule that computes it was fitted to two choices made by eye. The chroma spread is still set by hand. (`004 §4.5`) Untried: scaling the offset by the spacing around the nearest colour. (`004 §2.10`)

HDR 2D is open. With it on, the colour pass would read linear RGB and save a conversion. However, all 2D shaders and the UI would then see linear values as well. (`004 §2.7`)
