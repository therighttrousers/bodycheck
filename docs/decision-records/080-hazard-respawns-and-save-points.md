# 080: Hazard respawns and save points

Status: open. §1, §2, §3, §5 and §6 are settled, except §3.8, which leans toward hazards damaging an invulnerable player. Still to be settled: the debug keys (§4) and §3.8.

## Context

The inciting event (2026-12-12) was carving a first piece out of issue #137, damage and health. Some hazards, such as spikes, lava and pits, leave the player where the hazard can hurt it again on the next tick, or in a place it can't climb out of.

Neil's design (2026-12-12):

- A hazard of such a kind damages the player and also moves it to the last `HazardRespawn` that was activated, so that the player doesn't get stuck in a loop of damage. The move doesn't reset the game's state.
- Hazard respawns are placed in LDtk near choke points that approach hazards, before sequences of all-or-nothing hazards, and in puzzles that contain hazards.
- Triggers will eventually target hazard respawns, for fine control over when each is activated.
- The current hazard respawn is stored in the game state. Before any hazard respawn is activated, it is the world's `PlayerStart`. With hazard respawns placed well, whether it is saved doesn't matter much.
- Control entities save the game when the player comes near them, or when a trigger that targets them fires.
- A save point is not a hazard respawn.

The `Respawn` control entity was meant for hazards at first. It became a save point instead. The current respawn is the nearest one within `PlayerRespawnReach` of the player (2 tiles, box to box). A change of the current respawn writes a save. A world is built with the player at the current respawn, which is where a loaded game, F5, `;` and `'` start. No route can target a `Respawn`, because it responds to no action.

Goals:

- A hazard never traps the player in a loop of damage.
- The level designer controls where the player returns to after a hazard, and when that place changes.

Anti-goals:

- Restoring anything on a hazard respawn. Death restores the world from the last save. A hazard respawn only moves the player.

## 1. The entities

- [x] 1.1 Is a save point also a hazard respawn? Decision (Neil): no. They are separate kinds, placed separately. A designer who wants both at one place places both there.

- [x] 1.2 Where does a hazard send the player before any hazard respawn has been activated? Decision (Neil): to the world's `PlayerStart`.

- [x] 1.3 What are the two kinds called? `Respawn` now means a save point, so keeping that name would mislead. Options:

  - (a) `SavePoint` and `HazardRespawn`. The existing `Respawn` is renamed `SavePoint`, and its instances in `main.ldtk` remain save points.
  - (b) `Save` and `HazardRespawn`.

  Decision (Neil): (a). The design docs already call them save points, and "save" alone reads as a verb beside the actions. None of the existing `Respawn` entities was placed with hazards in mind. Neil renamed `Respawn` to `SavePoint` in LDtk, and added a `HazardRespawn` control entity.

- [x] 1.4 Is the current hazard respawn saved? Options:

  - (a) Yes, by world, beside the current save point of each world.
  - (b) No. A loaded game starts with the world's `PlayerStart` as its hazard respawn.
  - (c) When a world is built, its current hazard respawn is where the player starts: the save point that the world is built at, or the `PlayerStart` if there is none.

  Under (a), a game loaded at a save point has the hazard respawn that was current when it was saved, which may be behind the save point. Under (b), it is the `PlayerStart`, which may be much farther behind. Either way, the level design needs a rule: between a save point and the first hazard after it, the player passes a hazard respawn.

  Decision (Neil): (c), as well as the rule. It limits the harm when a level breaks the rule: when someone forgets to place a hazard respawn, makes its trigger too small, misreads the default area that activates it, or changes the level's geometry around one and leaves a gap. This is the one way in which a save point serves as a hazard respawn.

- [x] 1.5 Under 1.4 (c), does the game state still contain the current hazard respawn? Every build of a world sets it, and a load, a death and a restart all build the world, so a saved value would never be read. Leaning (Claude): no. The world contains it, as `WorldNode` contains the current respawn now, and nothing saves it.

  Decision (Neil): no, as the leaning says.

## 2. Activating

- [x] 2.1 Until triggers target hazard respawns, how does the player activate one? Options:

  - (a) By reach, as a `Respawn` is now: the nearest one within `PlayerRespawnReach`.
  - (b) By touch: the player's box overlaps the hazard respawn's box.

  (a) is the same rule as save points. (b) lets the designer see the area that activates it, which is the box, but then the box doesn't mark where the player appears.

  Decision (Neil): neither. A trigger that is generated when the world is built replaces activation by reach, for hazard respawns and save points alike (§2.5).

