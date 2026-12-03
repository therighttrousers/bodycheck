# 015: The phase ability

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event, on 2026-10-18, was the start of work on issue #5, "Design/implement the phase ability". According to the design ([progression.md](../designs/progression.md#ability-phase)), the player teleports to the other side of an object, and the player's momentum is replaced by a fixed magnitude, in one of eight directions that input chooses. The player's position is replaced too: it is a fixed distance from the object's center, in the direction of the new momentum. A movable object is thrown the opposite way, and lighter objects are thrown farther. [characters.md](../designs/characters.md) says every NPC can be phased through.

These questions are open in progression.md:

- What momentum the target gets (to be decided by trying both options).
- What happens when the destination is blocked.
- What phasing straight down through a grounded target is for.
- Whether heavy or immovable targets launch the player faster.
- Whether dead NPCs can be phased through.
- Whether platforms can be phased through.

Goals:

- A phase that the player can use for traversal, and to throw robots, blocks and platforms.
- The phase is to work in every test room and the LDtk world.
- Both options for the target's momentum are there to try.
- A test room for trying phase.

Anti-goals:

- Visual or sound effects.
- Animation.
- Damage.
- Stun.
- Turrets.
- Dead NPCs.
- NPCs that phase.

The record was closed on 2026-10-18. Outcomes are in [progression.md](../designs/progression.md#ability-phase), [movement.md](../designs/movement.md), [architecture.md](../designs/architecture.md) and [rendering.md](../designs/rendering.md), and unresolved items are in progression.md's open questions. Tuning is issue #61, as are the choices to be made by playing (§1.3, §3.2, §5.3). Effects (§5.4, §5.7, §2.3) are issue #62.

## 1. Using it

- [x] 1.1 Which input phases?

  Decision (Neil): as leaning. Phase is a new action, `phase`, which acts on a press only, as jump does: holding it doesn't phase again. Leaning (Claude): Left Shift and J on the keyboard, and X (the west face button) on a gamepad.

  Changed (Neil), because Left Shift, pressed many times in a row, brought up Windows' offer to turn on Sticky Keys: jump, phase and boost are now on three keys under each hand. For the right hand they are J, K and L, used with the arrow keys; for the left, C, X and Z, used with W, A, S and D. On a gamepad they are A, X and the right trigger.

- [x] 1.2 Which entity is the target?

  Options:

  - (a) Only an entity that the player touches.
  - (b) The nearest entity whose box is within a gap of the player's box, e.g. 1 tile.
  - (c) The nearest entity in the chosen direction, within a cone.

  Decision (Neil): (b). Leaning (Claude): (b), because the destination depends only on the target and the direction, not on where the player is, so the direction needn't also pick the target. Measuring a gap between boxes, rather than a distance between centers, treats a wide platform like a robot.

- [~] 1.3 Which kinds of entity can be phased through?

  Leaning (Claude): every kind, platforms included, as characters.md says. Phasing through a platform throws the platform and leaves its riders behind, which is puzzle material.

## 2. Where the player goes

- [x] 2.1 The direction is one of eight, taken from the horizontal and vertical inputs, with the stick's direction snapped to the nearest 45 degrees.

  The options for when no direction is held were:

  - (a) The line from the player through the target's center, snapped to eight. This is "the other side" literally.
  - (b) The way the player faces.
  - (c) No phase.

  Decision (Neil): (a). Leaning (Claude): (a). Superseded by §5.6: with no direction held, a phase is cancelled.

- [x] 2.2 The distance is fixed and measured from the target's center, as progression.md says, and is 2.5 tiles to start with. That distance clears the player's box from every entity there is, in every direction, since a robot needs 1.8 vertically and a platform needs 1.8 horizontally.

  Superseded by §5.1: the player and the target are placed as a pair, at a separation that depends on their sizes.

- [x] 2.3 When is the destination blocked, and what happens then?

  The destination is blocked when the player's box there overlaps tiles or any other entity, or when the line from the target's center to the destination crosses a tile, so that a phase never passes through a wall.

  Options for what happens when blocked:

  - (a) Nothing happens: no teleport, no change in momentum, and no throw.
  - (b) The player goes to the nearest free place.
  - (c) The player goes as far along the line as is free.

  Decision (Neil): (a). Leaning (Claude): (a), because it is predictable, while (b) and (c) can put the player somewhere it didn't aim, or back inside the target. Telling the player that a phase failed waits for effects.

  Superseded by §5.2 and §5.3: the pair slides to fit, and a phase still never crosses tiles. Superseded by §5.21: nothing blocks a phase, and it still never crosses tiles.

## 3. Momentum

- [~] 3.1 The player's new speed is fixed, 16 tiles per second to start with. Without drag, a rise from that speed would climb about 4.5 tiles, starting from 2.5 tiles above the target's center. That climb is as high as the highest jump. Measured (2026-10-18, `--probe=phase`): with drag, and drifting left, the player's feet rise about 3.6 tiles after the teleport. That rise reaches a ledge 6 tiles above the floor, starting from a robot standing on the floor, as the "Phase" room has.

  The change from the old velocity to the new one is one impulse, the player's mass times the difference between the two velocities, so momentum is still tracked.

  Changed by §5.23: the speed is 12.7 tiles per second, until goals for tuning are worked out.

- [ ] 3.2 What momentum does the target get?

  It is to be decided by trying both options, so both are built, and the player's tuning chooses between them. The two options at first:

  - (A) The opposite of the player's new momentum. Every phase throws the same.
  - (B) The opposite of the player's change in momentum. Momentum is conserved, and the throw depends on how the player was moving.

  As first built, (A) gave the target an impulse equal to the opposite of the player's new momentum, added to the target's own momentum. So the throw still depended on how the target was moving. With the grab (§5.14), it depended on how the pair was moving. Neil reported, from juggling, that the two options felt alike, and that a second phase, made after a phase and a jump, rarely sent a robot far up.

  Changed (Neil, 2026-10-19) to the two options he wants to choose between, as `PhaseThrow`:

  - `Fixed`: it replaces the momentum of both bodies with equal and opposite momentum along the phase's direction. It is easy to juggle, and predictable. It is not conserved: there is no one momentum that, added to one body and taken from the other, does the same.
  - `Conserved`: it adds equal and opposite momentum along the phase's direction to both bodies. It is conserved. Phases in a row may build speed; this is untested. It is hard to juggle, since the player has to meet a robot just before the top of the robot's rise.

  The choice is still to be made by playing, in issue #61. `Fixed` is the default.

- [x] 3.3 A phase ends a jump's thrust and coyote time.

  It was expected that contacts would be a step behind the teleport, so that for the tick after a phase the player would have to count as in the air, or else it would brake against the ground it had left. Measured (2026-10-18): contacts aren't a step behind. On the tick after a phase up from the floor, the player is already off the ground, so nothing more is needed.

  Changed by §5.21: a phase released while paused moves the bodies on the first tick of play. On that tick the contacts are from before the move, and coyote time was taken from those contacts. The controller now skips that tick.

## 4. Building it

- [x] 4.1 Where does the code go?

  Decision (Neil): as built. The controller decides whether and where to phase. The entity offers what a body can do: find the entities near it, say whether its box fits at a place, and teleport. The physics queries read the world as of the engine's last step, as everything else a controller sees does.

  Changed by §5.21: the entity finds the entities near it and moves through other entities. It no longer says whether its box fits, and it doesn't teleport.

- [x] 4.2 When does the teleport happen?

  Decision (Neil): as leaning. Setting a body's position moves it at once, so a controller stepped later in the same tick would see the player where it went. Forces and impulses are unlike this (`005 §3.4`). Leaning (Claude): the entity stores the destination until every entity has been stepped, then sets the position, before the engine's step. The purpose is that what controllers decide still doesn't depend on the order they run in.

  As built, the entity sets its position in its own `_PhysicsProcess`, which Godot runs after the room's, since the room is the entity's parent. The entity also resets physics interpolation, so the player isn't drawn sliding from where it was to where it went.

  Not tried: setting the transform from `_IntegrateForces`. Interpolation would then have to be reset after the engine's step, and nothing calls back for that.

  This is kept by §5.21, which defers the move through entities in the same way.

## 5. After playing it

Neil played the first version on 2026-10-18.

Retained after that play:

- Phasing through everything, though platforms add a lot of height and are to be watched in tuning.
- The speed.
- Horizontal phases through robots, which give the robots a big kick.
- The teleport being deferred until every entity is stepped.
- The teleport itself, since phase is to get the player past things it couldn't pass before, such as an immovable entity in its way.

Reconsidered after that play:

- What happens when there is no room for the player. This had kept phasing down through a robot from throwing the robot up, and had kept phasing diagonally down from throwing the robot into a pit.
- Where the target goes.
- How the distance is chosen.
- The jarring cut of the teleport.
- That the input choosing the direction means something else just before the phase.

Ori's bash, which inspired phase, pauses the game while its button is held and acts on release. It shows an arrow, so the player has as long as it likes to choose a direction or cancel.

- [x] 5.1 Where do the player and the target go?

  Decision (Neil): they teleport as a pair, preserving their center of mass. Afterwards both are on the line through their center of mass in the phase's direction, with the player ahead of the center of mass and the target behind it. So each moves in proportion to the other's mass: with a target twice the player's mass, the target moves a third of the way and the player two thirds. Each body also moves across that line, to meet it, unless the player was head on.

  Considered: preserving each body's position across the line, and moving it only along the line. This also preserves the center of mass, but then the result depends on where in reach the player was, and there is no one line to draw an arrow on.

  The separation along the line is what clears the two boxes in that direction, plus a gap, and is at least a minimum. With a minimum of 2.5 tiles, every entity there is gets the separation that §2.2 had. Size matters for larger entities, such as turrets.

  Changed (Neil, 2026-10-19): there is no minimum, and the separation is what clears the boxes, plus the gap of 0.5. That is 1.3 tiles sideways through a robot, and 2.3 up or down. Reasons: shorter teleports are easier on the eye, and it is one fewer setting. Phasing straight up off a robot still reaches the ledge in the "Phase" room.

- [x] 5.2 What happens when the pair doesn't fit?

  Decision (Neil): slide the pair along the line, trying the nearest slide first, as far as the separation in either direction. The center of mass then moves by the amount of the slide. Phasing down through a robot on the floor then swaps the two: the player lands where the robot stood, and the robot is put above the player and thrown up. Nothing happens only if nowhere in that range fits.

  Superseded by §5.21: nothing slides along the line, and nothing fails.

- [x] 5.3 What blocks?

  Decision (Neil): a phase never crosses tiles. Each body's box must fit where it goes, and the line from where each body is to where it goes must cross no tiles. Other entities don't block those lines. For now, other entities block where a body goes, as tiles do. Letting entities overlap and be pushed apart by the engine may do instead, but only once measured, because overlapping bodies could be pushed hard, walkers with continuous collision detection in particular.

  Superseded by §5.21: other entities don't block, and the engine pushes apart whatever overlaps. Tiles still block.

- [x] 5.4 The cut. Decision (Neil): the teleport remains instant. Continuity is for what is drawn, and comes in a later change: either an effect from start to end, or the model following the body over a few frames.

- [x] 5.5 Aiming. Decision (Neil): pressing phase with a target in reach fixes the target and pauses the game. Releasing phase fixes the direction, unpauses and phases.

  Options for how the pause works:

  - (a) The tree's pause, as the menu and the map use, with a new `GameMode`, `Phasing`, in `GameModeManager`. Whatever cares which pause it is asks the manager. Everything that moves stops, animations included. The player's controller isn't stepped then, so something that processes while paused reads the input for it. The controller doesn't set the pause itself.
  - (b) A freeze of the world's own. The world stops stepping entities and the physics space, and continues to step the player's controller. Animations continue to run.

  Leaning (Neil and Claude): (a). Decision (Neil): (a).

  As built, the phase is made on the first tick of play after the release, since nothing moves while paused. The pause starts on the tick after the press, so the world takes one more step first. With nothing pausing the game, as in tests and probes, the player aims while the world runs.

  Neil's playtest of §5.1 to §5.3 (2026-10-18): it works as decided. Phase can pick up a block, by phasing up through it, which may replace a starter ability to pick up blocks. Robots can be juggled, but the second phase's direction is hard to get right while jumping to meet the robot; aiming should help.

- [x] 5.10 How does the player's controller run during the pause for aiming?

  The question is tied to §5.5 (a): under it the controller isn't stepped, and the game would have to reach into the controller for aiming alone.

  Options:

  - (a) `GameModeManager` drives the controller's aiming directly, through methods made for that.
  - (b) Proposed by Neil: a second path for stepping, beside the normal one, which the manager drives while the world is held. The path is `GameModeManager._PhysicsProcess` → `WorldNode.StepHeld` → each `Entity.StepHeld` → the controller's own method for it. A controller requests a hold on the world through its entity. The world says whether anything holds it. The manager pauses for that, and resumes when nothing holds the world. Nothing on the path knows about phase.

  Decision (Neil): (b), with names modelled on the normal path: `WorldNode.StepPaused`, `Entity.StepPaused`, `ApplyPaused`, with `RequestsPause` and `PauseRequested`. The name "Held" was rejected, since `PlayerInput` uses it for buttons. The name "frozen" was rejected, since a `RigidBody3D` already has `Freeze`, which means something else.

  Leaning (Claude): (b). It mirrors how controllers run in play and retains everything about aiming in the controller, and the game has one call to make of the world and one question to ask of it. The method can be a default interface method that does nothing, so that only the player's controller has one. Other later uses: aiming boost, and conversations.

- [x] 5.6 Cancelling. Decision (Neil): releasing phase with no direction held cancels the phase.

- [x] 5.7 What does the player see while aiming?

  Decision (Neil): to start with, a placeholder arrow and a mark on the target, with the arrow centered on the pair's center of mass. Real effects are for a later change.

  Changed (Neil, 2026-10-19): there are two arrows from the center of mass, showing the velocity that the player and the target would each leave with if phase were released now. Under `Conserved`, these velocities differ from the direction held.

- [x] 5.8 Targeting. It is too easy to get a target in reach in some places, and too hard in others. Decision (Neil): put it off until the rest of this section is done. Taken up by §5.22.

- [x] 5.9 Order. This change contains §5.1 to §5.3, then aiming (§5.5 to §5.7) with the placeholder. Effects and targeting come in later changes.

- [x] 5.11 Found while trying the pause (2026-10-18): reach ignores tiles, so a robot on the other side of a 1-tile bump can be the target, though every phase with it would cross the bump, and fails. This is for targeting (§5.8).

  Resolved by §5.16: reach is now 0.75 tiles past the player's side and 0.25 above and below. A tile is 1 wide, so, as a result, nothing on the far side of a wall is in reach. A test checks a robot past a bump.

  What remains are targets diagonally past a tile's corner, such as a robot at the top edge of a wall 2 tiles high. There the line between centers crosses the wall, but a phase up through the robot can succeed. A check for a clear line to the target would wrongly exclude such targets, so there is no such check.

- [x] 5.12 Easing into the pause. Neil said that a sudden stop in time is jarring, and that the game should slow to the pause, over no more than a quarter of a second.

  Decision (Neil): `GameModeManager` ramps the engine's time scale in a straight line from 1 to 0 over 0.25 real seconds, in a mode of its own, `SlowingForPhase`, with the tree running and the player aiming. Then the game pauses as before. Releasing phase, or opening the menu or the map, returns to full speed at once, as Neil believes Ori does.

  Measured (2026-10-18): the time scale doesn't make physics ticks less frequent. There are still 60 ticks a second, each shorter by the scale, down to a step of 0 at the end, which the engine accepts. So input is read every tick throughout. Over the ramp the world advances about 0.125 seconds of game time.

  Changed (Neil): the slowdown is 0.5 seconds, and the time scale falls to 0.05, not 0, because at 0, now and then a cancelled phase flung something (the player, a robot, or a platform), and some of those things went out of the world. Neil saw no break in continuity when the ramp stopped at 0.1, and halved that value. He would rather avoid very small steps in general.

  Found after (2026-10-18): the cause of the flinging was the grab of §5.14, which divided its drift by the step's length. Cancelling at a time scale of 0.0001 left a platform moving at 498 tiles per second. The grab now divides by at least a full tick's length, and after the same cancel, the platform moves at 2. The floor of 0.05 stays.

  To watch: whatever counts ticks rather than time, such as coyote time and jump thrust, runs faster in game time while the game is slowed. While aiming the player neither runs nor jumps, so only a phase cancelled during the slowdown sees this.

- [x] 5.13 The pair drifts apart while the game slows down. Found by Neil: with a 0.5-second slowdown, the player phased through platforms that were about 3 tiles away by the time the game paused.

  Options:

  - (a) Leave it. Rejected.
  - (b) Freeze the player and the target during the slowdown. Against it: this stops the two bodies being watched most closely as suddenly as the pause that the slowdown is there to soften.
  - (c) A spring between the two during the slowdown. It would draw them together, which would also shorten the teleport.
  - (d) A grab: on the press, both get the velocity of their center of mass, by an impulse each, as in a perfectly inelastic collision. Momentum is conserved, and nothing is left to remove afterwards. It is the limit of a stiff, damped spring. A body that something blocks still closes in a little, such as a target on the floor with the player falling onto it. A cancelled phase leaves the pair moving together, which is a small tug on the target.
  - (e) Cancel when the target has left reach by the time of the release. Only as a backstop, since fast juggling drifts out of reach often.

  Decision (Neil): (d) to start. A spring that draws the two together is still wanted if the slowdown becomes 0.5 seconds, which is likely; the slowdown is 0.25 seconds for now.

  Later (Neil): the slowdown is 0.5 seconds (§5.12), and the grab holds every tick (§5.14).

- [x] 5.14 The grab doesn't hold. Found by Neil: when the player jumps up to a platform and aims at it, the player drops while the game slows down, since gravity still pulls on the player and the platform maintains its height. The drop is about a quarter of a tile with a 0.25-second slowdown, and a tile with 0.5 seconds. Anything else could also push one of the pair after the grab, such as a flying block.

  Decision (Neil): adjust the velocities every tick, inside `PlayerController`, so that there is no spring or joint whose lifetime must be managed.

  As built, on every tick of play while a phase is aimed, the pair get the velocity of their center of mass. They also get equal and opposite impulses that take back, over the step, how far they have drifted from where they were relative to each other at the press. The take-back is over the step, but never over less than a tick's length at full speed (see §5.12). Momentum is conserved.

  Matching velocities alone left the player 0.27 tiles low after 30 ticks beside a platform, because of what forces do within each step. With the drift taken back, the player stays within 0.05. A pull that draws the two together, if the slowdown grows (§5.13), would change the held offset over time.

- [x] 5.15 Grabbing while held. Neil: holding phase and then coming within reach of an entity grabs it, as in Ori. Unlike Ori, there is no limit on how long phase may be held first.

  As built (Neil), a phase is aimed whenever phase is held, a target is in reach, and a cooldown of 0.5 seconds since the last aim began is over. Without the cooldown, mashing phase while falling beside a platform let the player ride the platform across the screen. The cooldown counts game time, so it runs slowly while the game slows down, and not at all while paused.

  Changed (Neil, 2026-10-22, issue #77): there are two cooldowns, counted from the release rather than from the start of the aim: 0.125 seconds after a phase, so that phasing through a pile of blocks or a row of robots in quick succession is fun, and 0.25 seconds after a cancel. Mashing phase beside a falling platform still can't ride it: Neil gets two grabs on the way down at most, which is lenient toward an accidental cancel.

  Reach is 0.25 tiles, down from 1 (Neil), because with aiming paused and grabbing while held, targeting is much easier, and a nearer target is more often the intended one.

  Holding phase stops looking up and down (Neil), as moving and jumping do (`014 §1.1`).

- [x] 5.16 Choosing among targets in reach. Neil reported: running at two stacked robots with phase held grabs the top one, though the bottom one looks and feels nearer. The top robot lags a little behind the bottom one as they patrol, so the top robot's corner meets the player's head. Box to box, the top robot was 0.14 tiles away, and the bottom one 0.21.

  Decision (Neil): measure from the player's center to the nearest point of each target's box, which still treats a wide platform fairly. Reach is still measured box to box. With that measure, the top robot is 1.05 tiles away and the bottom one 0.62.

  A first try at a repro had the robots one row apart in a text room. Robots are 1.8 tiles tall, so they started overlapping, the top one was pushed off onto the floor, and there it really was nearest.

  Not enough (Neil): with the top robot 0.1 tiles farther behind, the top one is still grabbed. An aim begins on the first tick that anything is in reach, so whichever robot enters reach first wins, and the choice among targets in reach never comes into it. The top robot's corner enters reach first. Measuring reach from the center doesn't help, since the player isn't round: a robot beside the player is 0.4 tiles from the player's center, and one the player stands on is 0.9, so no one distance serves both. Measured outward along the line from the center, the corner is nearer too.

  Decision (Neil's suggestion, refined): reach has no corners. An entity is in reach if its box comes within the gap of the player's box either beside it, while overlapping the player's height, or above or below it, while overlapping the player's width. Two thin queries do this, each 0.01 tiles short of the box on the other axis, so that boxes whose edges only touch don't count. The choice among those in reach is still center to surface.

  Cost of that decision: an entity diagonally below or beside the player isn't in reach until it overlaps the player's width or height. In the "Phase" room, the robot under the bump is grabbed only once it is 0.04 tiles under the player's feet. Holding phase until the grab, as players now can, makes that easy.

  Superseded (Neil): what was missed is that measuring from the center calls for a larger reach. Choosing the nearest by center-to-surface distance, and counting as in reach those nearer than r, is the same as asking which entities a sphere of radius r around the player's center meets, because a sphere meets a box exactly when the box's nearest point is within r of the sphere's center, and every entity's box spans the plane of play. If r is more than half the player's diagonal, 0.985 tiles, everything touching the player's box is in reach, wherever it touches. So reach is a sphere, and the target is the nearest within it by center-to-surface distance; there is one measure for both reach and choice. The corner-free reach is undone.

  A sphere around a tall box reaches farther to the side than above and below: beside the player's box it reaches by r - 0.4, and above and below by r - 0.9. At r = 1, that is 0.6 tiles and 0.1, and, as a result, the robot under the bump in the "Phase" room, 0.2 tiles below the player's feet, was out of reach. The reach is 1.15 to start with. This keeps the 0.25 tiles above and below that there was before, and reaches 0.75 tiles to the side. It is for tuning.

  Neil: since the least radius is just half the player's diagonal, `PhaseReach` is what is added to that, and need only be 0 or more. `PhaseReach` is 0.165.

  The stacked robots: at r = 1.15, the bottom robot comes in reach 0.75 tiles away, and the top robot's corner only within about 0.32 tiles, so the bottom one is grabbed first even when the top one is 0.18 tiles behind it.

- [x] 5.17 Bodies of different sizes. Neil reported that running at a block, the phase sometimes fails, though it never does with a robot, and that about half the time, a platform pinned against a ceiling can't be phased through horizontally.

  The cause: the pair was placed with both centers on the line through their center of mass. For a horizontal phase, that puts both centers at the same height, which two bodies of different heights can't both stand at. For example, through a block on the floor (mass 2, half height 0.5), the center of mass is 1.63 tiles up, and the player's center needs to be at 1.9, so the player's box was 0.27 tiles into the floor. Sliding along the line can't fix that. A platform under a ceiling is the same thing upside down.

  Decision (Claude, for Neil's review): across the line, the player may be offset from the target, as far as lines up their edges on one side or the other: for a horizontal phase, from centers level to bottoms level or tops level. The offset is split by mass, as along the line, so the center of mass stays put. The nearest offset is tried first, with every slide along the line tried for each offset. For bodies of the same size the range of offset is 0, so robots are placed as before. Through a block on the floor, the offset that fits is the one with both bodies standing on the floor.

  Superseded by §5.21: the engine pushes a body out of the floor, so no offset is needed.

- [x] 5.18 What is phasing straight down for (`000 §3.2`)?

  Neil, after playing, named: juggling robots, putting robots on platforms, picking up blocks, and, while platforms can be phased through, falling through them.

- [x] 5.19 A spring for a longer slowdown (§5.13). Neil: it is not needed, since the held grab works well at 0.5 seconds. If a spring is needed, playing will show it.

- [x] 5.20 Where do the phase's rules live (Neil, 2026-10-19)?

  `PhaseAction`, in a file of its own, contains a phase being aimed and its rules: the grab, the placement, and the impulses. The player's controller begins the aim, grabs, follows the direction, settles how phase meets the other inputs, releases, and requests the pause. Vector helpers shared by Core and the game are extension members in Core's root.

- [x] 5.21 Moving through entities instead of teleporting (Neil, 2026-10-20).

  Each body moves from where it is toward where §5.1 sends it, through other entities but not through tiles. The movement is a sweep against tiles only, which slides along any tile it meets, so a body may stop short. The engine pushes apart whatever ends up overlapping. A phase never fails and never crosses a wall. There is no slide along the line (§5.2) and no offset across it (§5.17).

  This answers §5.3's question (Neil): the engine pushes apart everything that ends up overlapping, walkers included, except static bodies, which don't move. Phasing down through a robot on the floor still swaps the two: the player stops on the floor, and the engine pushes the robot up off it. Phasing sideways through a robot that is against a wall swaps them too.

  How: the engine's own move-and-collide, with the body's collision mask set to tiles only for the duration of the call. When: as in §4.2, the entity stores the destination until every entity has been stepped, and moves in its own `_PhysicsProcess`, so that what controllers decide still doesn't depend on the order they run in. The first version moved the bodies from the controller. The entity's method is `MoveThroughEntities`. Neil: it isn't a teleport, so it isn't called one.

  A phase released while paused moves on the first tick of play. On that tick the contacts are from before the move, so the player's controller neither runs nor jumps then, nor counts itself on the ground. Without this, after a phase released while paused, a jump pressed on that tick went off from the floor that the player had left.

  Cancelling a phase also ends a jump's thrust and coyote time (Neil): the aim took them, and a cancel doesn't give them back. A phase straight up or down turns the player to face the camera (Neil), which is the pose of a jump without moving.

- [x] 5.22 Targeting (§5.8), Neil.

  The target is the entity in reach whose box is nearest a point 0.5 tiles from the player's center in the direction held, rather than nearest the center itself. When no direction is held, it is nearest the center itself. So holding toward an entity favors it. Reach is unchanged (§5.16). The direction is one of eight, held past the same dead zone as the phase's direction.

- [x] 5.23 Tuning and the test room (Neil).

  The speed is *very provisionally* 12.7 tiles per second, the same as the jump's speed. The "Phase" room is wider, with a pile of blocks on the right.

  Every phase setting, the speed included, will be set from goals for what a phase achieves, as the jump's settings are set from the heights the jump clears. Neil will work the goals out by playing, with one of his kids, a Celeste expert. Until then the design docs set no goals for phase, such as the 6-tile ledge of §3.1.
