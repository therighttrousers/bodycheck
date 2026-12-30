# Movement

Relevant decision records:
- [000: Initial design](../decision-records/000-initial-design.md)
- [001: Godot's 3D physics engine](../decision-records/001-godot-3d-physics.md)
- [005: Jolt's joint motors for traction](../decision-records/005-jolt-motors-for-traction.md)
- [007: Running over one-tile gaps is not a design goal](../decision-records/007-one-tile-gaps.md)
- [015: The phase ability](../decision-records/015-phase.md)
- [018: Game time and real time](../decision-records/018-game-and-real-time.md)
- [019: Carrying blocks on walkers](../decision-records/019-carrying-blocks.md)
- [022: Actions at the end of a tick](../decision-records/022-end-of-tick-actions.md)
- [024: Playtesting feedback](../decision-records/024-playtesting-feedback.md)
- [025: Platforms that move along any line](../decision-records/025-platforms-on-any-line.md)
- [026: A carrier's drive doesn't grow with its load](../decision-records/026-carrying-drive.md)
- [027: Engine friction for walkers and carrying](../decision-records/027-engine-friction.md)
- [028: Continuous detection against walls](../decision-records/028-continuous-detection-against-walls.md)
- [030: Gameplay speed](../decision-records/030-gameplay-speed.md)
- [032: Player-only situational friction](../decision-records/032-player-only-situational-friction.md)
- [033: Corner correction](../decision-records/033-corner-correction.md)
- [071: Every engine step follows a played turn](../decision-records/071-every-step-follows-a-played-turn.md)
- [078: Tile colliders as one surface mesh](../decision-records/078-tile-surface-mesh.md)
- [084: Blocks in tunnels, and spike leniency](../decision-records/084-blocks-in-tunnels-and-spike-leniency.md)
- [086: Stopping a jump's rise when jump is let go of](../decision-records/086-stopping-a-jump-on-release.md)
- [101: A second strip to play in](../decision-records/101-two-strips.md)
- [109: Doors that stick](../decision-records/109-door-drive.md)
- [113: Gravity while aiming a phase](../decision-records/113-gravity-while-aiming.md)
- [114: The phase's speed and a block's mass](../decision-records/114-phase-speed-and-block-mass.md)

## Player movement

Quantities still being tuned, such as speeds and forces, are described by comparison. Distances in tiles and angles are design goals. The player is 0.8 tiles wide and 1.8 tall.

### Running

Input sets a direction and, on a stick, how hard to drive. Drive fades as the player nears top speed in the direction of input, and it is zero at top speed and beyond. So drive never slows a player that something else has made faster. Running settles just under top speed, where drive balances drag, and gets most of the way there quickly.

Drive against the direction of travel is braking. Braking is stronger than drive along the direction of travel, mostly for precision landings and quick turns. Braking is what the player does. Reversing, which means changing direction, is where braking leads if the player keeps braking past a stop.

On the ground, drive is traction (see [below](#ground-contact-friction-and-traction)). A player that is idle, or driving against its direction of travel, also brakes with ground friction. That friction is stronger than forward drive. Friction stops the player and never reverses it. While braking, friction at most stops the player within the tick. Only the drive pushes the player on past zero (`019 §4.8`, `027 §2.1`).

Drive is the player's legs, and does not grow with what the player carries. So carrying slows the player as the stack's mass dictates. Only the player's grip grows with the load (`026 §1.2`).

Drive in the air is much weaker than on the ground. There is no friction in the air.

### Jumping

Rationale: decision record `000 §1.8`.

A jump is an upward impulse when jump is pressed, followed by an upward thrust for as long as jump is held, up to a limit. Letting go ends the thrust, and pressing again doesn't restart it (`086 §1.7`). Letting go before the apex also stops the rise, by cancelling the player's upward velocity, but not until the player has risen `PlayerJumpMinHeight`, which is 1 tile (`086 §1.6`, `§1.8`, `§1.11`). So the player controls the jump's height by how long jump is held. The thrust is a little weaker than gravity. Thrust ends early if the player stops rising, for example at a ceiling.

A tap gives the lowest jump, and holding gives the highest. The lowest jump clears a ledge 1 tile up but not 2. The highest jump clears 4 tiles but not 5. The highest jump aims at the middle of its range, which leaves room to spare at the ledge and no temptation to try the next one. The feet rise about 1.1 tiles for the lowest jump and about 4.5 for the highest (measured 1.09 and 4.50). The lowest jump rises slightly more than the minimum height, because the rise stops on the first tick that reaches the minimum (`086 §1.8`).

Jump speed is about top speed, so a jump at full running speed starts at about 45 degrees. If jump is held, the angle stays within 3 degrees of 45 for as long as thrust lasts.

Jump acts on a press only, so holding it through a landing does not jump again. There is no jump in the air. The engine still reports the floor contact for one step after a jump, when the player has already left the ground. The player's controller doesn't count that contact as ground, so it doesn't refresh coyote time, and a press just after a jump doesn't jump again (`086 §2.2`). A press in the air a few ticks before landing jumps on landing; this is jump buffering. If jump has been let go of by then, the jump is a tap. The impulse and the thrust push down with equal force on what the player stands on.

### Edges and gaps

For a few ticks after moving off an edge without jumping, the player can still jump. This is coyote time. During those ticks it also drives as on the ground, and a coyote jump is as high as a jump from the ground.

Jump thrust runs on game time, so the slowdown before a phase, and a lower gameplay speed, stretch the thrust. A jump therefore rises as high at any speed. Thrust is tuned in game seconds. A tick that the thrust's time covers only partly gets only that part of the thrust, so the thrust adds the same speed whatever the length of the ticks. The highest jump rises 4.50 tiles at speed 1, and 4.58 at speed 0.5, where shorter steps integrate the rise more closely (`030 §4.5`).

A jump from ground that is rising goes higher. A block tips up like a seesaw under a player who runs across it, and a jump from it then rises up to 5.4 tiles. That puts the player's feet up to 6.7 tiles above the floor that the block is on, so a ledge 6 tiles up near a block does not stop the player (`114 §1.2`).

Coyote time and jump buffering measure the player's reactions, so they run on real time. They are tuned in ticks at 60 per second, and always last exactly that many ticks (`018 §1.1`, `§2.1`, `030 §2.4`, `§2.6`).

1-tile gaps do not belong on running paths, because at any speed a running player may cross one or catch on its far edge and fall in, depending on where the ticks land (`007 §1.1`, `§1.2`).

Jumping up through a 1-tile gap does not need perfect alignment. The player has 0.2 tiles of slack in such a gap, and upward corner correction, described below, adds to that slack on each side.

### Corner correction

Rationale: decision record `033`.

A player that would bump the corner of a tile in this tick's step is nudged round it, so that it does not bump (`033 §1.1`, `§6.3`). Upward correction nudges a player rising into the bottom of a tile sideways, by up to `PlayerUpwardCornerCorrection`. Forward correction nudges a player moving sideways into the side of a tile up or down, by up to `PlayerForwardCornerCorrection`. Forward correction is what lets the player run over 1-tile gaps in a floor, up low steps, and onto a step its jump falls just short of (`033 §6.1`). Forward correction is tried only if upward correction did not nudge.

The bump is predicted before the engine's step, from the velocity predicted for the step. The predicted velocity is the velocity as of the last step, plus this tick's changes from the jump impulse or thrust, run drive, gravity and drag. The engine shows those changes only after its step. Because the bump is predicted and corrected ahead of the step, nothing is lost: velocity and thrust go on as they were. The drive, the jump and its thrust also move what the player carries directly, so their changes in velocity count the carried mass (`033 §1.1`, `§6.2`).

A bump counts only when the first tile the player's box would meet along that velocity is met on the face being corrected round (`033 §6.3`, `§6.5`). The face is the tile's bottom for upward correction, and its side for forward correction. The look ahead is at least 0.02 tiles.

A nudge is taken only if, from the nudged place, the player can make the whole step's motion along the velocity. Nudges are tried in quarter pixels, smallest first. A nudge is tried only to a side that the velocity does not lean away from by more than `PlayerUpwardCornerCorrectionAngle` or `PlayerForwardCornerCorrectionAngle`. Forward correction's angle is small, so that the player runs over 1-tile gaps but falls into 2-tile gaps (`033 §4.2`, `§4.4`, `§6.1`, `§6.3`).

The engine gives a contact to a corner that starts a step within its speculative contact distance, 0.02 tiles. That contact knocks the player away from the corner, so a corner the player would only pass within that distance of counts as a bump. To catch that case, the predicting cast is widened across the motion by that distance plus some slack, on each side as far as there is room (`033 §4.1`). Only tiles are checked, which is an approximation (`033 §6.6`).

What the player carries, meaning the entities on its head that can be carried, is moved by the same nudge. Carried entities move through entities but slide along tiles. What the carried entities carry in turn is not moved. If a nudge goes into any other body, the engine is left to push the two apart (`033 §6.6`).

The nudge is made after the entity steps, like a phase's moves. It is drawn interpolated, as a slide. Corrections can chain, one per tick (`033 §1.6`, `§1.7`).

`CornerCorrectionAction` receives any entity's velocity, so anything, even a flying entity, can use it, with its own `CornerCorrectionTuning` (`033 §4.3`, `035 §9.1`). With collisions showing (F4), the last correction is drawn for a second, as a line from where the player was to where it was nudged (`033 §6.8`).

## Physics engine

Rationale: decision record `001`. Bodies are simulated by Jolt, Godot's 3D physics engine. Each body is an `Entity`, a `RigidBody3D` with a box shape. Movement along Z and rotation are locked, except that a block can rotate about Z. The world has two strips, one tile apart along Z: the foreground at Z = 0 and the background at Z = -1. Each has its own tiles. Doors and platforms span both strips (`101 §2.3`). The bodies of lampflies and background props are in the background, and are solid there (`101 §2.5`). A sleeping robot's body is in the background, and the robot is moved to Z = 0 as it wakes (`100 §2.1`, `§2.2`).

The player is not a `CharacterBody3D`, because that kind of body has no mass and cannot be pushed (`001 §1.1`). A walker is a `WalkerEntity`, which is the player or a robot. A walker moves itself with its controller's traction, described below (`001 §2.1`). The player is a `PlayerEntity`. It is the one body whose friction changes with what it touches and does. It grips what it stands on at its ground coefficient, which it has only on the ground, so it slides along walls in the air (`027 §1.2`, `032 §1.1`).

No body uses continuous collision detection, because it stopped fast walkers against what they touched (`028`). Every other body uses the engine's friction at its own coefficient, all the time (`032 §1.2`). Those bodies include robots, blocks, which have no controller and are only pushed, carried and stood on, and hovering platforms, so that what rests on them is carried.

Tiles have friction 0.5 by default (the feature `TileDefaultFriction`). The player's ground coefficient is rough, so that it wins over the tiles' and a block's coefficients, as described below (`027 §1.5`). Bounce is 0 on everything. Drag is the game's own force, not the engine's damping, because the engine's damping gives lower jumps under the same tuning (`005 §2.1`).

The solid tiles are one static body, whose shape is one concave mesh of the tiles' exposed faces. Each flat wall, floor or ceiling is one rectangle of the mesh, so that no seam can catch a body (`078 §1.2`). A body inside tiles isn't pushed out (`078 §1.3`).

Bodies are on physics layers: tiles on the static layer, blocks, lampflies and background props on the prop layer, and the player, robots and platforms on the character layer. Doors are on the character layer too, and there is also a door-stop layer. Not every entity collides with all three layers. A door's mask leaves out tiles and includes door stops, which only doors collide with. So, apart from doors and door stops, the layers change nothing about what collides yet. The layers let queries choose what they see. See [Core's physics layers](../../src/BodyCheck.Core/architecture.md#physics-layers).

Four project settings make contacts exact and corners sharp (`001 §1.3`):
- collision margin fraction 0.005;
- penetration slop 0;
- continuous collision detection's maximum penetration 0;
- 60 physics ticks per second.

The continuous detection setting has no effect while nothing uses continuous detection (`028`).

Once per tick, before the engine's step, the world (`WorldNode`) steps every entity. An entity's step does these in order:
1. Its motors are switched off.
2. Its carrier steadies it.
3. Its controller runs.
4. Its drag is applied.

After the entity steps, the player sets its friction for this tick's step (`005 §3.3`, `019 §4.1`, `027 §1.6`).

A controller pushes its entity with the engine's own forces and impulses. A walker's controller also uses traction, described below. A motor earns its place when its target speed binds, as in braking or resisting pushes, or when its push must land on another body. Otherwise a plain force does the same with less. So a platform moves itself with forces. One force cancels its weight. One is a drive along its line toward a target speed. The target speed falls near the end of the line, but the braking curve aims past the end, so the platform is still moving when it turns around, a short distance before the end. One is a critically damped PD controller of the game's own, which keeps the platform to its line and sags under a rider. The drive and the hold are capped, so that enough load overpowers them (`005 §3.6`, `025 §2.1`, `§2.3`).

A controller sees the world as of the engine's last step. Neither the forces nor the impulses applied this tick show in any entity's velocity until the next step. So what a controller decides does not depend on the order in which entities are stepped (`005 §3.4`).

A move through other entities, such as a phase's, waits until every entity has been stepped, and happens before the engine's step. This keeps the move from showing to controllers stepped later in the same tick. The controller defers the move with `IDefer.RunAfterEntitySteps`. The world runs it once it has stepped every entity, whether the game is playing or paused for a controller (`022 §2.1`). The move sweeps the body toward its destination against tiles only, sliding along any it meets, and the engine's step is left to push apart whatever ends up overlapping. The move resets physics interpolation, so the body is not drawn sliding to its destination, unless the move is short, as a corner correction's is (`015 §4.2`, `§5.21`, `033 §6.6`).

On the tick a phase is made, the contacts are from before the move, so the player's controller neither runs nor jumps on that tick. The phase clears the player's coyote time and buffered jump (`015 §5.21`). By the next tick, the engine has stepped from where the bodies went (`022 §3.1`). A phase is always made on a tick of play: one released while the game is paused for the aim is made on the next tick (`071 §2.1`). An entity asked to move through entities has no motors in this tick's step, but its friction for that step is still based on where it stood before the move (`019 §4.2`).

Gravity is set in one place: the project setting `physics/3d/default_gravity`. The tests run under that setting too. Core reads it as `Constants.Gravity`, for what needs gravity without the gravity scale (`025 §2.2`). An entity's weight uses the engine's figure for the gravity on it, which includes its gravity scale.

## Ground contact, friction and traction

Rationale: decision records `000 §2.2`, `000 §2.5`, `001 §2.1`, `005`, `019`, `027` and `032`. Friction is the engine's. Every body except the player has its own coefficient all the time. Friction will be wrong in some situation whatever the rule, so only the player's friction changes with its situation, since the player has the most reason for it to (`032`).

Each tick, after the player steps, it sets its coefficient for this tick's step from what it touched during the last step (`027 §1`, `§1.6`). On the ground, unless it slips, the player has its ground coefficient. That coefficient is rough, so that it wins over what the player stands on, whether tiles or a body (`027 §1.5`). In the air, or while it slips, the player has its engine friction, 0, so that it slides along walls (`027 §1.2`). Touching something at its side does not change the player's friction on the ground (`032 §1.6`).

The engine uses the smaller of two bodies' coefficients. If one is rough, the rough one wins. Of two rough ones, the larger wins. This is because Godot passes a rough coefficient to Jolt as negative, and Jolt takes the absolute value of the smaller. The engine multiplies the coefficient by the contact's normal force, so a grip grows with what is stacked above, and a landing's impact comes with friction (`027 §1.4`).

A body's coefficient is the same for all its contacts. So the player on the ground grips a wall it touches as well as the floor, at its ground coefficient. It grips a door in the same way, so a door's drive must be strong enough to lift the player and what it carries (`109 §1.1`). What stands on the player grips it at the player's coefficient while that is rough. The player's friction is set whether or not its controller runs. Its ground coefficient is its body's tuning, which reads it from the features (`019 §4.5`, `§6.1`, `032 §3.2`).

The player's controller may let the player slip, with `PlayerEntity.SlipAfterEntitySteps`. A slipping player's coefficient is 0 for this tick's step, so that only its traction moves it against its support. A slip lasts one tick. `RunAction.Apply` says when to slip while running, and the controller also slips during a phase, as described below. Robots do not slip (`032 §1.3`, `§3.3`).

Traction is the motor of a joint between a walker and what it stands on, or the world when it stands on tiles. This joint is the grip. The walker owns the joint, so that the joint lives as long as the walker does (`005 §1.1`, `019 §1.2`). The joint has every limit off, so that its only effect is its motor. The motor acts along X, at the contact with what the walker stands on. The joint is anchored again whenever what the walker stands on changes, or the contact is more than 0.05 tiles above or below the joint (`019 §2.2`, `§4.6`).

A joint's motor pushes along the axes of what the entity stands on, at the entity's point of the joint. That point is fixed in the entity when Godot builds the engine's joint, and Godot builds that joint only when a node path changes to a new value. So `Joints.Anchor` puts the joint where it should act, level, and clears both node paths before setting them (`019 §2.2`).

`ApplyTraction` sets the grip's target speed to top speed in the direction of drive, and sets the grip's limit to the drive (`027 §2.1`). An idle walker calls nothing, and brakes with its friction. `RunAction.Apply` returns whether the walker should slip, and the player's controller acts on that. A player driving the way it is already going slips, so that friction does not fight its drive. A braking player does not slip. Its friction helps to stop it, and braking ends at zero speed relative to its support, with no slip. Only the drive pushes it on past zero (`019 §4.8`).

A jumping player slips, whichever way it drives, so that the jump leaves with the player's speed. This includes a buffered jump on landing (`019 §6.5`). A player driving into something it touches at its side counts as driving, not braking, whatever its speed against its support. So it slips, and does not grip what it pushes against (`027 §6`). A player aiming or throwing a phase slips too, so that its friction does not hold back the pair or the throw (`113 §1.3`).

A motor's push lasts one tick, like a force. An entity switches its motors off at the start of its step, before its carrier steadies it and its controller runs. In the air the grip is off. The engine solves the motors and friction together with the tick's contacts, so they take account of every force on the body, and of what other bodies do to it in the same tick.

A character's speed is measured relative to what it stands on, whether tiles or another body. Traction and friction push back with equal force on the body underneath. Tiles receive that force without moving. An idle character on a moving body stays exactly where it stands. It leaves with that body's velocity when it jumps or walks off. Jumps from a body are as high as jumps from tiles. In the air there is no traction. Air drive is a plain force with nothing pushing back.

When what an entity stands on is freed, the entity's motors are off from the next tick (`019 §3.3`).

## Carrying

Rationale: decision records `019`, `027` and `032`. Nothing has a carrying coefficient. Whatever stands on a body grips it as any two bodies grip, so anything can carry anything, as a platform carries what rests on it (`032 §1.7`, `§2.1`).

While the player is idle or braking, what it carries grips its head at the player's rough ground coefficient. While the player slips, driving or jumping, or is in the air, what it carries grips at its own coefficient against the player's 0, which means not at all (`032 §2.2`, `§2.3`). A body whose tuning says it cannot be carried is not steadied, as described below. The player cannot be carried, so that it can run off the top of a robot going the other way. A platform cannot be carried either (`025 §5.1`, `027 §1.7`, `032 §2.4`).

The player steadies what it carries, like a hand held up behind its head. Steadying is a joint's motor at the carried body's center, which matches the center's speed to the player's with a limited force. It is what keeps a block on while the player runs, since friction then cannot. The same joint's angular motor turns the carried body toward level, to the nearest quarter turn, with a limited torque, so that a block caught tilted settles flat. The player lets go once the carried body's center is past the side of its head, so a block mostly off the head tips off it (`019 §5.1`, `§5.2`, `032 §2.2`).

Nothing is steadied while its carrier is in the air, so that jumping or falling can drop what is carried (`027 §5.4`). The steadying force is below the player's drive. This is so that the lip of a tunnel 2 tiles high, pushing back on a block, cannot stop the player. The force is enough to catch a block that lands on the running player's head 5 tiles per second slower than the player.

A block stays on through running, starting and stopping. It comes off when the player reverses hard. It comes off when the player jumps from idle to the side, or reverses in the air, since in free fall the block barely presses on the head and friction cannot keep it there. It comes off when the player runs into a tunnel 2 tiles high, whose lip knocks the block off behind (`027 §4.3`, `§5.4`). Running off a ledge with a light block and stopping on landing may throw the block off, since it may have tipped in the air.

Robots do not steady what they carry. Only the robot's own coefficient keeps a load on, so a block slides on a robot's head only when the robot speeds up or slows down by more than that coefficient times gravity. Robots walk slowly enough that blocks stay on. A robot being indifferent to what the player drops on it fits the story (`019 §4.10`).

Moving through entities, as a phase does, leaves what the player carries where it was, to fall (`019 §3.2`). A corner correction's nudge moves what the player carries along with it (`033 §6.6`).

## NPC movement

A robot patrols only while it stands on tiles. On anything else, such as a block, a platform or another robot, it stands still. It walks one way until it stalls. A stall is its speed in the walking direction staying below `RobotStallSpeed` for `RobotStallTime`, as when something is in its way. After a stall it turns round, so it pauses briefly before every turn. It does not walk toward a side it touches, so a robot touching something on both sides stands still, facing the camera. Its first direction is right, unless it touches something there.

A robot stops at a ledge, so that it does not walk off, and it stalls and turns round there as it does at a wall. A ledge is where the tiles under the robot's leading edge drop by half a tile or more, so a robot turns at a gap or a step down of one tile. Only tiles count, so a robot also turns at a gap that a block or a platform fills. A ledge beside a robot counts as a side it touches. A robot can still be pushed off a ledge.

Each stall adds heat, `RobotStallHeat`. The robot sheds heat at a steady rate, `RobotStallCooldownRate` per second, so it overheats only if it stalls, on average, more often than that rate allows. `RobotStallMaxHeat` is how many quick stalls it tolerates. When its heat reaches `RobotStallMaxHeat`, it overheats and stands still, facing the camera, until its heat is back to 0. This keeps a robot that cannot get anywhere, such as one too loaded to move, from turning round over and over.

A robot patrols with traction, as a walker. It never slips. Its friction is its own coefficient all the time, so it drives against its friction with the floor. It drives with the same force whichever way it faces, since it does not stop or land with precision as the player does. Its friction with the floor grows with what it carries, so a loaded robot walks visibly slower: about two-thirds of its unloaded speed when carrying the player (`032 §1.2`, `§1.4`).

A robot pushes one block slowly. It stalls against two blocks, in a row or stacked, since what it pushes adds its friction with the floor to the robot's own.

A robot is easy for the player to push. A robot facing the player stops to target it, and resists with a block's coefficient on half a block's mass. A robot facing away drives the way the player pushes (`032 §1.5`). Sprinting off a patrolling robot does not stall it.

A robot that walks into an idle player pushes the player a little before it stalls and turns round. The push is small, because the player's braking grip is far stronger than the robot's drive. It can still move a player who stands at a ledge off it.

A robot that takes part in a cutscene, such as a dialogue about it, stops patrolling until the cutscene ends. ([dialogue.md](dialogue.md#the-game-while-dialogue-plays))

## Open questions

- `PlayerJumpStopOnRelease` was meant to be short-lived. When to remove the flag, and revisit the tests that set it, is open (`086`, Context).
- Corner correction: how far it should reach, starting at 0.25 tiles either way, against Celeste's equivalent of 0.4 upward (`033 §2.4`, `§4.4`, `§5.1`, `§6.1`).
- Corner correction: how lax its angles should be, currently 30 degrees upward and 10 forward (`033 §2.4`, `§4.4`, `§5.1`, `§6.1`).
- Predicting the velocity leaves out friction while the player brakes or is idle, and leaves out what a carried body carries (`033 §6.2`).
- The cast for a player rising against a wall is not widened into the wall, so a seam in the wall's face, where boxes stack, can still bump the player (`033 §4.1`).
- A comb-shaped floor (1-tile gaps back to back) is crossed every time at full speed and at half speed, with forward corner correction (`033 §6.7`). Open: whether a comb is still wanted as a puzzle and, if so, at what speed it should fail (`007 §1.3`).
- Landing on a ledge is unreliable. With an overhang of 0.16 tiles or less and a fall of under about 3 tiles, the player in most cases sinks past the corner and is eased out sideways. Longer falls land, except with the smallest overhangs (0.02 tiles or less), which continuous detection used to catch (`028 §3.2`).
- Not yet tried for ledge landing: more physics ticks per second; a cap on falling speed; the game's own downward sweep before the step (`001 §1.3`).
- The player can land on a seam partway down a vertical wall. Boxes cannot avoid this. A candidate fix is one concave mesh made of the exposed tile faces (`001 §1.2`).
- Bodies at rest against each other do not overlap. When two moving bodies meet, they overlap for a tick or two: by up to 0.15 tiles when the player runs into a robot at top speed. A block that the player runs into a wall sinks into it by up to 0.12 tiles, and the two press apart over up to 11 ticks (`114 §1.3`). The engine tests collisions between moving bodies once per tick, with no continuous detection (`028`). Open: is that acceptable, given the principle that player and NPCs cannot occupy the same space?
- A block on a platform stays on over 30 seconds of patrolling, but nothing guarantees this for other speeds and sizes. That was measured when a wall stopped the platform dead at each end, where the block slid. Platforms now slow to turn around before the end of their line (`025 §3.2`).
- Body stability and simulation time under the current settings are to be watched over longer testing.
- A block stacked on a carried block grips it at their own coefficients, no longer the carrier's. So tall stacks, held by motors only at the bottom, may be less stable than they were. This is assumed fine, to be checked by playing (`027 §5.1`, `032 §2.5`).
- The player on the ground grips a wall it touches at its ground coefficient. Driving into the wall, the player slips (`027 §6`). But a player pressed into a wall by something else, such as a robot, while riding a platform past the wall, would keep the platform from moving on. This has not been seen in play yet. Zero friction at a side contact would fix it, but would take away the player's footing whenever anything touches its side (`032 §1.6`).
- An idle rider on a platform ended 30 seconds 0.04 tiles from where it stood, having slid up to 0.19 each time a wall stopped the platform dead. The project's own traction stage ended within 0.003. This was not investigated (`005 §1.3`), and has not been measured again since platforms slow to turn around (`025 §3.2`).
- Traction is one use of a joint motor: along X, against what the entity stands on, while it is on the ground. Grip on other axes, against other anchors and with other gates is wanted, for more ways to cheat physics than walking and running. What the joint offers, and where it stops, is in `005 §3.7`. Every entity's joints are its own (`019 §1.2`).
- Open: how the player drops what it carries (`019 §5.3`). Now it drops by reversing hard. Now it also drops by jumping from idle to the side, or reversing in the air, since nothing is steadied in the air and what is carried has no grip on the player there (`027 §5.4`, `032 §2.3`). Now it also drops by running into a tunnel 2 tiles high. Still on the table: an input that lets go; phase. This is to be talked over with the playtester once they have played the game as it is and made puzzles.
- A block can be left tipped on the player's head, and kept there, after a reversal at speed. Friction at its base keeps its corner to the head and steadying keeps its center; turning about the center would move the corner, so the leveling torque cannot turn it. Friction at the base is now 0 while the player slips, and the player's ground coefficient while it brakes (`032 §2.2`). The tipped block has not been checked since.
- Not yet checked by playing since carrying stopped boosting the drive (`026 §2.1`, `§2.2`): that a loaded player no longer shoves a platform. Also not yet checked: how carrying feels at the slower speed; if it is too slow, the drive needs retuning.
- Open: how carrying through a jump feels, now that what is carried has no grip on the player in the air. If it drops too easily, the options are to steady in the air too, or to give the player a coefficient in the air, which would grip a ceiling the player bumps (`032 §2.3`).
- The steadying force, 60, is close to the player's drive, 67.5. So a block caught by a tunnel's lip may slow the player a lot until the block's center is past the player's side. This has not been checked (`032 §2.2`).
- Open: whether puzzles need a robot to push one block but stall against two. To be found by playtesting.
- A block is hard to push through a tunnel one tile high. Where there is a drop just past the tunnel's mouth, the block tips over the edge and its corner jams against the ceiling. It has also stuck at a mouth with no drop. Blocks stay a full tile, and rules that keep a block level are ruled out (`084 §1.1`, `§1.2`). Not yet tried: rounded or bevelled corners on the block's collider, and corner correction for blocks. Neither makes room for a block to tip inside the tunnel (`084 §1.4`).
- What a motor costs, for a body that has one on every tick, is unmeasured. Building a joint again costs about 17 microseconds (`019 §3.3`, `§3.4`).
- Surfaces such as ice will need their own rule. The player's rough ground coefficient wins over any surface that is not rough, and of two rough ones the larger wins. So a slippery surface cannot win over the player's grip as friction works now (`019 §1.4`, `027 §1.5`).
- Open: what stops the player for about a second after it lands fast on a platform that is nearly still. Turning continuous detection off fixed it, and no test has reproduced it (`028 §2.3`, `§3.4`). If continuous detection is ever used again, this and the freezes of `028` need checking first.
