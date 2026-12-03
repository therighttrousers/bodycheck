# 024: Playtesting feedback

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-23, Neil's playtester played the game as it is, and the two talked over what to change. These are the decisions made in addressing that feedback.

## 1. Phase

- [x] 1.1 Gravity during the grab.

  While a phase is aimed, the grab holds the player and the target together, at the velocity of their center of mass (`015 §5.13`, `§5.14`). But gravity still pulled on them, so the pair fell during the slowdown to the pause, and so did a robot being juggled.

  Decision (Neil and the playtester): no gravity on either while the grab holds them, so that juggling is more effective.

  As built, the phase sets the gravity scale of the player and the target to 0 when the aim begins, and sets each back to what it was on the release, whether the release phases or cancels, each at the end of the tick (§1.2). The pair keeps the velocity it had when the aim began, so a pair grabbed while falling drifts down at that speed instead of falling faster.

  Nothing else changes an entity's gravity scale after it is built. If a gameplay rule ever needs to, the engine's gravity may have to be replaced by gravity the entities apply themselves, so that each owns its scale (Neil). This has not been looked into.

  The engine's figure for the gravity on a body includes its gravity scale, so a held entity's weight is zero (measured under Jolt, 2026-10-23). The controllers allow for it: a hovering platform stops holding its height, and a walker doesn't run. A robot's run divided by its weight, which gave its grip motor a force limit of NaN.

  On the tick the aim begins, the player's friction is still from its weight, because its run, which would replace friction with traction, doesn't run during an aim. The step slows the player by about 1.9 tiles per second relative to the target. The next grab takes back the drift with a relative velocity of the same size, so the pair moves together from the second step after the aim begins. Before, the friction on the next step cancelled that relative velocity, by chance.

- [x] 1.2 When does the change of gravity take effect?

  As first built, it took effect at once, in the player's controller. Then whether controllers saw it on that tick depended on whether they ran before or after the player's controller. For example, a platform whose controller ran first still thrust against its weight, and the engine's step had no gravity to cancel the thrust. Measured: the pair drifted up at 0.39 tiles per second, and stopped within 6 ticks.

  Options:

  - (a) Accept the dependence on order, which is small (Neil: acceptable).
  - (b) Step the player first, before every other entity, so that interactions between the player and other entities don't depend on the order the entities were loaded in, at the cost of hiding ordering bugs (Neil).
  - (c) Defer the change to the end of the tick, as phase's moves are deferred (`022 §2.1`), so that every controller on that tick sees gravity as of the engine's last step, whatever the order (Claude).

  Decision (Neil): (c). It is more principled than accepting behavior that depends on order, or ordering the steps explicitly, and a controller reacting a tick late is not strange.

  As built, the phase defers setting both gravity scales to 0, and restoring them, to the end of the tick. So a held platform always got an upward push on the tick the aim began, thrusting against weight that was gone in the step. It also didn't thrust on the tick of the release, when gravity came back in the step. Neither depended on order any more. `PhaseWithTargetNextToAWallSucceeds` passes with its old tolerance again. The grab still needs two steps to settle (§1.1).

  Found after (2026-10-23): the rise isn't brief. With no gravity, and no thrust from the platform, nothing takes back the velocity of that first tick, so beside a platform, which has 5 times the player's mass, the pair rises at about 0.37 tiles per second for as long as the aim is held during play. In `ALongPauseDoesntChangeThePhase` it rose far enough that the phase up put the player against the ceiling, which stopped it. With two more rows in the room, the test passes.

  Fixed (Neil): when it changes the scale, at the end of the tick, the entity also applies a force for the engine's next step, of its mass times the gravity before the change less the gravity after. So that step still feels the old gravity, and the change takes effect from the step after, for the controllers and the engine alike: in effect, between two steps. A held platform no longer rises, and no longer drops on the release.

  The fix relies on the engine's figure for the gravity on a body changing as soon as the scale does, which it does under Jolt (measured, 2026-10-23). An entity's gravity scale is changed only this way, so that what it does doesn't depend on the order entities are stepped in. `ALongPauseDoesntChangeThePhase` passes in its old room.