- [x] 2.2 Which action does a route send to activate a hazard respawn, or to save at a save point? Actions are named for their effect (`066`). Options:

  - (a) `TurnOn`. It would turn the others off as a side effect, and `TurnOff` and `ToggleOnOff` would mean nothing to these kinds.
  - (b) `Run`, which "runs the target". Saving is something done, but activating a hazard respawn isn't.
  - (c) A new action, `Activate`, for both kinds. Activating a save point saves the game at it; activating a hazard respawn makes it the current one.

  Leaning (Claude): (c). One action covers both kinds and names what it does.

  Decision (Neil): (c). A world change may one day make a hazard respawn a bad idea, or a good one, so turning one on and off is kept free for that. `Run` would be free, but it fits poorly, and fit wins. Neil added `Activate` to LDtk's `TriggerAction`.

- [x] 2.3 Does a hazard respawn that a route targets still activate by reach? The fine control Neil wants needs reach to be off for some. Options:

  - (a) One that any route targets activates only through routes.
  - (b) A setting on the entity in LDtk, such as `ActivatedByReach`, which is on by default.

  (a) has nothing to set, but the behaviour depends on something that isn't visible on the entity. (b) is explicit, and allows both at once.

  Decision (Neil): (a), for routes whose action is `Activate`. Under §2.5, that means a hazard respawn or a save point gets no generated trigger when a route activates it.

- [x] 2.4 When does a save point save? A save is now written only when the current respawn changes. So a player who reaches save point A, opens a door, and returns to A writes no save, and quitting loses the open door. Options:

  - (a) Each time the player comes within reach after having been out of reach, and each time a route activates it.
  - (b) Only when the current save point changes, as now, and each time a route activates it.

  Leaning (Claude): (a).

  Decision (Neil): (a). It spares players a bad surprise, and it makes saving easier to test, since a tester no longer runs between two save points. Whether saving needs a cooldown is open (§2.7).

- [x] 2.5 How is a hazard respawn or a save point activated when no route activates it? Proposed (Neil): building the world generates a `Trigger` for it, with the ID `"{id}_trigger"`, set off by `Touch`, whose step activates it. This makes routes the only way to activate either kind, and F2 shows a generated trigger as it shows any other, so testers and designers can see where the player must be to activate each one. Details (Claude), to be settled:

  - Its area is the entity's box grown by the reach (§2.8) on every side. A player box within that distance of the entity's box overlaps it, as before, except at the corners, which are square instead of round.
  - It starts on, and doesn't move.
  - It is generated where the world's data is made, in `World`, so that worlds read from LDtk and worlds made from text in tests both get it. `World` already checks every route, so it already knows which entities a route activates.
  - The game state creates a `SwitchState` for it, as for every trigger, so a save contains one more entry for each. Its ID comes from the entity's, so the entry is stable.

  Decision (Neil): as proposed, with Claude's details. The square corners lose nothing, since nothing relied on the round ones. Generating the triggers in `World` is better than in `WorldNode`, where Neil first thought of it: it rewrites the control entities before anything interprets them, as a macro expands. The extra entry in each save is accepted.

- [x] 2.6 A player that starts inside a trigger sets it off at the first poll (`048 §1.5`). So building a world at a save point activates the save point at once, and writes a save, after every load, death and restart. Options:

  - (a) Accept it. The save contains what was loaded, apart from the time, and the cassette that spins confirms where the player is.
  - (b) The game doesn't write a save in the first tick of a world.
  - (c) Activating the save point that is already current writes no save. This contradicts §2.4.

  Leaning (Claude): (a), unless the cassette after every death is annoying in play.

  Tentative (Neil): (a), to see how it looks in play.

  Decision (Neil): neither. Building a world sets the save cooldown of §2.7, as though the world had just been saved at the save point it is built at. So the activation at the start saves nothing.

- [x] 2.7 Does saving need a cooldown? A touch is an entry into the area, so a player who stays inside writes one save. A player who stands on the edge of the area, or jumps in and out of it, writes one each time. Leaning (Claude): no cooldown until play shows the need.

  Decision (Neil): a cooldown, to try in play. A player who can keep the save indicator spinning by stepping in and out of a save point's reach sees behind the curtain, which breaks immersion. The game stores one cooldown: the save point of the last save, and the game time of that save. Activating that save point again within the cooldown saves nothing. Activating any other save point saves at once. Claude chose 30 seconds of game time, a constant in `Play`, to be tuned in play. Neil shortened it to 5 seconds: a lot can happen in 30 seconds, and a player could feel that the game hadn't recorded their progress. 5 seconds is conservatively short, but long enough that the player is unlikely to find the trigger's boundaries by accident.

- [x] 2.8 Where does the reach come from? It was the feature `PlayerRespawnReach`, a `float`. Decision (Claude, during implementation): a constant, `World.ActivationReach`, an `int`. The trigger's box is whole tiles, so the reach is too. `Play` reads the worlds before it puts a configuration into effect, and switching configurations doesn't read them again, so a feature would give the generated triggers the reach of whichever configuration was in effect when the levels were last read. No configuration changed it.

