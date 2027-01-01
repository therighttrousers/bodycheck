# Models

Relevant decision records:
- [006: Models, their base point, and animation](../decision-records/006-models-and-animation.md)
- [019: Carrying blocks on walkers](../decision-records/019-carrying-blocks.md)
- [021: Sound](../decision-records/021-sound.md)
- [024: Playtesting feedback](../decision-records/024-playtesting-feedback.md)
- [031: Tests in the game's project](../decision-records/031-tests-in-the-game-project.md)
- [037: Resizable platforms, and a first try at the game's style](../decision-records/037-resizable-platforms-and-first-style.md)
- [038: Vertices on a grid, for the jitter of mid-1990s 3D](../decision-records/038-vertex-grid.md)
- [057: Tile kinds](../decision-records/057-tile-kinds.md)
- [081: Faces on doors](../decision-records/081-door-faces.md)
- [099: The first repair](../decision-records/099-first-repair.md)
- [100: Sleeping robots](../decision-records/100-sleeping-robots.md)
- [101: A second strip to play in](../decision-records/101-two-strips.md)
- [102: Restoring the game state in `Ready`](../decision-records/102-restoring-in-ready.md)

This doc covers what the game requires of a 3D model, and how code and art meet in a model. The models now in the game are placeholders.

## A model

A model is made in Blender and exported as glTF, and Godot imports the glTF. The import settings are in the `.import` file next to the glTF, and the Godot editor changes them in its Import dock.

The project setting `filesystem/import/blender/enabled` is off, so Godot imports only the glTF, never a `.blend` file. Importing a `.blend` runs Blender. So every machine that opens the project, including CI's, would need Blender installed and configured, and on a machine without it the model does not load.

The game loads a wrapper scene: a `.tscn` one level above the model's folder in `game/assets/`. For example, `entities/door/door.tscn` wraps the model in `entities/door/model/`. The wrapper scene is named for what it draws (`057 §3.1`). It contains what Godot adds to the model: an animation tree, material overrides, and any adjustment of the model's position, size or direction.

The root of the wrapper is a plain `Node3D` with no transform (`006 §1.3`). The game moves and turns the root. The glTF is a child of the root, and the artist moves, scales and turns that child. The child's name is free, for example `Model` or the model's name (`057 §3.4`). Code that finds nodes in a wrapper by path must match the names in the wrapper. For example, `AssetLibrary` finds the platform's slices at `Model/Left`, `Model/Center` and `Model/Right`, so renaming the platform's child or its slices requires changing those paths.

Each transform has one owner. The child's transform is applied first, so the game turns the model about the root's origin, which is the model's base, wherever the glTF's own origin was.

One unit is one tile. The player's body is 0.8 tiles wide and 1.8 tall ([movement.md](movement.md)). A character's model is a little taller than its body.

The anchor is the origin (`006 §1.1`, `037 §1.6`). It is a spot on the body's box. For most bodies the anchor is the base, where the model stands on the ground, such as between a character's feet or the middle of a block's bottom face. A hovering platform stands on nothing, so its anchor is its center. A model made for this game has its anchor at the origin in Blender. A model from elsewhere is adjusted in its wrapper scene until its anchor is at the origin.

A model faces +Z, toward the camera. The game turns the model to face left or right.

A variant is an inherited scene of a wrapper scene, with the differences set in the editor.

## The platform's model

A platform's model fits any width (`037 §4`). It is made of simple beveled shapes, light with a dark band, as the door's model is. Its materials are the ones in the `.glb`.

The platform's model is three slices, `Left`, `Center` and `Right`, which `AssetLibrary` stretches to the size of the platform's box in LDtk, as described under [Models that stretch](#models-that-stretch). Before it is stretched, the model is 2 tiles wide, 1 tile high and 1.8 tiles deep.

The face is the shared face display, described under [Animation](#animation). It is made of `Eyes`, `MouthSmile`, `MouthStraight` and `MouthFrown`, which are quads just in front of the front face. The mouth is changed by showing one mouth and hiding the others. A quad's edges run through an empty margin of its art. The margin was for MSAA, which dimmed lit pixels on mesh edges (`037 §4.7`). The game no longer uses MSAA (`038 §1.3`), but the face's art still has the margin.

## Models that stretch

`AssetLibrary` fits some models to the size of their entity. A door and a platform are always fitted to their boxes in LDtk. A platform's body is a little smaller than its box, so its model sticks out of its body by 3/32 of a tile at each side, and by 1/16 of a tile at the top and bottom. A background prop is fitted to its box if its entry in the table `entities/background_prop_scenes.tres` has a `StretchMethod` other than `None` (`099 §5.3`). The entry also gives the path of the node to stretch, and the size of the box that the model fills before it is stretched. The system console, the computer console and the chest aren't stretched, so their entities have a fixed size in LDtk.

With the method `Scale`, the whole model is scaled to the box's width and height. The model must fill a box centred on its origin. No model uses this method yet.

A door, and a prop with the method `VerticalThreeSlice`, such as the wide lamp, are stretched in slices (`099 §5.2`). Such a model has three slices, one above another, named `Bottom`, `Middle` and `Top`. The bottom and top slices are scaled to the box's width and keep their aspect ratio, and the middle slice is stretched to fill the height left between them. Nothing is scaled along Z.

A platform is stretched in the same way, but sideways. Its slices are side by side, named `Left`, `Center` and `Right`. The left and right slices are scaled to the box's height and keep their aspect ratio, and the center slice is stretched to fill the width left between them.

The slices must together fill a box centred on the model's origin, and the meshes of the middle slice must reach from one end slice to the other. The slices' origins can be anywhere, and the end slices can differ in length. Anything that should move with a slice, such as a lamp's lights, is a child of it.

A light's range and energy don't scale with its model, because Godot ignores the scale of a light. So a large lamp lights no more than a small one.

## A model made in Blender

The `.blend` is the source, and the game uses its export. Follow these steps:

1. Put the `.blend` in the model's folder in `game/assets/`, next to its export.
2. Export with **File → Export → glTF 2.0**. The export is a `.glb` next to the `.blend`, named after it. **+Y Up** must be on, which is the default. The exporter turns Blender's Z up into glTF's Y up, so a model that faces -Y in Blender faces +Z in Godot.
3. Export again after every change. Commit the `.blend` and the `.glb` together.

Godot reimports the `.glb` when its editor next has focus. Nothing reads the `.blend`, so a change saved only in the `.blend` does not reach the game. After these steps, wrap the model as described in the next section, starting at its step 2. Use the `.glb` wherever those steps say `.gltf`.

## Adding a model

Adding a model takes these steps:

1. Copy the model's folder into `game/assets/`, as `model/` inside the folder of what it draws, for example `entities/<kind>/model/`. The folder contains the glTF (a `.gltf` with its `.bin`, or a `.glb`), its textures and its licence. Godot imports it when its editor next has focus. If the model is someone else's, credit it in [`ACKNOWLEDGEMENTS.md`](../../ACKNOWLEDGEMENTS.md).
2. If the model's file contains the animations that its scene plays, import the rest pose. Select the `.gltf` in the FileSystem dock, open the **Import** tab, check **Import Rest as RESET** (under Animation), and click **Reimport**. If this is skipped, Godot will change your `.tscn` file whenever the editor plays an animation.
3. Make the wrapper scene with **Scene → New Scene**. Choose **3D Scene** for the root, which makes a plain `Node3D`. Name it after the model.
4. Add the model, either by dragging the `.gltf` from the FileSystem dock onto the root, or by selecting the root and clicking **Instantiate Child Scene** (the chain link, Ctrl+Shift+A). Name the new child, for example `Model`. If code finds nodes in it by path, that code must use the same names (see [A model](#a-model)).
5. Make the child's children editable by right-clicking the child and checking **Editable Children**. Without this, nodes inside the glTF cannot be selected, such as a mesh to override.
6. Place the model. Move, scale and turn the child until its base is on the root's origin, it faces +Z, and its size in tiles is right. Leave the root alone.
7. For an animated model, add the tree. Add an `AnimationTree` as a child of the root, named `AnimationTree`. Set its **Anim Player** to the scene's `AnimationPlayer`, which is inside the child if the importer made it. Build the tree's graph (see [Animation](#animation)).
8. Save the scene one level above the model's folder, named for what it draws, for example `entities/<kind>/<kind>.tscn`. Right-click it in the FileSystem dock and choose **Copy Path** to get the `res://` path that the game loads. The C# code can pass this path to `GD.Load<PackedScene>(path)` to load the model and its animations.
9. Commit everything in the model's folder, including the `.import` files Godot generated and the `.tscn` file you made.

A variant of the wrapper scene can be made, for example for a model with a different skin but the same geometry and animations. Follow these steps:

1. Right-click the model's wrapper scene.
2. Choose **New Inherited Scene**.
3. Make your changes.
4. Save the scene as a new `.tscn` file, in the folder of what it draws.

An inherited scene can't remove or replace a node that it inherits. Godot restores the original node when the scene is next loaded.

## Adding a humanoid character

Humanoid characters, such as the player and the robots, share animations and a state machine. The animations are in a library in `entities/shared/humanoid/animation/`, and the state machine is `entities/shared/humanoid_state_machine.tres`. The scene `entities/shared/humanoid.tscn` is a template for characters' scenes, and a place to edit the state machine. The game doesn't load it. The animations fit any model whose bones are mapped to Godot's humanoid skeleton, `SkeletonProfileHumanoid`.

To import a humanoid model:

1. Copy the model and its licence into `game/assets/`, and credit it, as in step 1 of [Adding a model](#adding-a-model).
2. Select the model in the FileSystem dock, open the **Import** tab, and click **Advanced...**.
3. Select the `Skeleton3D`.
4. Under **Retarget**, create a new `BoneMap` and expand it.
5. Set its **Profile** to a new `SkeletonProfileHumanoid`.
6. Assign any bones that Godot left unassigned. A bone that the model lacks, such as a finger, can stay unassigned.
7. Click **Reimport**.
8. If the arms are wrong when an animation plays, the model's rest pose may be an A-pose. Try **Fix Silhouette**, in the same settings of the `Skeleton3D`.

To make a character's scene, follow these steps, with `humanoid.tscn` as an example of the result:

1. Make a wrapper scene, as in steps 3 to 6 of [Adding a model](#adding-a-model). Name the model's node `Model`.
2. Add an `AnimationPlayer` to the root. Set its **Root Node** to `Model`, because the animations' tracks contain paths from there. Load the animation library in it under the name `AnimationLibrary_Godot_Standard`, because the state machine refers to the animations by that name.
3. Add an `AnimationTree` to the root, named `AnimationTree`. Set its **Root Node** to `Model`, its **Anim Player** to the `AnimationPlayer`, and its **Tree Root** to the state machine.
4. Set the tree's parameter `Asleep/TimeScale/scale` to 0, so that a sleeping character is still. Each scene needs this, because a tree's parameters are saved in the scene, not in the state machine.
5. Add what only that character has, such as its `CueSounds`. A robot needs a node named `LaserOrigin` between its eyes, where its laser starts.
6. Before each save, put the model in its rest pose. Otherwise, the editor saves the pose it is showing into the scene. That doesn't affect the game, but it adds noise to diffs.

A character can have animations of its own too. Load them in its `AnimationPlayer` as another library, and combine their state machine with the shared one, as the door's tree does (see [Animation](#animation)). The code can't do this yet for a walker: it sets `parameters/Move/...` by path, and the path changes when the shared state machine is no longer the tree's root.

To add animations for every humanoid, import their file as an `AnimationLibrary`, by choosing that under **Import As** in the **Import** tab. Map its skeleton's bones in the same way, and load the library in each character's `AnimationPlayer`.

## How the game places a model

Each entity is given its model, as a child, when the entity is made. The entity's own origin is the center of its body, so the entity moves the model to the body's anchor. `BodyTuning` sets the anchor (`006 §2.1`, `037 §1.6`).

A body starts with its anchor at the same spot as that spot on its box in LDtk. The LDtk box is usually larger than the body. For a character the spot is on the bottom of the box. For a platform it is the middle of the box (`037 §1.3`).

A walker turns its model about the vertical axis at a fixed rate. It turns toward facing right, left or the camera as its controller sets `Facing`. The body does not turn (`006 §3.1`).

## Animation

Animations advance 10 times per second of real time, all together, and each pose is shown until the next step (`038 §4.1`). Bodies still move smoothly, so a clip does not need much precision. A cross-fade of 0.1 seconds or less does not show. A tree sees its expressions and parameters only at these steps, so a condition that lasts one tick will usually be missed. Key 3 turns the stepping off, for comparison. A mixer that its scene puts in the group `unstepped_animation` is exempt from the steps, and advances every frame (`081 §2.2`). The group is a global group in the project's settings, so the editor's Groups dock offers it in every scene.

Godot plays a model's animations with two nodes. The `AnimationPlayer` contains the clips, such as a walk. The artist adds it to the wrapper scene and loads animation libraries in it, or the importer makes it from the animations in the model's glTF. The `AnimationTree` is added by the artist to the wrapper scene's root. The tree decides which clips play and how they mix. It is built in the editor's AnimationTree panel and saved in the wrapper scene, and the game finds it by its name, `AnimationTree`. The tree is the interface between code and art (`006 §4`).

While a tree is active, the editor plays animations only through the tree. To play a clip with the `AnimationPlayer`, turn off the tree's **Active** property. Turn it on again before saving the scene. The game poses each model once before its first frame, and that has no effect on an inactive tree, so the model would show its rest pose, such as a T-pose, in that frame. An inactive tree in the group `unstepped_animation` would never play at all.

Transitions between the states of the tree's state machine are expressions, such as `IsGrounded && IsMoving`. The game makes the entity the base node of the tree's expressions, so an expression can use any public property of the entity whose type Godot understands. A walker publishes the properties in this table for the tree:

| Property | Meaning | Set by |
|---|---|---|
| `WakeState` | How far it is through waking: 0 asleep, 1 standing up, 2 walking into the foreground strip, 3 awake. It is always 3 for the player. An expression compares it as a number. | The controller |
| `IsGrounded` | On the ground, as far as animation is concerned. For the player, that includes the coyote ticks after leaving it. | The controller |
| `IsMoving` | Trying to walk or run. | The controller |
| `IsJumping` | Pushing upward in a jump. | The controller |
| `Facing` | The direction it faces, from -1 for left to 1 for right. 0 is toward the camera. | The controller |
| `GroundSpeed` | Speed along X relative to what it stands on, in tiles per second, signed. | The entity |
| `OnGround` | Whether touching the ground this tick. | The entity |

A platform, a door and the player's block publish the properties in this table for the tree of their face:

| Property | Meaning | Set by |
|---|---|---|
| `IsOn` | Whether it is on. The face shows only while it is on. A platform is always on. A door is turned on by an action or, if its `ProximityTurnsOn` is true, by the player coming within `DoorAutoTurnOnDistance` of it (`099 §3.1`). The game state saves whether it is on. The player's block is always on. | The controller, or `EntityFactory` for the player's block |
| `Strain` | How hard it works against what pushes it around, from 0 to 1, its most, smoothed. Moving itself along its line doesn't count, nor does a load that carries it the way it is going (`037 §3.4`). On a platform 3 tiles wide the player gives about 0.3, or 0.05 going down, a block about 0.5, and anything that stops it 1. A door gives 0 while it closes, 1 while it opens, and 0.3 at rest. The player's block always gives 1, so it always frowns. | The controller, or `EntityFactory` for the player's block |

Code sets some tree parameters each tick, because a blend space and a time scale receive a number, not an expression. `parameters/Move/BlendSpace1D/blend_position` is set to the absolute ground speed, in tiles per second. `parameters/Move/TimeScale/scale` is set to the same absolute ground speed, but clamped to at most 30. This lets a clip with a custom timeline of length `n`, stretched, play one cycle per `n` tiles. A model whose tree lacks such a parameter ignores it. A misspelt parameter name is also ignored, silently. A misspelt name in an expression is an error.

The humanoids' state machine has the states `Idle`, `Move`, `Jump` and `InAir`, and with `Asleep`, `Standing` and `MovingForward` for waking. `Move` is a blend space of idling, walking and running by speed, followed by a time scale.

A robot wakes through `Asleep`, `Standing`, `MovingForward` and `Idle`, in that order, as its `WakeState` rises (`100 §2.2`). `Asleep` shows one frame of a crouch, which is a placeholder. `RobotController` sets how long the robot stands up and walks, chosen by eye to suit these animations. The tree also has transitions back from `Idle` to `Asleep`, so that it reaches the right pose from any of these states. Keep them, although nothing in the game puts a woken robot back to sleep yet (`100 §2.2`).

The wrapper scenes share animations through resources in `entities/shared/`, not through a shared tree, because the game uses only one `AnimationTree` per entity. An animation library contains animations, and a state machine decides which of them play. Each wrapper scene has one `AnimationPlayer`, which loads the libraries, and one `AnimationTree`, which uses the state machines. A tree with one state machine has it as its root. The door's tree has two, one for its face and one for its track lights, so its root is a blend tree that adds them together with an `Add2` node whose amount is 1.

An animation must change only what belongs to its own instance of the scene. Godot shares a scene's materials between all its instances, and a tree writes its values every frame, so one door that is off would turn off the lights of every door. Turn on **Local to Scene**, under **Resource**, for each material that an animation changes.

The face is a scene of its own, `entities/shared/face_display.tscn`, which the platform's, the door's and the player's block's wrapper scenes contain. Its animations are in `face_display_animation_library.tres`, and its state machine is `face_display_state_machine.tres`. They find each other and the face by name, so a wrapper scene that uses them must meet these requirements:

- The `AnimationPlayer` loads the library under the name `face_display_animation_library`, because the state machine refers to the animations by that name.
- The face's node is named `FaceDisplay` and is a child of the root, and so is the `AnimationPlayer`, because the animations' tracks contain paths from the root, such as `FaceDisplay/Model`.

The state machine's states are `turn_off`, `turn_on`, `smile`, `straight` and `frown`:

- `turn_off` hides the face at once. Every state moves to it when `IsOn` is false.
- `turn_on` flickers the face on, frowning, because starting up takes effort. An audio track plays `switch.wav` at each flicker. It then moves to `straight`, and the change of expression shows that the entity now has a will of its own.
- From `Start`, the state machine moves to `straight` if `IsOn` is true, and to `turn_off` otherwise. So an entity that is already on when its world is built shows its face without flickering. For this, the controller sets `IsOn` from the game state in `Ready`, which runs before the tree's first step (`102 §1.1`).
- `turn_off` must stay instant while an entity that is off passes through it from `Start`, or every door that is off would play it whenever its world is built.
- The mouth clips show one mouth and hide the others. The face shows straight when `Strain` is above 0.15, and it frowns when `Strain` is above 0.4. Transitions between mouths are immediate, and they pass through `straight`.

A lampfly publishes only `IsOn`, which is whether it is on. It is off until the player first comes within `LampflyAutoTurnOnDistance` of it, and the game state saves whether it is on. A background prop, such as a wide lamp, publishes only `IsOn` too, and is turned on by an action or, if its `ProximityTurnsOn` is true, by the player coming near (`099 §5.1`). Both use the state machine `entities/shared/switch_state_machine.tres`, and so do a door's track lights. Its states are `turn_off`, `turn_on` and `RESET`, and each plays the animation of the same name in the unnamed library of the wrapper scene's `AnimationPlayer`. Each wrapper scene has its own versions of these animations, which change different things:

- On a lampfly or a wide lamp, they toggle the visibility of `Lights`, which contains the lights and, on a lampfly, the eyes.
- On a console, they toggle the visibility of `ScreenContents`.
- On a door or a power cell dock, they toggle the emission of a material. A door has one such material on `Bottom` and one on `Top`.

The states work in the same way for all of them:

- `turn_off` hides the lights at once. `turn_on` and `RESET` move to it when `IsOn` is false.
- `turn_on` flickers the lights on, except on a door, where the track lights stay off for a second and then turn on. A lampfly's plays the face's `switch.wav` at each flicker, and a prop's has no sound. It then moves to `RESET`, which shows them. A lampfly's flickers for 1.5 seconds: the half second that `LampflyController` keeps it on the ground, and its first second in the air (`100 §2.7`).
- From `Start`, the state machine moves to `RESET` if `IsOn` is true, and to `turn_off` otherwise. So a lampfly, a prop or a door that is already on when its world is built shows its lights without flickering, as a door's face does.

Each wrapper scene that uses either state machine puts its tree in the group `unstepped_animation`, because the flickers are keyed as finely as every 1/30 of a second, which is finer than the steps (`081 §2.1`).

A prop that looks the same on and off, such as the chest, needs no tree and no `AnimationPlayer`.

The consoles have a `ScreenContents` in place of `Lights`. It contains the screen's glow and the shared scene `entities/shared/screen_contents_mesh.tscn`, a quad just in front of the screen. The quad scrolls `screen_contents.png` with the shader `screen_contents.gdshader`.

Centre a model on Z = 0. The body's Z places it in the correct strip. The models of doors and platforms are 1.8 tiles deep, because their bodies span both strips (`101 §2.3`).

The platform's controller smooths `Strain`, so that a one-tick spike makes a frown long enough to see, not a single frame. The smoothing began when the face was stepped, and a stepped tree would usually miss a one-tick spike (`038 §4.2`). A spike, such as when the player lands on a platform or jumps off it, still makes a frown that lasts a moment.

Turn on the import setting `animation/import_rest_as_RESET` for a model whose file contains the animations that its scene plays. The editor plays the tree while the scene is open, and without a `RESET` animation it would save whatever pose it was showing into the wrapper scene.

## Sounds

A character's sounds are in its wrapper scene, like its animation, because the scene is the interface between code and art for both sound and animation (`021 §1.3`).

A controller raises an `EntityCue` on its entity when something happens to the entity that the scene may react to, such as `PhaseBegan`. A cue is not always raised on the controller's own entity: the player's controller raises `Spawned` on the block.

The entity passes each cue to every node in its visual that implements `ICuePresenter`. It finds those nodes once, when it is created, in the same way as it finds its `AnimationTree`. Listeners outside the entity's scene subscribe to the entity's `CueRaised` event instead.

To give cues sounds, add a `CueSounds` node to the wrapper scene, on the `Sfx` bus. `CueSounds` is an `AudioStreamPlayer3D`, so the sound comes from where the character is. In the inspector, map each cue to its sound in `Streams`, and to a volume in decibels in `VolumesDb` if the sound should be quieter or louder. A cue missing from `Streams` plays nothing, and a cue missing from `VolumesDb` plays at 0 dB. The sounds overlap, so a cue doesn't cut off an earlier cue's sound.

The cues on the player are `Jumped`, `PhaseBegan`, `PhaseThrown`, `PhaseCancelled`, `SpawnCancelled`, `Crossed` and `CrossCancelled`. A cue names a moment that the entity's own scene presents. A moment that only the game reacts to, such as a hazard respawn, is an event on the world instead (`083 §5.4`). `Spawned` is raised on the player's block, and `DoorOpened` and `DoorClosed` are raised on a door.

A cue says *when* something happens, on the tick it happens. An audio track in a clip says *where in a motion* a sound happens. A track plays only when the animation tree reaches that clip, which may be late, or never, after a transition's blend. So a sound that marks an event, such as a jump, is a cue. A sound that follows a motion is a track. Examples of a track:

- footsteps, which keep time with the run cycle as its speed changes;
- sounds at points along a long animation, such as a door's creak as it swings, or the stages of a death;
- sounds in an idle animation's fidgets.

A cue can start such an animation, and the animation's tracks then time the sounds within it (`021 §1.2`).

A sound that lasts as long as a state, and stops when the state ends however it ends, follows the state: the node that shows the state plays it. For example, `LaserBeam` plays a node under it named `Sound` while the laser is locked or firing.

A sound's file is in the `sounds/` folder of what makes the sound, such as `entities/player/sounds/`. If more than one kind uses it, it is in `entities/shared/sounds/`. The file is named for what it is, such as `jump.wav`, not with the name it was downloaded with. A sound that is someone else's is credited in [`ACKNOWLEDGEMENTS.md`](../../ACKNOWLEDGEMENTS.md), with a link to where it came from.

A character's sounds pause with the world. The game pauses half a second after `PhaseBegan`, so the `PhaseBegan` sound lasts 0.5 seconds or less, or the pause cuts it off (`021 §2.6`, `§4.2`).

### Adding an audio track to an imported animation

An imported glTF's animations cannot be edited. So an animation that gets a track is first saved to its own file, which keeps the added tracks when the glTF is imported again. Follow these steps:

1. In the FileSystem dock, double-click the file that contains the animation to open **Advanced Import Settings**.
2. Select the animation.
3. On the right, under **Save to File**, turn on **Enabled** and **Keep Custom Tracks**. Set **Path** to `<animation name>.tres` next to that file.
4. Click **Reimport**. The `.import` file grows by thousands of lines of empty slice settings, written by the editor. Commit it together with the `.tres`.
5. Open the character's wrapper scene, right-click its root, choose **Add Child Node…**, and add an `AudioStreamPlayer3D`. Do not add it under the `AnimationPlayer`, because the `AnimationPlayer` is a plain `Node`, so a player under it does not move with the character and plays from the world's origin. One audio player serves every animation. Set its **Bus** to `Sfx`, and leave its **Stream** empty, because the track's keys carry the sounds, and the editor clears the player's stream when it saves.
6. Select the `AnimationPlayer`, and pick the animation in the Animation panel.
7. Click **+** on the left of the panel, choose **Audio Playback Track…**, and choose the audio player. Saving the animation to a file is what enabled the **+**.
8. Right-click the track's timeline, choose **Insert Key…**, and drag the key to its time. Alternatively, drag the sound file from the FileSystem dock onto the track.
9. Select the key, and set its **Stream** in the Inspector.

## Tests

The game's tests load the same wrapper scenes as the game does, because the tests are in the game's project (`031`).

## Open questions

- What shape a background prop's collider should be. For now, it is the prop's whole box in LDtk. The leaning is towards colliders that fit each prop's model more closely than one axis-aligned box, such as a few boxes laid out in the editor (`101 §2.6`).
- Whether game-resolution art with nearest filtering is the style, as on the face display, or only suits the front face (`037 §4.3`).
- A walker's walk is wrong at very low speeds, such as the player's when a tunnel has knocked a block off its head (`019 §6.4`).
- How animation can follow what a walker is trying to do, not only how fast it moves. Two cases show the problem: a walker pushed by something it faces walks backwards at the speed it is pushed, and an idle walker that faces the camera and is pushed walks toward the camera. Issue #25 tracks this question.
- Turning a walker's body with a motor, so that stacked walkers turn each other (`006 §3.1`). That needs yaw unlocked, and a cylinder in place of the box.