## 2. Spawning

- [x] 2.1 Spawning against a wall drops the block through the floor (found by Neil).

  The block is 0.2 wider than the player, so a block centered on a player against a wall starts 0.1 inside the wall.

  Measured (2026-10-23): the move through entities sweeps the block against tiles with the engine's `MoveAndCollide`, which first pushes the block out of what it overlaps, but only 87% of the way under Jolt. A sweep that starts more than about 0.001 inside a tile then misses every tile, the floor included. The block went to where it was sent, half in the floor, and fell out of the world.

  Options:

  - (a) In the move, push the body out of tiles before sweeping, with a few zero-length moves, which worked in a probe.
  - (b) Start the block where it is clear of tiles, and cancel the spawn where there is no such place.

  Decision (Neil): (b). (a) leans hard on the engine's recovery, which seems fragile, even if it works in the cases tested.

- [x] 2.2 How does spawning find a place for the block, and when is it cancelled?

  Decision (Neil and Claude): by casting boxes against tiles, each from where it starts clear of them. This answers `023 §2.2`.

  Beside the player, a box of the player's width and the block's height, at the player's center, is inside the player, so clear. Cast left and right by the block's extra width, it gives the room on each side. The block fits where the rooms on the two sides add up to its extra width. Neil had thought of the middle of the room. Claude's nearest point to the player's center won, after a probe: with the player 0.1 from a wall, the middle put the block 0.05 off center where it fitted centered.

  Below and above, the block's box is cast down from there to where it is sent, and the player's box is cast up from the player by as much as the block falls short. This makes the check as tight as it can be for static bodies other than tiles, which there may be later (Neil). On the floor, that needs 2.8 tiles from the floor to the ceiling.

  Where the block doesn't fit, or the player has no room to rise, the spawn is cancelled. The player then raises `SpawnCancelled`, with phase's cancel sound for now. A cancel also gives a cooldown of 0.25 seconds of game time instead of a spawn's 1.5 (Neil). The feature is `PlayerSpawnCancelCooldownTime`.

  Found while building it: the engine's cast also misses everything when the box starts touching something, as a box beside a wall or on the floor does. So the cast is of a box 0.01 smaller on every side, cast that much further. An overlap of less than that counts as touching.

- [x] 2.3 A one-tile shaft: should the block spawn there?

  The block is a tile wide, so in a shaft one tile wide it would touch both walls. The casts stop just short of touching, so the room comes out a hair short, and the spawn is cancelled (measured, 2026-10-23). The question bears on `023 §3.1`, isolating puzzles by the block's size.

  Decision (Neil): it should spawn there.

  Neil, trying it, found that whether the spawn was cancelled depended on where in the shaft the player stood, by rounding. Where it spawned at the bottom of the shaft, the block fell through the floor, and the player wasn't lifted. In the air, it spawned and fell to the floor. The spawn checked with casts, but still moved the block with the move through entities, whose sweep starts touching both walls in the shaft, so it missed the floor, as in §2.1.

  As built, the block fits where the room on both sides comes up short of its extra width by no more than the casts' contact tolerance, and then starts in the middle of the room. The spawn moves the block and the player straight to the places its casts found, through everything, without a sweep. The block goes as far down as it can go, and the player goes up by as much as the block fell short.

  Measured: with a strict fit, the spawn at the bottom of the shaft failed with the player in the middle of the shaft, and passed with the player nudged to either side, and the spawn in the air failed. With the tolerance, all pass.

- [ ] 2.4 A phase's move can start inside a tile too, if an entity is pushed into a wall harder than the engine undoes in a step. It would then miss the tiles as the block did. This has not been seen yet (raised by Claude).

## 3. Contacts

