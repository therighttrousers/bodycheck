# Controllers

Relevant decision records:
- [015: The phase ability](../../../docs/decision-records/015-phase.md)
- [022: Actions at the end of a tick](../../../docs/decision-records/022-end-of-tick-actions.md)
- [035: One shape for actions](../../../docs/decision-records/035-one-shape-for-actions.md)
- [046: Actions as async methods](../../../docs/decision-records/046-async-actions.md)
- [049: Doors and their stops](../../../docs/decision-records/049-doors-and-stops.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [080: Hazard respawns and save points](../../../docs/decision-records/080-hazard-respawns-and-save-points.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [100: Sleeping robots](../../../docs/decision-records/100-sleeping-robots.md)
- [101: A second strip to play in](../../../docs/decision-records/101-two-strips.md)
- [102: Restoring the game state in `Ready`](../../../docs/decision-records/102-restoring-in-ready.md)
- [108: Entities that take part in a cutscene](../../../docs/decision-records/108-cutscene-participants.md)
- [109: Doors that stick](../../../docs/decision-records/109-door-drive.md)

## What it is

This directory holds the code that chooses what each entity does on each tick. That covers turning the player's input into movement, and how each NPC behaves.

A controller can only affect a body through the things the body offers. A controller learns about everything else in the world from an `IWorldView`, which it receives in `Ready`.

The player's controller receives the user's input directly, not through the `IWorldView`. That input arrives as a function, `UserInputSource`. The controller calls the function whenever it needs the input. If there is no `UserInputSource`, the player stands idle.

## What it is not for

- Giving a body a new capability, such as a motor. New body capabilities belong to the entity.
- Reading a keyboard or gamepad. A controller is handed its input.
- Deciding which controller an entity gets.

## Controllers

There are controllers for the player, for robots, for platforms, for doors, for lampflies and for background props. Each controller is constructed with its entity. Blocks and power cells have none.

A door is turned on and off by actions. If its `ProximityTurnsOn` is true, it also turns on whenever the player is within `DoorAutoTurnOnDistance` of it, measured between their boxes, so turning it off has no lasting effect while the player is near (`099 §3.1`). For now, being on changes only whether the door shows its face. It doesn't affect opening and closing: a door that is off can move, and a door that is moving turns on or off at once (`099 §3.2`). A platform is always on.

A robot does what the game state's `RobotDisposition` says: it sleeps, or it is awake and patrols, or it also attacks (`100 §1.1`). It sleeps and wakes with a `WakeAction`, and patrols only once that says it is awake. While it takes part in a cutscene, such as a dialogue about it, it stands still, faces the player and doesn't attack. It stores nothing for that, and the facing that it patrols with doesn't change, so that afterwards it goes on the way it was going (`108 §1.2`).

A lampfly turns on when the player first comes within `LampflyAutoTurnOnDistance` of it, and stays on. It sleeps and wakes with a `WakeAction` (`100 §2.7`). While it is off, it is asleep on the ground. When it turns on, its lights begin to flicker, and it stays on the ground for half a second before it flies. While it flies, it cancels its weight with a constant force, swings from side to side, and steers toward a goal that moves in a small ellipse around where it started. It steers with the force of a critically damped spring, limited to `LampflyMaxThrustFrac` of its weight, so it rises slowly when it first flies. Each lampfly starts its swing at a random phase, so that lampflies don't move in step.

A background prop is turned on and off by `ProximitySwitchController`, which does nothing else, so other entities that only turn on and off can use it. The prop responds to the on/off actions and to `ProximityTurnsOn` as a door does, but within `LampflyAutoTurnOnDistance` (`099 §5.1`).

## Actions

An action is something a controller makes its entity do, which a different controller could also make its own entity do. An action is an object. It is constructed with its entity and any fixed things it works with, and it contains its own state. Its controller calls it on each tick where the action applies. Phasing, running, jumping, spawning, crossing between the strips, corner correction, freezing, waking and the laser are all actions of this form.

An action receives intent rather than direct input, such as whether phase is held and which direction. The intent may differ from the input at that moment, such as a phase direction released a moment ago (`050 §1.5`). Actions should have no knowledge of the game's mode, to allow scripts drive actions in cutscenes.

Actions return values that allow controllers to correctly respond to them and combine them:
- `PhaseAction` returns a `PhaseOutcome` enum, which says things such as whether a phase was made or cancelled.
- `RunAction` returns a velocity change and whether the body slips.
- `JumpAction` returns a velocity change.
- `LaserAction` returns a `Laser`, which names the entity that its beam hits.
- `FreezeAction` returns whether the body was frozen in the tick, so that the controller can skip its other actions.
- `WakeAction` returns a `WakeState`, which is the stage of waking that the entity is in.
- `CrossAction` returns whether there was room to cross, so that the controller can try again.
- `SpawnAction` and `CornerCorrectionAction` return nothing.

Each controller decides how its actions interact. That includes which action wins on a given tick, and how one action's outcome affects another. The controller affects the other action by calling a verb that action offers, not by touching its timers. For example, a phase ends a jump by way of `JumpAction.Interrupt`.

An action is constructed with its tuning, if it has one. A tuning is a record of functions that take no arguments. When applicable, each tuning function should read a feature from `Features.Current`. (Counterexamples: `AirDriveForce` and `AirBrakeForce` in `RunTuning.Robot` return 0 because robots don't currently have air control.) This lets each controller tune an action with its own features. For example, `PhaseTuning.Player` tunes the player's phasing (`035 §3.1`).

`WakeTuning` is an exception. Its values describe a kind of entity and aren't features, so they are plain values, and the entity's controller contains them (`100 §2.6`).

A behaviour has the same form as an action, but decides *intent* instead of *action* (`035 §10.1`, `§10.3`).

`Health` also has the form of an action, with a `HealthTuning`, but it is state with rules, not something the entity does: damage takes health, invulnerability stops damage for a time, and standing still heals. Damage is a hit, which takes health at once, or continuous, which takes a unit each time its time without a break reaches a multiple of the tuning's interval. Continuous damage comes from a source, such as the robot that fires a beam, and each source is timed separately, so two beams take twice as much as one however they overlap. The owner applies continuous damage from each source on each step that it lasts, before `Update`, and a step without it ends that source's damage. Its owner decides what standing still means and what 0 health means, so any controller whose entity can be damaged can use it.

### Input and cutscenes

The player's controller acts on its `Input`. While playing, `Input` is the user's input. In a cutscene, `Input` is a script's input. Anything that reads the player's input reads `Input`, so a script's input drives everything the user's input would drive. Nothing bypasses `Input` to read the user's input. Reading `Input` has no side effects, which makes it safe for the camera to read it too.

The controller tracks newly pressed buttons separately for the user's input and the script's input. It samples both sources on every tick it applies, in any game mode. Each source's presses are judged against its own input. So a button the user keeps held through a cutscene doesn't count as a new press when the cutscene ends. For example, the jump press that ends a dialogue doesn't make the player jump. A script's first press does count. Nothing has to be done at the start or end of a cutscene to get this (`050 §4.3`).

The controller also reports whether interact was just pressed on this tick, as `InteractJustPressed`. The world reads `InteractJustPressed` to fire triggers, so presses of interact obey the same rules as presses of other buttons.

During a cutscene, the player's controller acts on its `ScriptedInput`. A script sets `ScriptedInput`. It is empty unless a script sets it, so the player comes to rest in a cutscene if no script moves it (`050 §1.2`, `051 §3.3`).

The controller handles the start and end of a cutscene in `GameModeChanged`. On entering a cutscene, it resets its leniency. This stops anything pressed before the cutscene from acting during it. On leaving a cutscene, it resets the scripted input to none. This stops a script from leaving the player running. These resets happen only at the start and end, so a script that runs and jumps the player keeps its own leniency during the cutscene (`050 §1.5`).

The player's leniency stays in the player's controller: coyote time, the buffered jump press, the buffered cross press, and the buffered direction for phasing. These stay there because they are leniency for player input, and because coyote time also decides when the player runs with its ground forces.

### Health, the freeze and invulnerability

The player's controller owns the player's `Health`. It is built with the controller, so every world starts the player at full health, because health belongs to the world and not to the game's state (`080 §6.1`, `§6.2`). Its maximum does belong to the game's state, as the player's `MaxHealth`, which `Health` reads whenever it needs the maximum, so a raised maximum takes effect at once (`080 §6.4`). A new game starts it at `PlayerStartingMaxHealth`. What a hazard does, and what 0 health means, are the world's to decide. The world damages the player through `Health` itself. Continuous damage takes a unit every `PlayerContinuousDamageInterval` from each source, and the game reads `ContinuousDamageTime`, the longest source's time, and `ContinuousDamageSources` to show it (`083 §2.17`).

The controller's `Freeze` starts its `FreezeAction` and makes the player invulnerable through `Health`, each for a time in game seconds. The game calls it when it loads a world at a save point, with `PlayerLoadFreeze` (`080 §3.10`). The world calls `Respawned` before it moves the player to a hazard respawn. `Respawned` cancels any phase aim, ends a jump's thrust, and clears the leniency, as a cutscene's start does, so that input from before the move doesn't carry over. It also clears the smoothed speed for healing, because movement before the move happened somewhere else. Then it starts a freeze for `PlayerRespawnFreeze` with `StartAfterMove`, which freezes the body after the physics step that moves it, and invulnerability for `PlayerRespawnInvulnerability` (`080 §3.4`, `§3.9`).

`FreezeAction` freezes its body as a kinematic body, which has contacts with the tiles, so a frozen player on the ground is on the ground for the controller, the animation and scripts. While frozen, the controller samples input and runs the leniency timers, but doesn't drive, jump, phase or spawn. Its coyote time is renewed throughout the freeze, and nothing is reset when the freeze ends, so a jump pressed in the freeze's last ticks jumps on the first tick after it (`080 §3.9`).

The player stands still, for healing, when three things are true (`082 §2`):

- **It doesn't mean to move:** no direction held, no jump held or buffered, and no phase held while it can phase. Intent counts at once, because the player chose it.
- **It is grounded,** as coyote time decides, so that a tick in the air that the player didn't choose doesn't count as moving.
- **Its smoothed speed is under `PlayerStillSpeed`,** 0.1 tiles per second. The speed is relative to what it stands on, and smoothed exponentially over `PlayerStillSmoothTime`, 0.25 seconds, which measures how far the player moved over about that time. A jolt of a tick, such as a platform bumping a wall, passes, and a steady slide doesn't. A frozen player's speed counts as 0, and the smoothed speed is left unchanged in the air.

A freeze on the ground counts as standing still. Any step that isn't still, or that has continuous damage, restarts the wait. After `PlayerHealDelay` of standing still, it regains a unit every `PlayerHealInterval`, until its health is full (`080 §6.3`).

The controller reports `PlayerHealth`, `PlayerFrozen` and `PlayerInvulnerable` to the telemetry, which F3 shows.

## Responding to a route's actions

A route can ask actions of an entity, such as a door's `Close`. A controller has two possible ways to respond to them. Both run something that lasts several ticks. The choice between them depends on what changes the entity's state over time (`046 §1.8`).

In the first way, a controller whose `Apply` drives its entity records the requested action and returns immediately. `Apply` carries the action out at its next step, in order with its other work. This keeps all of the entity's state in the controller and its actions, so interactions between the actions can be seen there. It is also the only way to run something on paused ticks, because the world doesn't resume async actions on paused ticks. However, it is harder for the caller to wait for the action to finish, and how to do it isn't obvious. The player's, robots' and platforms' controllers are controllers of this kind, but none of them responds to any action: each throws `NotSupportedException` when asked.

In the second way, a controller that does nothing between actions may respond with an `async` method. The method contains the entire action. The method is given an `ITick` to wait on. The controller scopes that `ITick` to the entity being live, so removing the entity ends the action (`056 §3.4`). For example, a door's `Close` unfreezes the door, drives it downward and then freezes it (`049 §2`). The drive fades from `DoorDriveFrac` of the door's weight at rest to zero at `DoorTopSpeed`, so that a door is strong enough to lift free of a player that grips it, but doesn't open too fast (`109 §1.1`). The same drive works in both directions, and gravity isn't cancelled, so that a door slams shut (`109 §1.3`). The drive ends when the door stops, against its stop or whatever it meets, or when it has lasted twice as long as the door should take to open, which is calculated from the door's travel and drive (`109 §2.1`).

A controller should never use both ways to respond to actions from routes. If an `async` method and `Apply` both control one body, the controller's state will be split between the method and member variables, which could hide how the controller's bits of state interact and cause subtle bugs.

## Restoring game state

In `Ready`, each controller restores its entity to the same state as it was in when the game state was last saved - or at least, to a similar state. All initialization that depends on the game state belongs there, so that it has one place (`102 §1.1`). This should be done in a way that minimizes entity interactions.

The world readies its controllers once it is in the scene tree, from the lowest entity to the highest, before any animation tree advances. So an animation tree sees the restored values from its first step, and an entity that drops lands on what is below it in its final place (`102 §2.1`). An entity that rises, such as an opening door, is blocked by an entity above it, so don't start an entity above one.

A door, a lampfly or a background prop copies whether it is on to its entity.

A robot restores its place, asleep or awake, and the way it faces. A sleeping robot's facing is chosen at random from where it is, so that it is the same each time. The player sets its `WakeState` to `Awake`, because it never sleeps. A robot and the player set `IsGrounded` to true, because nothing has contacts before the first tick, and they would otherwise start in their falling pose (`102 §1.2`).

A lampfly that is off is dropped onto whatever is below it with `MoveAndCollide`. A lampfly that is on is awake at once, even if the state was saved while it was waking. It starts where the world's data puts it, and flies from there.

Doors replay the last action they did (open or close), if any, but use `MoveAndCollide` instead of applying forces (which would take multiple ticks) or calling `Open` or `Close` (which would take multiple ticks and play sounds). Doors might not end up in exactly the same state as when the game state was saved; for example, a block can keep a door from entirely closing.

## Phasing

The player's controller does phasing through a `PhaseAction`. `PhaseAction` uses the entity's moves and queries, and the action picks the target, which must overlap the walker along Z. After a throw has moved both bodies, the action raises `Thrown` with their new positions, which the controller passes on as `PhaseThrown`, so that the game can show an effect there (`116 §1.5`).

The action's `PhaseAim` represents a phase that is being aimed. `PhaseAim` has the rules for the grab, for where the bodies are placed and for the impulses. `PhaseAim` defers the move until after the entities have stepped (`015 §4.1`, `§5.20`, `§5.21`, `022 §2.2`). The player's controller requests a game pause for as long as a phase is being aimed.

[movement.md](../../../docs/designs/movement.md) and [progression.md](../../../docs/designs/progression.md) describe what phasing does.

## The robot's laser

A robot's controller targets the player in its world. On each tick, the controller sets the robot's laser from its `LaserAction`. `LaserAction` advances the laser along its timeline. A robot that isn't awake and attacking gives the action no target, but still calls it on each tick, so that a laser that is on finishes and turns off (`100 §3.2`).

On each tick, the action receives where the beam starts and which way the robot faces. It works out where the beam ends and whether it can see the player. It does both by casting a ray on a plain entity. Because it needs only a plain entity, other kinds of body, such as a turret, can fire a laser (`035 §6.1`).

## Open questions

- It is undecided what a door should do if something gets in its way. The choices include reopening the door or continuing to push. For now, the door stops there, and then counts as having opened or closed (`049 §2.2`).
