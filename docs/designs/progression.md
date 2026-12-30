# Progression

Relevant decision records:
- [000: Initial design](../decision-records/000-initial-design.md)
- [015: The phase ability](../decision-records/015-phase.md)
- [016: Features](../decision-records/016-features.md)
- [018: Game time and real time](../decision-records/018-game-and-real-time.md)
- [023: The player's spawned block](../decision-records/023-spawned-block.md)
- [024: Playtesting feedback](../decision-records/024-playtesting-feedback.md)
- [025: Platforms that move along any line](../decision-records/025-platforms-on-any-line.md)
- [030: Gameplay speed](../decision-records/030-gameplay-speed.md)
- [071: Every engine step follows a played turn](../decision-records/071-every-step-follows-a-played-turn.md)
- [080: Hazard respawns and save points](../decision-records/080-hazard-respawns-and-save-points.md)
- [082: Standing still](../decision-records/082-standing-still.md)
- [083: Showing damage and health](../decision-records/083-showing-damage-and-health.md)
- [084: Blocks in tunnels, and spike leniency](../decision-records/084-blocks-in-tunnels-and-spike-leniency.md)
- [085: The map's layout strategy](../decision-records/085-map-layout.md)
- [101: A second strip to play in](../decision-records/101-two-strips.md)
- [113: Gravity while aiming a phase](../decision-records/113-gravity-while-aiming.md)
- [114: The phase's speed and a block's mass](../decision-records/114-phase-speed-and-block-mass.md)
- [115: The phase's momentum, reach and cooldowns](../decision-records/115-phase-momentum-and-cooldowns.md)

The doc covers abilities and changes to the world. They are listed in the order in which the player encounters them.

## Damage

The player never deals damage directly, because the player is a robot for maintenance, and its purpose is care. See [story.md](story.md).

Only designated hazards damage NPCs, such as spikes, pits, lasers and rockets. The player either moves NPCs into a hazard or turns the hazard on them. Bodies take no damage from hitting tiles or each other, at any force.

Damage from impact would be more realistic. Hazards are used instead, because they let the author control a room's theme and its solutions, and because they don't reward a player who first smashes all the robots in a room.

The player has 4 units of health at the start of a new game, and every build of a world starts it at full health. Health isn't saved (`080 §6.1`, `§6.2`). Its maximum is part of the game's state, so that an upgrade can raise it and a save preserves it (`080 §6.4`). After standing still for 2 seconds, the player regains a unit each second (`080 §6.3`). The player stands still when it doesn't mean to move, it is on the ground, and it has barely moved relative to what it stands on over about the last quarter of a second, so that a jolt that the player didn't cause, such as a platform bumping a wall, doesn't restart the wait (`082 §2`). At 0 health, the player dies. It is frozen where it died while the monitor's picture fails, and then the game starts again from the last save (`080 §3.6`, `083 §5.5`). When the game loads a world at a save point, the player is frozen and invulnerable for 0.5 seconds. At the `PlayerStart`, the player isn't frozen, so that it seems to run in from offscreen (`080 §3.10`). The HUD shows health as a bar, with one segment per unit of maximum health ([interface.md](interface.md#the-hud)). The telemetry also shows it (F3).

Spikes and robots' lasers are the only hazards so far. They are a tile, and only their top is a hazard. Standing on them costs a unit of health and moves the player to the current hazard respawn (`080 §3.1`, `§3.2`). The move is instant, and it clears the player's velocity and cancels a phase aim. The player is then frozen for 0.25 seconds, so that input from before the move doesn't act in the new place, and invulnerable for 0.5 seconds, so that it can get its bearings. Spikes still move an invulnerable player, but don't damage it (`080 §3.3`, `§3.4`, `§3.7`, `§3.9`). A player that also stands on a body, such as a block, or on a solid tile that isn't spikes, may overlap spike tiles by up to `SpikeLeniency`, 0.25 tiles, which is how far the first spike's tip is from the tile's edge. So it can stand at the edge of spikes, on a block beside them, or beside a block that doesn't quite cover them, but can't balance on the corner of a spike tile (`084 §2`).

A robot's laser damages the player continuously while its beam fires on it. The player loses a unit for each `PlayerContinuousDamageInterval`, 0.5 seconds, that it stays under a beam without a break, so a whole burst of 0.75 seconds costs a unit, and a player that escapes within 0.5 seconds loses nothing. Each beam is timed separately, so two robots that fire on the player cost twice as much as one, whether they fire together or one after the other. A laser doesn't move the player to a hazard respawn, and an invulnerable player takes no damage from it (`080 §3.1`, `083 §2.17`). While the player is under a beam, the monitor shows a sustained fault, and the health bar's rightmost lit segments flicker, one for each beam (`083 §2.16`, `§3.6`).

A hazard respawn is a control entity, placed in LDtk near the choke points that approach hazards, before sequences of hazards that are all or nothing, and in puzzles that contain hazards. The player activates one by coming within 2 tiles of it, from the side or above, or a route activates it. Building a world makes its save point, or else its `PlayerStart`, the current hazard respawn. A save point is a separate control entity, and isn't a hazard respawn (`080 §1`, `§2`).

## Starter abilities

The player starts with running and jumping. See [movement.md](movement.md).

## World change: activate robots

Some robots start as dimly lit background objects. This change lights them up and brings them into the foreground. The activated robots patrol to and fro, turning around at ledges, at walls and at any other solid thing, the player included.

This adds traversal: the player can stand on a robot, ride it, and jump from it to reach places. The robots look mean enough that the player expects them to turn dangerous later. A robot has about the player's size and the same mass as the player.

## World change: activate robot lasers

After this change, all or nearly all active robots can shoot lasers. Their targets are the player and critters. The first robot with a laser is placed so that it can shoot at flying critters that keep flying past, and it hits some.

The player can dodge a shot by jumping, by hiding behind an obstruction, or by being above or below the robot. Standing on a patrolling robot remains safe.

This matters because routes that already exist keep working. The change might close off some areas that were reachable before.

### Lasers as tools

The player has a laser, but the player never controls it, because the player is a robot for maintenance. Only the Voice can fire it, which it does when it takes over the player ([story.md](story.md#story-beats)). The player can bait robots into breaking blocks with their lasers, which suits one or two puzzles. Some switches respond only to a robot's laser.

## Ability: phase

Phasing instantly moves the player to the far side of an object, and the object moves as well, in the opposite direction. The phase input is X on a keyboard, and X on a gamepad. (`015 §1.1`)

Robots, blocks (including the spawned block) and platforms can be phased through. Vertical doors can't, because `CanBePhased` is false for them. (`015 §1.2`, `§1.3`)

For traversal, phasing through objects and NPCs lets the player go faster and reach high places. Phasing straight down can be used to juggle robots, to put robots on platforms, to pick up blocks, and to fall through platforms, as long as platforms can be phased through. (`015 §5.18`) In combat, the player can throw an NPC into the air, onto spikes or into a pit. Example: jump close to a spike pit, then phase diagonally downward through an NPC, which lobs it up and into the pit.

The target is chosen from the entities in reach: the one whose box is closest to a certain point. With a direction held, that point is 0.5 tiles from the player's center in that direction. With no direction held, the point is the player's center. Holding toward an entity then favors it. (`015 §5.22`)

An entity is in reach if a sphere centred on the player's center meets it. The sphere's radius is half the player's diagonal (0.985 tiles) plus a reach of 0.5 tiles, 1.485 tiles altogether. Anything that touches the player is in reach. The reach extends about 1.1 tiles past the player's sides, and about 0.6 tiles above and below. (`015 §5.16`, `115 §1.3`) So the player can grab a target through a wall 1 tile thick, when both are against it. (`115 §1.6`)

Phase can be tried in the "Phase" test room.

An aim starts when phase is held with a target in reach, or when a target comes into reach while phase is held. Starting the aim fixes which entity is the target. The aim binds player and target together, and they move at the velocity of their center of mass. (`015 §5.5`, `§5.6`, `§5.7`, `§5.15`)

The aim pauses the game, with a slowdown into the pause that lasts half a second. The pause lasts as long as phase stays held. The aim marker (`PhaseAimMarker`) shows which entity is the target. When a direction is held, arrows also show the velocity that the player and the target would each have on leaving. (`015 §5.5`, `§5.6`, `§5.7`, `§5.15`)

A release with a direction held phases in that direction. A release with none cancels. (`015 §5.5`, `§5.6`, `§5.7`, `§5.15`) A release while the game is paused for the aim takes effect on the next tick, which is played, with the direction held at the release (`071 §2.1`).

Gravity acts on the player and the target while the grab holds them, as it does at any other time. A pair that was rising slows and then falls, so aiming for longer never takes it above its apex. (`113 §1.1`)

The last direction held still counts for 4 ticks of real time after it is let go, and the tick of the release is one of them. This lets releasing the direction together with phase, or slightly before it, still phase. The remembered direction is used for choosing the target as well as for the release. (`018 §3.1`)

A cutscene clears the remembered direction, so a cutscene that starts during an aim cancels the phase. (`050 §1.5`)

After a phase, a new aim can start at once, so that a player who mashes phase goes through a row of targets without losing a press. (`115 §1.4`) After a cancel, none can start for 0.25 seconds of game time. This limits how far mashing phase can ride a platform. (`015 §5.15`, `115 §1.5`)

A phase goes in one of eight directions, which the player's input picks. (`015 §2.1`) Momentum along that direction, equal in size and opposite, replaces the momentum that player and target had. The momentum corresponds to the player moving at 14.7 tiles per second. (`114 §1.1`) So they move the same way after every phase, however they moved before, which makes juggling easy and rewards the harder tricks. (`115 §1.1`)

Player and target move as a pair whose center of mass stays put. Both are sent onto the line through the center of mass that runs in the direction of the new momentum: the player in front, the target behind. Each therefore moves in proportion to the mass of the other. The target ends at the edge of the player's reach, its box just touching the sphere that decides what is in reach. So as they fly apart, the player can't grab the target again at once, unless something keeps them from parting. The space also keeps them from affecting each other, and makes it look as if the player cleared the target. Through a robot, it puts their centers about 1.9 tiles apart for a sideways phase, and 2.4 tiles apart for up or down. (`015 §5.1`, `115 §1.2`)

Each body moves in a straight line toward its destination. This movement passes through other entities but not through tiles. A body that meets a tile slides along it, so it may end short of its destination. The engine pushes apart any bodies that end up overlapping. As a result, a phase never fails and never crosses a wall. (`015 §5.21`)

Phasing down through a robot that stands on the floor swaps the two: the player ends on the floor, and the robot is pushed up off the player and thrown upward. Phasing sideways through a robot that is against a wall also swaps them. (`015 §5.21`) A movable object is thrown backward, the opposite way from the player's exit. The lighter the object, the faster it is thrown.

Phasing ends a jump's thrust, coyote time and buffered jump press. Cancelling a phase ends them too. (`015 §5.21`)

## Ability: spawn a block

This ability replaces boost. (`023`) Its place in the progression is not yet decided.

The player has a single block. It looks like the blocks in the levels, but it has a face, which always frowns. Its mass equals the player's. The spawn input is Z on a keyboard, and the right trigger on a gamepad. Spawning takes no direction. (`023 §1.1`, `§1.3`, `§2.4`) Spawning again moves the block from wherever it was. The block is never removed for being far from the player. (`023 §1.1`, `§1.2`)

A spawn places the block under the player. The block starts at the player's height, as close to the player's center as the tiles beside allow. From there it goes straight down, passing through entities, until it is below the player or meets a tile. The player then moves upward, through entities, onto the block, by the distance the block fell short. On a floor, this raises the player by the height of the block. In open air, the player stays where they are. A block that fits only just, for instance in a shaft one tile wide, counts as fitting. (`023 §2.1`, `024 §2.2`, `§2.3`)

The spawn is cancelled if the block doesn't fit beside the tiles. It is also cancelled if the player has no room to rise onto the block, for example under a ceiling lower than 2.8 tiles above the floor. For now, a cancelled spawn plays the sound of a cancelled phase. After a cancelled spawn, another try is allowed after 0.25 seconds of game time. (`024 §2.2`)

The block appears either at rest or with the player's motion. The feature `PlayerSpawnMotion` chooses. (`023 §2.3`)

A new spawn is not allowed until 1.5 seconds of game time after the previous one, so that jumping off the block doesn't amount to flight. The block has no other limits. (`023 §2.5`)

The spawned block gives the player something to phase through anywhere. The player can phase down through it, which throws it up, then jump and phase up through it, then spawn it again at the top and jump off it. The game will require this trick of players. From flat ground, it reaches a ledge 12 tiles up comfortably, and one 13 tiles up with tight timing. A ledge 14 tiles up is too close to the limit to be a safe barrier, and one 15 tiles up is out of reach. (`114 §2.1`)

For traversal, the block serves as a phase target in any place, as a step, and as a shield. For puzzles, it is a puzzle element that the player always carries along, which lets the player break puzzles out of their isolation. (`023`, Context)

The block talks. It is the only thing in the world that cannot move on its own and yet talks. (`023 §1.5`) Its talking is not built.

### Upgrade: mirrored block

With this upgrade, lasers reflect off the block rather than destroying it. The player can hide behind the block from a robot's laser, and can position it to redirect the laser into a turret, a switch or another robot. The mirror is what sets the spawned block apart from other blocks, which can have the same mass. In combat, it is one of the main ways for the player to do damage indirectly.

## Ability: cross between strips

Its place in the progression is not yet decided. (`101`)

The player moves instantly between the foreground strip and the background strip behind it, and its velocity doesn't change. The player drops what it carries. The same input, V on a keyboard or the left trigger on a gamepad, crosses in either direction. (`101 §1.1`, `§1.3`, `§1.5`)

If a tile or an entity blocks the player, the press is buffered for `PlayerCrossBufferTicks`, 0.1 seconds, and the player crosses if there is room within that time. Otherwise, the crossing is cancelled. There is no cooldown. (`101 §1.4`)

The tiles of the strip that the player isn't in are darkened, to show which strip it is in. Entities aren't darkened. (`101 §3.5`)

Each strip has its own tiles and spikes. Lamps, consoles, chests and lampflies are solid in the background. Doors and platforms span both strips. Awake robots are in the foreground, but their lasers hit things in both. A respawn returns the player to the foreground. (`101 §2.3`, `§2.4`, `§2.5`)

## Ability: sleep

Sleep is only a possibility; it is not yet decided. The player can tell a robot to sleep, which powers the robot down. It is offered as a dialogue option rather than as another button.

In principle every robot can talk. Every robot offers "Sleep" at every level of its dialogue tree. A robot with nothing else to say still gets dialogue, such as "...", whose only option is "Sleep".

The ability suits a maintenance robot, because such a robot knows where the off switch is. It also suits the story's tension between collective self-defense and freedom from control, since one robot telling another to sleep is a robot controlling a robot.

## World change: activate laser turrets

Turrets that were dimly lit background objects light up and move to the foreground. Turrets don't move. The player can stand on them and phase through them.

Hazards can damage them, for example a laser reflected from the mirrored block. Their lasers follow the same timing and rules as robot lasers.

## World change: activate rocket turrets

Rocket turrets resemble laser turrets but fire rockets. The player can phase through the rockets. They fire on a fixed, repeating schedule, so that several phases in a row, for gaining great height, work consistently. Example: two turrets next to each other that fire in alternation.

## World change: turn on the water

A giant lake, in the volcano's caldera, sits at the top of the map ([map.md](map.md#water)). Its waterfalls feed smaller pools. The change can happen in stages: first globally, when sluice gates under the giant lake are opened, and afterwards in various places.

Water bends lasers, which allows refraction puzzles. Some laser switches are unreachable by any laser before the water is on.

Water pushes each body upward in proportion to the share of the body's box that is submerged. Water also exerts heavy drag on bodies. Whether a body floats depends on its density, meaning mass relative to volume. Swimming is not a separate mechanic; it arises from these rules together with the abilities.

The player and the robots are dense, so they sink. The player walks on the bottom. Drag makes the player's jumps there short and floaty, so a jump from the bottom gains little height, even when helped by a jump off the spawned block.

The spawned block floats, so spawning it underwater raises the player to the surface from any depth. This is the only place where block spawning gives unlimited climbing, and the water's surface is the limit. Over deep water, floating blocks are the only things one can stand on.

Carrying something dense makes the player sink. Until the swim drive, carrying something dense is the player's only way down through water. Some places act as gates that the floating block opens: flooded shafts, and deep pools that the player can fall into but can't climb out of.

### Upgrade: swim drive

The swim drive is an upgrade that comes late. With it, the player's drive pushes underwater in whatever direction is held. The top speed results from the drive working against the water's drag, just as on land.

The floating block can only move the player upward through water. The swim drive moves the player downward and in every other direction.

## World change: activate rocket robots

This change is still to be designed.

## Hovering platforms

Where hovering platforms appear in the progression is not yet decided.

A platform goes back and forth between two points along a straight line. The line may point in any direction, and it is set in LDtk. (`025 §1.1`) The platform reverses shortly before reaching either end. It also reverses when something, such as the player, stops it along the way. It pushes against the player instead of bouncing off, until it stalls. (`025 §3.1`, `§5.2`) Nothing carries a platform, so it slides off the player's head. (`025 §5.1`)

Thrust cancels the platform's own weight. Thrust also drives it along its line and holds it on the line. This thrust is limited to half the platform's weight. So it accelerates alike in all directions. Enough weight overpowers it, so that it sinks or is unable to rise. (`025 §2.1`, `§2.2`) Under a load, it sags in proportion to the weight carried. It dips when something lands on it.

While a phase grab holds a platform, the platform still cancels its own weight, drives along its line and keeps itself on it, under the same limits. (`025 §2.6`, `113 §1.1`)

Puzzle use: a platform can be lowered for a while by dropping something heavy on it, or by adding one or two riders.

## Ideas

All of these are only possibilities.

Upgrade ideas are phasing through some kinds of static tiles, phasing through closed doors, and increases to maximum health. A late-game upgrade idea is phasing through any static tile, but only over a distance of about 1 tile. That would not work if the player would end up inside a static tile. It could be optional, unlocking other collectibles and making the final escape sequence easier. Levels would need to be designed with it in mind from the start.

A downward thrust is an ability idea. Its input would be a new button or key, or down together with jump. Its uses would be jumping lower, walking underwater, pushing platforms down, slowing robots that are carrying the player, pushing heavy buttons, falling faster, and hitting harder on impact.

Collectible ideas are small items related to the story, and NPCs to rescue. Such NPCs could be the player's size, with the player able to rescue their main circuit boards. Another collectible idea is options for reskinning. The idea is that one or a few of the skins affect gameplay. Two such skins are posed as questions: a reflective skin that bounces lasers, and a skin that makes the player heavier. A wearable fedora is also a collectible idea.

## Open questions

Should a hazard damage an invulnerable player? For now it doesn't, so that invulnerability can be tested in play. The lean is that it eventually will, so that where a hazard respawn is placed never depends on how long invulnerability lasts (`080 §3.8`). Playtesting should also check the tuning of health, healing, what counts as standing still, the freeze and invulnerability.

Should the grab stop the pair from falling, so that a long aim costs no height? The leaning is no. It would also stop a falling target, and a cancel would have to restore the fall. (`113 §1.2`)

Playtesting should check these tuning values (issue #61): the 0.5-tile reach beyond half the player's diagonal; the 0.5-tile offset used to choose a target; and the 4 ticks for which a released direction still counts. (`015 §5.22`, `018 §3.1`, `115 §1.3`)

Should the player be able to grab a target through a wall 1 tile thick? Shortening the reach to 0.4 tiles would prevent it. (`115 §1.6`)

Should cancelling a phase be a mechanic in its own right? A cancel leaves the player with the velocity that the grab gave, which is the average of the pair's, weighted by mass. So the player can take on most of the speed of something heavy and fast. Idea: use this with fast travel, such as a vessel that moves through the world very quickly. (`115 §2.1`)

What does a throw look like (issue #62)? The leaning is that space is pinched around the player and the target for a short time, and possibly ripples out. The effects of several throws may overlap, since a throw has no cooldown. (`115 §2.2`)

Releasing a diagonal can phase in a direction adjacent to the intended one. So can a stick that passes through neighbouring directions on its way back to center. (`018 §3.2`)

Should heavy or immovable targets give the player a faster launch? That would give bigger launches off turrets in general, and would make an upward phase off a robot stronger than a sideways one.

Should dead NPCs stay as objects that can be stood on and phased through? Phasing through a hovering platform throws the platform and leaves behind whoever rides it. That behaviour is built, because [characters.md](characters.md) says that every NPC can be phased through, but that is only a leaning. (`015 §1.3`)

Will boost return in any form? Neither damage nor swimming needs it any more. A version of boost that tops up the player's speed and that bounces is parked on the branch `boost-ability`. (`023 §3.3`)

Should the spawned block appear at rest, or moving as the player moves? (`023 §2.3`) Play is to decide. Playtesting should check the 1.5-second cooldown and the block's mass of 1. (`023 §1.3`, `§2.5`)

How to isolate puzzles from the block is open. Idea: make the block wider than one tile, so it can't enter a one-tile shaft, and require room for spawning it. (`023 §3.1`) Idea: lasers that destroy the block when it crosses them, although a clever player may find a way around that. (`023 §3.2`)

How the block talks and what it says is open. The block accepts whatever life throws at it, or whatever throws it at life. Spawning the block raises a cue, for anything that reacts to it. (`023 §1.5`)

Is the mirror an upgrade, or does the block reflect lasers from the beginning?

Is sleep in the game at all? How to limit it, so that putting all the robots in a room to sleep first isn't rewarded, is also open. Options: the target robot must not be attacking the player, so the player approaches from behind or while the robot is distracted; some robots refuse, perhaps because the majority's hierarchy forbids them; or the sleep wears off. Where sleep falls in the progression is open.

Playtesting should check the tuning of the hovering platform's drive (top speed, gain and braking) and of its stall. (`025 §2.3`, `§5.2`) Mass and the thrust caps already scale with the platform's width, with no `Width` field. The caps are the weight of `PlatformCapacityPerTile` times the width, under unscaled gravity. (`025 §2.2`)

Can robot lasers be designed so that they naturally add traversal options, beyond block breaking and switch activation? Do the other blocks float? Floating depends on volume rather than mass, so a block with the size and mass of the spawned block would float too. The options are:

- all blocks float, which makes them usable as rafts and lifts, and makes "only blocks float" a rule around which rooms are built;
- other blocks are denser, which loses the one-tile jump while carrying one at mass 1, unless they are smaller as well;
- only the spawned block has buoyancy, which makes it a special case.

How phase behaves underwater, where drag shortens every throw, is open. Do currents, for example below waterfalls, push floating things, which would matter for rafts? Does water weaken lasers in addition to bending them? It is probably unimportant, but might offer a puzzle.

What, apart from abilities, world changes and water, plays the role of doors and keys? The options are real doors and keys, or quests. The examples given for quests are "hack A in section B before you can get into C in section D" and "destroy a haywire defense before a door opens".

Which single additional ability would interact most interestingly with all of the above is open.

Whether what the player carries should cross with it is open. For now, the player drops it, because anything that rests on the player's head counts as carried, so carrying it across would often move things that the user didn't mean to move. A redesign of carrying could reconsider this. (`101 §1.3`)

Why no other character crosses is open. The plan is to write several explanations as dialogue, and compare them. (`101 §4.1`)