- [x] 2.9 Where is the bottom of the trigger? Seeing the generated triggers in the game, Neil noticed that a player could activate a save point from below it, which seemed wrong. Decision (Neil): the trigger's bottom is the entity's bottom. Its box grows by the reach to the left, the right and above, but not below.

## 3. Moving the player

Deferred (Neil, 2026-12-12) until the prep PR (§5.2) has landed. Taken up again (2026-12-12) for the PR of §5.1, after the prep PR landed as #300.

- [x] 3.1 Which hazards send the player to a hazard respawn? Proposed: spikes, lava and pits do; lasers and splash damage don't. Is that decided by the hazard's kind, or by a setting on each hazard? NPCs are never moved; a hazard only damages them.

  Decision (Neil, from Claude's proposal): in this PR, spikes are the only hazard. They damage the player and move it to the current hazard respawn. NPCs have no health yet, so spikes do nothing to them. Other hazards come later.

- [x] 3.2 Is a hazard a tile kind (`057`), an entity, or either? Spikes and lava are part of the terrain, so tiles suit them. A hazard that moves, or that a trigger turns on and off, needs to be an entity.

  Decision (Neil, from Claude's proposal): spikes are the tile kind `Spikes`, which #294 added. Only a spike tile's top surface is a hazard, because the spikes point up, and contact damage is always shown ([high-level design](../designs/high-level-design.md#no-contact-damage-by-default)). Its sides and bottom are like ground. A player is on spikes when it is on the ground and any tile directly under its box is a spike tile, so one foot on a spike counts. This needs no colliders of its own, which suits the tiles' single surface mesh (`078`).

- [x] 3.3 What happens during the move? To be settled:

  - Whether the player's velocity is cleared. (It almost certainly is.)
  - What happens to a block the player carries: it is dropped where the player was, or it comes along.
  - Whether a phase aim and a cutscene are cancelled.
  - Whether the camera cuts or pans, and whether the move takes time, such as a short dissolve out and in (see `081`).

  Decision (Neil, from Claude's proposal): the move is instant, and the camera cuts. The player's velocity is cleared, and a phase aim is cancelled. A carried block is dropped where the player was. The spawned block stays where it is. The dissolve can come with the visuals.

- [x] 3.4 Is the player protected from damage for a short time after the move? A hazard respawn shouldn't be within reach of a hazard, but a robot's laser could reach one.

  Claude proposed no protection, since nothing else does damage yet. Decision (Neil): the player is invulnerable for a short time after the move. Teleporting breaks the player's sense of continuity, and the player needs a moment to get their bearings. A player in danger from lasers, rockets or falling things then has time to assess the situation before acting. The time is the feature `PlayerRespawnInvulnerability`, 0.5 seconds to start with, separate from any other invulnerability added later.

  It is in game time (Claude, agreed by Neil). It protects against the world's dangers, which slow or stop with the game, during a phase aim's pause or at a `GameplaySpeed` below 1, so it shouldn't run out faster than they do. The leniency timers are in real time, because they are about the player's hands.

- [x] 3.5 What if something stands on the hazard respawn? Proposed: the engine pushes the bodies apart, as after a phase.

  Decision (Neil): as proposed. While the player is frozen (§3.9), only the other body moves, so the player stays where the designer placed the hazard respawn.

  Found later (Claude): the engine doesn't push them apart. In a test, a block whose box lay inside the player's box stayed there, with the player frozen as a static or a kinematic body, and after the freeze ended. How to separate them is still to be found.

- [x] 3.6 What if the hazard's damage kills the player? Proposed: death wins. The world is rebuilt from the last save, and there is no hazard respawn.

  Decision (Neil): as proposed. Death reads the save file again, as Continue does, because it must drop what the player did since the last save, which the game's state in memory contains.

- [x] 3.7 Does a hazard move an invulnerable player? Decision (Neil): yes, so that the player can't run across spikes or swim through lava while invulnerable.

- [~] 3.8 Does a hazard damage an invulnerable player? For now, no, so that invulnerability can be tested against a hazard.

  A consequence (Claude): a hazard respawn that stands on a hazard would move the player to it again and again. So `World` refuses a hazard respawn whose box has a spike tile directly under it.

  Leaning (Neil): eventually yes, so that invulnerability after a move doesn't protect against hazards. While it does, a player can run from a hazard respawn back onto nearby spikes, again and again, without losing health, unless the hazard respawn is far enough from the spikes that the run outlasts the invulnerability. With 0.5 seconds of invulnerability and 0.25 seconds of freeze, that is 2 tiles. Where a hazard respawn is placed shouldn't depend on these timings, so that a change to them never forces the hazard respawns to be placed again.

- [x] 3.9 Is the player frozen after the move? Decision (Neil): yes, for a shorter time than it is invulnerable, as a form of leniency. Input from before the move may make no sense in the new place, or may make the situation more dangerous. The time is the feature `PlayerRespawnFreeze`, in game time like invulnerability, 0.25 seconds to start with. Freezing also keeps the respawn's visuals in step with the game.

  How (Claude, agreed by Neil):

  - The body is frozen with Godot's `Freeze`, as a kinematic body. Gravity stops, and nothing pushes the player. A frozen static body, Godot's default, has no contacts with the tiles, so the player would seem to be in the air throughout the freeze: it would animate as falling, and a script that waits while the player is on the ground would stop waiting at once. A frozen kinematic body has contacts with the tiles while the project's Jolt setting `generate_all_kinematic_contacts` is on, so the player is on the ground while it is frozen there.
  - The body freezes after the physics step that moves it. Otherwise the engine moves the frozen body there over a step, as a kinematic body moves, with a velocity that would fling what it meets on the way. The body is unfrozen for that step, so that the move is a teleport.

    Found later (Claude, issue #307): the freeze took effect in the tick of the move after all, because the controller's step set the body's `Freeze` from the freeze's time left. So the engine moved the frozen body over a step, and a body that the player pushed as it landed on spikes was flung along with it. The velocity that the engine reported in that step was this move, not a harmless reading. Now only the end of a freeze changes the body in the controller's step.
  - The move clears the leniency timers, as a cutscene does, so that input from before the move doesn't carry over.
  - During the freeze, the controller reads input and runs its leniency timers, but doesn't drive, jump, phase or spawn. When the freeze ends, nothing is reset, so a jump pressed in its last ticks jumps on the first tick after it. Skilled players who act just after the freeze ends get the same result each time (Neil).
  - The frozen player is on the ground, so coyote time is renewed throughout the freeze, and a jump buffered at its end doesn't miss it. A freeze on the ground counts as standing still for healing (§6.3).

- [x] 3.10 Is the player frozen when the game loads a world? Decision (Neil): yes, when the player starts at a save point. After death, the player could move as soon as the world was rebuilt. The player is frozen and invulnerable for the feature `PlayerLoadFreeze`, 0.5 seconds to start with, which may grow when death has an animation or effect. A player that starts at the `PlayerStart` isn't frozen, because at the start of the game it should look as if it runs in from offscreen.

  How (Claude): the game freezes the player when it loads a world, as on continuing a game or after death, so the freeze belongs to the game's loading and not to building a world. Tests build worlds directly, and probes start at a `PlayerStart`, so neither starts frozen.

## 4. Testing and debugging

- [ ] 4.1 What do F5, `;` and `'` restart at? Proposed: save points, as now with respawns, since a restart builds the world as a loaded game does. The current hazard respawn could be drawn by the map markers.

## 5. The first piece

- [x] 5.1 What does the first piece of #137 build? Options:

  - (a) Save points and hazard respawns, with one hazard, such as spikes, that only moves the player. No health yet.
  - (b) (a), and health and damage for the player, with a placeholder display.
  - (c) Health and damage for all entities first, and respawns after.

  Leaning (Claude): (a). It can be played and tested by itself, and it doesn't change the physics. Health then lands on respawns that work, and `081` has time to settle how health is shown.

  Decision (Neil): the respawn mechanics, with no audio or visuals; those come in the PR after it. The player's health needs no display yet, because it can be copied into the telemetry, which F3 shows.

- [x] 5.2 Before that, a prep PR. Proposed (Neil): LDtk's changes (§1.3, §2.2), the code changes that the game needs to work with them, and the generated triggers (§2.5). Decision (Neil): yes. With the generated triggers, no trigger needs to be laid by hand.

## 6. Health

- [x] 6.1 What is the player's health? Decision (Neil, from Claude's proposal): 4 whole units, as `081 §1.1` leans. A spike costs 1. The telemetry shows it, for F3, until `081` decides how it is shown.

- [x] 6.2 Is health part of the game's state? Decision (Neil): no. It belongs to the world, and every build of a world starts the player at full health, after a death or a load alike.

- [x] 6.3 How does the player heal? Decision (Neil, from Claude's proposal): after standing still for 2 seconds, the player regains 1 unit each second, until health is full. The numbers are features, to be tuned in play.

- [x] 6.4 Is the player's maximum health part of the game's state? Before this, it was a feature, `PlayerMaxHealth`, so nothing in play could change it, although `progression.md` lists increases to maximum health as an upgrade idea. Decision (Neil, 2026-12-14): yes. The player's state stores it as `MaxHealth`, which is saved, and the game owns it, as it owns the player's abilities. A new game starts it at a feature, `PlayerStartingMaxHealth`. Health itself still belongs to the world (6.2). The HUD's health bar reads both.
