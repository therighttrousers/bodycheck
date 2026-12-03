# 049: Doors and their stops

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-05, issue #163, the door that slams shut. Under `043 §6`, a `VerticalDoor` is an `Entity` with a `DoorController` that responds to `Close` only. The controller slams the door with an impulse and freezes it once it has settled where a ray cast down from it found the floor.

While building it, Neil found that a door slammed shut much faster than expected even with no impulse, because the engine was pushing it out of the tiles it overlapped. An open door hides in the tiles above its doorway. With the default collision mask, it collides with those tiles; with a mask that leaves out tiles, nothing stops it.

Goals:

- A door that opens into tiles and closes onto the floor, moved by forces, as `043 §6.3` chose.
- Levels in which a door can't be left without what stops it.

Closed on 2026-11-05. Outcomes are in the architecture docs of Core, `Entities`, `Controllers`, `WorldData`, `Levels`, `Simulation` and `Tasks`.

## 1. Stops

- [x] 1.1 What does a door stop against? (Neil)

  A door's mask leaves out tiles, so that it can pass into them, and takes in a new physics layer, `DoorStop`, which nothing else collides with. Each door has two required fields in LDtk, `OpenStop` and `CloseStop`, each a cell. The world builds a collider on `DoorStop` in each of those cells. The colliders are one static body for every door's stops, beside the tiles' (Neil, built by Claude). This supersedes `043 §6.3`'s ray cast down to the floor.
- [x] 1.2 Rejected (Neil): stops as special tiles or special entities that the level designer places. Both make it easy to leave out the stops, which required fields on the door don't.
- [x] 1.3 Also considered (Claude): a joint from the world to the door, with a limit on Y between the two stops and X locked. It needs no layer and no colliders. It was not taken, because a limit reports no contact, so whether the door has reached a stop becomes a check of its position, and because Godot's joints have quirks of their own. To revisit if the stops misbehave.
- [x] 1.4 The room checks a door's stops (Claude, agreed by Neil): both are in the door's columns, its open stop is above it, its close stop is below it, and the door doesn't touch both, so that it can move.

  A door may start anywhere between the stops (Neil). It starts closed if it touches its close stop, and otherwise open, so that it closes when asked. Neil first had it start open or closed by the nearer stop. Claude proposed that it start touching exactly one stop. Neil wanted the door of `Entrance` to start a little low and open higher.

## 2. Moving

- [x] 2.1 A door responds to `Open`, `Close` and `ToggleOpenClose`, not `Close` only (`043 §6.2`). So that it can open as well as close, it moves by thrust rather than by one impulse. The thrust is a force of a fraction of the door's weight, `DoorThrustFrac`, up to open and down, with gravity, to close. The door freezes when it stops. It is frozen while it isn't moving, so that nothing but its own action moves it (Neil).
- [x] 2.2 A door that meets something, such as a block, stops there and counts as having closed or opened (Neil). What a blocked door should do may change; for now this is the simplest rule that finishes. A door also stops after `DoorMaxOpenOrCloseTime`, so that a run always finishes.
- [x] 2.3 The door's actions share one `ReentrantTask`, with `Queue`, so that an action asked while another runs follows it, and so that a toggle decides which way to go when it starts, from where the door is then (Neil).
- [x] 2.4 How is the thrust's stall timed? By `ITick.Dt`, the length of the tick being run, so that an async action can count game time without being given it (Neil).
- [x] 2.5 Bodies standing on a door while it unfreezes and freezes again keep working. A test has the player ride a door down, then run off it. Jolt rebuilds nothing that the player's grip needs.

## 3. Re-entry

- [x] 3.1 The problem: Neil's first toggle asked its own `ReentrantTask` to `Open` or `Close`, from inside the run the toggle had started. With `Queue`, that run waited for the toggle that waited for it: a deadlock. It happened only when another run was in progress, so rarely.

  Options (Claude):

  - (a) A request made while a run is being started joins that run.
  - (b) Such a request throws, under every policy, whether or not another run is in progress.
  - (c) The method builder tracks the current run, so that a request from inside a run is caught even after an `await`. Its cost is ambient state in `Tasks`, which `046 §1.3` avoided.
  - (d) A convention only.

  Decision (Neil): (b), so that the mistake shows every time it is made. Work that shares a `ReentrantTask` calls the work itself, not the requests that go through it. A request from inside a run, after an `await`, is not caught, and with `Queue` it still deadlocks, every time.

## 4. Not decided here

- [ ] 4.1 What should a blocked door do in the end, such as open again, or keep pushing (item 2.2)?
