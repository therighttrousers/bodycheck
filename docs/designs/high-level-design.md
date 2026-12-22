# Body Check: high-level design

"Body Check" is only a code name. The game's working title is "Jackbot Core". The game is a 2.5D metroidvania.

Relevant decision records:
- [000: Initial design](../decision-records/000-initial-design.md)
- [001: Godot's 3D physics engine](../decision-records/001-godot-3d-physics.md)
- [003: Rendering pipeline for the Star Fox SNES look](../decision-records/003-snes-3d-look.md)
- [005: Jolt's joint motors for traction](../decision-records/005-jolt-motors-for-traction.md)
- [037: Resizable platforms, and a first try at the game's style](../decision-records/037-resizable-platforms-and-first-style.md)
- [070: Resetting entities](../decision-records/070-resetting-entities.md)
- [085: The map's layout strategy](../decision-records/085-map-layout.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)
- [098: Parts that top-level scenes share](../decision-records/098-shared-parts-of-scenes.md)

## Detailed design docs

- [architecture.md](architecture.md) covers the tools, the layout and the conventions. It is also the top of the architecture docs that sit beside the code.
- [movement.md](movement.md) covers how the player and other bodies move, collide and grip.
- [progression.md](progression.md) covers abilities, world changes and water, in the order the player meets them.
- [rendering.md](rendering.md) covers the low-resolution pipeline, the palette, and the tools for judging them.
- [models.md](models.md) covers what a 3D model must be, how the game places it, and the animation interface between code and art.
- [dialogue.md](dialogue.md) covers how dialogue is written, shown, garbled and translated.
- [interface.md](interface.md) covers the HUD, and the interface's text, its languages and their fonts.
- [map.md](map.md) covers the map's layout strategy: its shape, the setting, what an area is, and why each area is where it is.
- [music.md](music.md) covers which music plays, and how it changes.
- [story.md](story.md) covers the story's introduction, themes, tensions, setting, story beats, climax and dialogue guidance.
- [characters.md](characters.md) covers the characters that populate the game world.

## Vision

The player is a maintenance robot. A mysterious Voice has asked the robot to repair a facility, and to reactivate it. The world gets more dangerous as the player progresses, because the facility and its inhabitants see the player as an enemy.

## World

The whole game is a single seamless map. The map is tile-based, and there are no screen transitions. The map is divided into sections, and each section has its own look and personality. The map is a flattened diamond inside a dormant volcano, with a caldera lake on top. Its layout strategy is in [map.md](map.md).

Everything that moves is intelligent. There are no *enemies* as such, only characters, and many of them are dangerous. The NPCs are robots, turrets, heavy projectiles and platforms. NPCs do not always control their own actions, and some NPCs are willing to talk.

## Art direction

The game uses 3D models, 3D tiles and 3D rendering, drawn at low resolution so that it looks much like pixel art. It might also contain some pixel art. The image is Mode X, which means 320x240 pixels and 256 colours, with dither. Details are in [rendering.md](rendering.md).

Solid geometry matters more than texturing, and so does interesting lighting. Examples of that lighting are physically based lighting, reflection and refraction. Tron is an inspiration.

The target look is that of mid-1990s 3D games, such as Star Fox, Quake and Descent. It adds modern rendering features: shadows, transparency, ambient occlusion, refraction, reflection and subsurface scattering.

The look should astonish a mid-1990s teenager. At the same time, it should still pass as somewhat believable technology of the mid-1990s. Until the mechanics are proven, the art is basic shapes. Everything that can move by itself has distinguishable eyes, because people recognise intent and agency by eyes. The eyes are simple, because there are few pixels to draw them with.

## Principles

### Experimentation and failure have low cost

The player heals by standing still, and the healing starts after a delay. Save points are frequent. Quitting saves at the last save point, so it loses no world state and no inventory.

Death restores everything and costs no resources. There are no ghosts to pick up or kill. Runbacks to a challenge are always short, and need only light use of the abilities that the challenge itself needs. Combat challenges with multiple stages have saves between the stages.

A scripted event spans no save point, because a save made while the event has changed the game's state only partly can leave the game unwinnable. For the same reason, scripts and routes activate save points directly only with care, and avoid it where they can. An example of an acceptable one is the route that closes the outer door behind the player, whose last action activates a save point. (`090 §2.2`)

Frequent failure is acceptable as long as it is cheap and not too frequent. This is to be watched in playtesting, because progression makes traversal harder. A stretch goal is a few challenges where failing brings a benefit. That requires some change to survive the restore that follows death.

### Meaningful choices happen only in play

The game never requires a meaningful choice outside normal gameplay, such as in the opening cutscene. A dialogue during play may offer one. At the start of the game, progression is on rails, because the player has too little context to choose meaningfully. (`098 §3.1`)

### No contact damage by default

Objects and NPCs that do contact damage always show it, for example with red spikes. Some do contact damage from only one direction, for example an NPC with spikes only on its front.

The player never does damage directly. Nothing is damaged by hitting something else, no matter how hard. NPCs are damaged only by designated hazards, such as spikes, pits and lasers. For this, see [progression.md](progression.md#damage).

### Characters can't occupy the same space

Going through any NPC requires a special ability. Bodies collide without bouncing. Colliding bodies share momentum, so each can push the other.

The player can stand on NPCs, and NPCs carry a player who stands on them. NPCs can also stand on the player and be carried by the player.

### Simple Newtonian movement and combat

Movement comes from forces and impulses: gravity, drive, friction and drag. Top speed emerges from drive working against drag. Momentum is properly tracked, except in contact with immovable objects. For example, ground tiles absorb momentum without moving. A feel cheat is always a force or an impulse, never a direct edit of velocity.

A force between two bodies pushes both of them. Jumping off a robot pushes the robot down, and running on a robot pushes it backwards. Mass matters: phase throws lighter NPCs farther. In water, dense bodies sink and light bodies float.

Bodies are boxes. Characters are axis-aligned, and a character's rotation and mass distribution are not modelled. Blocks can rotate in the plane of play, so they tip off ledges, and they also spin when run on. Details are in [movement.md](movement.md).

### Most progression happens by changing the world

World changes often use the player's abilities, and often make the world more dangerous. Progression often opens new ways to get around, as in almost all metroidvanias. Unlike in almost all metroidvanias, it often makes getting around harder.

There are two risks. The first is low variety. It is too easy for a world change to be only "a new thing appears to phase through or stand on". The second is that future routes are telegraphed poorly. Something has to tell the player "you can eventually get way up there". Details are in [progression.md](progression.md).

## Architecture

- **Engine:** Godot 4.8 (.NET). The language is C# on .NET 10. The target is desktop.
- **Physics:** Godot's 3D physics engine, Jolt. Gameplay is locked to the XY plane. The engine moves the bodies, and the game's rules push them with forces, impulses and motors.
- **Code:** the game's rules are in the class library `BodyCheck.Core`, which also defines nodes. The scenes are in the Godot project in `game/`, which also defines nodes.
- **Content:** levels are authored in 2D in LDtk, and turned into 3D when loaded. Models are made in Blender.

Details are in [architecture.md](architecture.md).

## Open questions

Failure and saving:
- How are saves between the stages of a multi-stage challenge done? Alternative options, not yet decided:
  - Explicit save points spread out in space, so the player walks to the next stage.
  - After death, restore to the current stage.
- How does a player who is stuck, but hasn't died, reset a puzzle? A trigger that runs the `ResetEntities` script is a candidate, and is good enough for puzzles in which the player moves a block to get places. Whether it becomes the way, and moves into Core, is open (`070 §3.2`).

World:
- With one seamless map, when do world scripts and NPC scripts run?
- What is the respawn policy for NPCs and other entities, for example free-falling blocks?