- [x] 3.1 Not on the ground after falling down a shaft.

  Neil found it in `Level_3`'s one-tile shaft: the player ran off the ledge into the shaft and landed, but stayed in its falling animation and couldn't jump until it moved away from the wall.

  Measured (2026-10-23): every collider an entity touches gives the engine 4 contacts, at the corners of the face, since the box has depth. The shaft's wall beside the player was two tile boxes, one above the other, so the wall gave 8 contacts, and the floor 4 more. Each entity asked the engine to report 8. The player slid down the wall, so the wall's contacts came first, and the engine dropped all of the floor's. `Contacts` was `Left` only. With the cap at 32, all 12 came through. Landing in the shaft without touching the wall first, the floor's contacts came first and survived, which is why it took a fall.

  Options:

  - (a) Raise the cap.
  - (b) Find the ground without the engine's contacts, such as with an overlap query under the feet, which would still need the contacts for the grip's point, collider and ground velocity.

  Decision (Neil): (a), to 64, with a warning, once per entity, when the engine reports that many, so that running out shows up instead of as lost ground.

  The cap only limits what Godot copies out for the entity; the engine finds and uses every contact either way. The cap therefore costs a little memory per entity, and time only for the contacts there are. 64 allows for 16 colliders: several tile boxes on each side, the floor, the ceiling and entities. Neil found a cap of 10 also passed the test, with 2 of the floor's 4 contacts getting in. The test is `Regression_the_player_is_on_the_ground_against_a_wall_of_several_tile_boxes`, which fails with the cap at 8.

## 4. Rooms

- [x] 4.1 Rooms bigger than a screen.

  The playtester asked for 40x30 rooms. The reader required every LDtk level to be 20x15 tiles, on a grid of that size, and nothing else required it. Rooms already had sizes of their own. The world only checks that rooms don't overlap, the camera keeps to the world's bounds rather than a room's, and each room's tiles are drawn as one multimesh sized to the room.

  Decision (Neil): loosen the rule rather than change the size, since he may want rooms of different sizes in the main world too.

  As built, a level may be any whole number of tiles in size, at any whole number of tiles from the others, at depth 0. The world rejects levels that overlap. A room's origin comes from its level's place in the LDtk world, in tiles. `Constants.LevelWidth` and `LevelHeight` are gone. The main world's layout in LDtk is now free, rather than a grid of 320x240 cells (Neil).

  If a big room ever costs too much to draw, its tiles can be split into parts, or the world partitioned some other way (Neil). This is not needed yet.

## 5. Respawns

- [x] 5.1 Getting back to a puzzle.

  After a reload, or F5 to read the map and configurations again, the player starts at the world's player start, so getting back to a puzzle takes a while, and will take longer as puzzles are added.

  Decision (Neil): respawns, early. They are what hazards will send the player back to later; for now they are for playtesting.

  Neil added a `Respawn` entity, in a `ControlEntities` layer for entities without bodies, and markers on F2 that show them. The current respawn is the one the player came within reach of last, 2 tiles box to box (Neil's idea), or started at. F5 restarts the world with the player there. ';' and "'" restart the world at the previous and next respawn, in the world's order, which then becomes the current one. Restarting rather than moving the player resets the puzzle being gone back to (Neil agreed). Each world remembers its own current respawn, since the playtester will want that and it's cheap (Neil).

  As built:

  - A respawn is identified by LDtk's `iid`, which stays the same when the respawn is moved or other levels are edited. A room from text identifies a respawn by the room's name and the respawn's place.
  - `WorldNode` takes the respawn to start the player at. It raises `CurrentRespawnChanged` when the player comes within reach of another, checked after every tick of play.
  - `Main` keeps each world's current respawn by the world's name.
  - The window's title shows which respawn is current.
  - If the respawn is gone after an edit, the player starts at the player start.
  - The reach is the feature `PlayerRespawnReach`.

- [x] 5.2 Keys for respawns.

  As first built, F8 and F9 cycled through respawns. But Godot's debug toolbar already has them: F8 closed the game (found by Neil).

  Decision (Neil): `;` and `'` for respawns, and `[` and `]` for configurations, in place of F6 and F7 (`017 §2.3`), so that the playtesting keys are easier to remember. The dither's spreads, which had those four keys (`004 §3.4`), moved to 7 and 8 for the lightness spread and 9 and 0 for the chroma spread, next to the look's other switches on 1 to 6.
