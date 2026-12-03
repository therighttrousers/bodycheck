# 005: Jolt's joint motors instead of our own traction stage

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-13, Neil's question was how traction could be generalised into more "game physics escape hatches" than walking and running. Traction turned out to be a velocity motor with a force limit, and Jolt already has such a motor, which Godot exposes as the linear motor of `Generic6DOFJoint3D`.

Traction came from our own simulation (`000 §2.5`) and was retained on top of Jolt (`001 §2.1`) after engine friction failed in three ways: a boost after take-off, sticking to walls and a loss of speed on landing. Motors weren't considered then.

Neil's position is that traction feels overly specific and forces a proxy for the engine's bodies (`Body`, with state copied in and out each tick), that testing traction without Godot is an advantage but not much of one, and that moving `BodyCheck.Core.Tests` to gdUnit4Net would be fine.

The goal was to decide, by trying it, whether a walker's grip becomes a motor inside the engine's solver. The record was closed on 2026-10-13 with the decision to use the motor (4.1) and to remove the proxy (3.1). Outcomes and unresolved items are in the design docs, [high-level-design.md](../designs/high-level-design.md) and [movement.md](../designs/movement.md).

Tensions:

- Record `002` put the rules in Core behind `Body` so that they run outside the engine. Without traction, the main reason for `Body` disappears.
- The generalisation Neil requested, grip on other axes, against other anchors, with other gates, is still wanted, whichever way traction is applied.

## 1. Does a joint motor reproduce traction?

- [x] 1.1 How the spike applies the joint motor. The spike is on branch `spike/jolt-motors`, first commit. The motor was switched on by `--traction=motor` after `--`, or by the environment variable `BODYCHECK_TRACTION=motor`, so that the same probes and tests run both ways. The switches were removed when 4.1 was decided.

  Each walker's `BodyNode` has a child `Generic6DOFJoint3D` with every linear and angular limit off, so the joint constrains nothing and only its X motor acts. `exclude_nodes_from_collision` is off, since otherwise the rider would fall through its support. The walker is `node_b`. `node_a` is the support's node, or empty for tiles, and an empty `node_a` anchors the joint to the world.

  Controllers are unchanged: they still set `Body.Traction`. Each tick, after the controllers, the node copies the target speed and maximum force to the motor, enables the motor only on the ground, and moves the joint when the support changes. `World.Step` skips its traction stage but still passes on forces, impulses and drag.

  A positive target velocity moves `node_b` towards +X relative to `node_a`, for both a world anchor and a body. The sign was checked by reversing it: the player then runs the wrong way and 12 of 30 tests fail. The force limit is a force, in the same units as ours.
- [x] 1.2 Results, 2026-10-13: the motor reproduces traction. Every number that the current design depends on is the same, to the precision printed.
  - Player probe (`--probe=player`): identical results. Tap jump is 2.210 tiles with and without pushing into a wall, top speed is 15.000, a jump at top speed keeps 15.000, and the reversal matches tick for tick.
  - Riding a robot (`--probe=ride-robot`): identical results. The idle rider moves 0.0000 tiles over 30 seconds, and the tap jump reaches 2.209 tiles and keeps the robot's speed.
  - Landing (`--probe=landing`, a new probe): identical results. Holding the run, the speed is 13.710 in the air and 13.691 on the first tick down. When idle since take-off, braking starts on landing at the same rate.
  - Changing anchor (`--probe=run-off`, a new probe): the player sprints along a robot, runs off its front and lands on tiles. The 51-tick trace of both bodies' velocities is identical, across two changes of anchor.
  - In-engine tests: 30 of 30 pass with the motor.

  Neil's three problems with engine friction don't come back, because they came from friction acting on every contact, with a limit set by the contact's impulse. A motor acts on one axis against one anchor, with a fixed limit.
- [x] 1.3 Where the motor differs. The motor sees the contact impulses of the same tick, which traction can't see (`001 §2.1`). In the push probe (`--probe=push`, a new probe), a robot at 3.636 tiles per second walks into an idle player. With traction, the two share the momentum for a tick (both at 1.818) and the player brakes on the next tick. With the motor, the player's brake acts in that tick (both at 0.152). The player ends 0.026 tiles from where it stood with the motor, against 0.068 with traction.

  Riding a platform (`--probe=ride-platform`), sag, dip and jump height are identical. The rider ends 30 seconds 0.039 tiles from where it stood, against 0.002. The largest slide is the same (0.19) when a wall stops the platform dead. This was not investigated.
- [ ] 1.4 Not yet measured:
  - The cost of moving the joint. Setting `node_a` rebuilds the joint in the engine. Two moves showed no glitch in the trace. Neither time nor a body that changes support every few ticks was measured.
  - A stack of three or more. There, our stage settles approximately over eight passes, whereas Jolt solves the motors together with the contacts.
  - Feel, by hand. This has been done (Neil, 2026-10-13): he can't tell the difference.
  - What happens to the joint when its anchor is freed while the walker stands on it.

## 2. Can drag be the engine's damping?

- [x] 2.1 Decision (Neil, 2026-10-13): no; drag stays an explicit force.

  Engine damping was tried with `--damping=engine` (`BODYCHECK_DAMPING=engine`), which sets each body's linear damping to drag ÷ mass and drops our drag force. Riding is still exact, so the motor does cancel the engine's damping. Jumps are lower: a tap jump reaches 2.175 tiles against 2.210, and `Jumping_gives_an_upward_impulse` fails. The likely cause, not confirmed, is that the engine damps the velocity after adding the tick's forces to it, and we damp the velocity from before them.

  Engine damping would need a retune for no gain. A controller can apply `-drag × velocity` to the engine itself.

## 3. Removing the proxy

This is part two, decided in conversation on 2026-10-13 and built the same night by Claude.

- [x] 3.1 Does `Body` go? Decision (Neil): yes, because with the motor, nothing needs every force to pass through `World.Step`. `Body`, `World`, `BodyNode` and `Block` are deleted, and controllers push the engine's bodies directly. This supersedes part of `002`: Core's rules use nodes, and can't run outside the engine.
- [x] 3.2 Can a node class live in Core? Yes, with Godot's source generators. This was tried on 2026-10-13 with a throwaway `RigidBody3D` subclass. With Core as a plain library, the node is created and simulated, but `_Ready`, `_PhysicsProcess` and `_IntegrateForces` are never called, and nothing warns. With a package reference to `Godot.SourceGenerators` and four properties in `BodyCheck.Core.csproj`, all three are called.

  Core stays a plain class library and continues to reference the installed engine's `GodotSharp.dll`. The generator that records each script's `res://` path is off, because Core is outside the Godot project. A Core node class is therefore created in code and can't be attached to a scene in the editor. For art, this means that a character made as a scene would be a visuals-only scene, loaded by the game and handed to the entity as a child.
- [x] 3.3 How entities and controllers are wired. Neil proposed a base class for game entities that are drawn, have physics and run code each tick, all in one list and stepped from `_PhysicsProcess`. Each of these is a decision, Neil's after discussion:
  - `Entity` *is* the rigid body, not a holder of one, so that contacts and joints lead straight to entities. If that goes wrong, we back out and contain instead.
  - The room, not `Main`, has the list and steps it, because tests build a `RoomNode` with no `Main`.
  - The player's input stays injected, as tests and probes need. `PlayerController` is given its input source when constructed, because `Apply` no longer receives it.
  - Controllers stay separate from entities. Swapping an entity's controller isn't planned, and isn't ruled out. `Apply` is passed the entity, which costs nothing and keeps that swapping possible.
  - `ICharacterController` is the interface for every controller, the player's included, so that an NPC can be made as capable as the player.
  - There is one `Entity` class to start, with no `Player` or `Robot` subclass, because the player and a robot differ only in tuning, looks and controller. Subclass when it gets painful in a way subclassing fixes. (3.8 then subclassed by kind of body, which still leaves the player and a robot the same class.)
  - Tuning is split. `BodyTuning` has the body's values (half-size, mass, drag, engine friction), with one preset per kind of body. `PlayerTuning`, `RobotTuning` and `PlatformTuning` retain the controller's values.
  - Looks are handed to the entity, not loaded by it, because the test projects can't see the game's files (`001 §3.1`), so an entity that loaded its own model would fail there.
- [x] 3.4 As built. Traction is applied each tick, like a force, with `ApplyTraction(targetSpeed, maxForce)`. `Entity.Step` switches the motor off, runs the controller, and applies drag. At first, `ApplyTraction` stored the two values and `Step` passed them to the motor afterwards. Neil questioned whether the delay had a reason. Its only reason was switching the motor off on a tick when no traction is applied, and switching the motor off first does that with three fewer fields.

  Controllers read the node's `LinearVelocity`, which shows neither the forces nor the impulses applied this tick. At first there was an `Entity.Velocity` that queried the physics server, as `Body.Velocity` had, and the server's answer does include this tick's impulses. One test needed it: `Driving_does_not_slow_a_body_that_is_over_top_speed` pushes the player with an impulse and drives it in the same tick. Neil called it a smell, and pointed out that forces don't show either. `Entity.Velocity` was removed. No probe changes without it, and the test now gives the push a tick of its own. The gain is that what a controller decides no longer depends on the order entities are stepped in. The cost is that a controller reacts a tick late to an impulse from elsewhere. Driving forward on the tick of a boost can take up to one tick of drive off the boost.

  Gravity is the project setting `physics/3d/default_gravity`, and weight uses `RigidBody3D.GetGravity`. At first the room set the space's gravity when it loaded, as before. `GetGravity` then returned the engine's default 9.8 on a body's first tick, so the platform started with a fifth of its thrust and dipped 0.385 tiles on the rider's landing, against 0.382. A constant in Core worked around this. Neil requested gravity in one place. With the project setting, the engine has gravity before any body exists, the first tick is right, and neither the constant nor the room's call is needed. The test project copies the game's settings, so tests get gravity too.

  Results: all ten probes print what they did before the rewrite, apart from the sign of a zero, and 30 of 30 in-engine tests pass, with changes only to how they build rooms and name things.

  Not built: looks supplied by `Main`. `RoomNode` still makes the box for each entity itself.
- [x] 3.8 Who owns a motor? Decision (Neil): the entity, with a subclass of `Entity` for each kind of body that has motors. This reopened the record on 2026-10-13, after it had closed, while it was still on its branch.

  Neil's question was that a motor's joint has to be a child of the entity, but a controller is meant to be swappable and doesn't have a reference to its entity. Traction avoids this problem only because one motor serves every walking action. Options:
  - A (chosen): the entity owns its motors, and controllers use them through methods such as `ApplyTraction`.
  - B (not chosen): the controller creates the joint and attaches it, with hooks called when an entity's controller is set.
  - C (not chosen): controllers become nodes, children of the entity, with their joints as their own children.

  Rationale: A was chosen because the lifetimes of an entity and its motors match, and nothing has to manage them. Neil would rather not write lifetime-management code, which is hard to make robust. A also keeps the one-tick rule uniform: the entity switches off every motor it owns before its controller runs, so a silent or replaced controller leaves nothing running.

  So that `Entity` doesn't grow a method per motor (Neil), the base `Entity` has no motors and no controller, and is what a block is. `WalkerEntity` has the traction motor and `ApplyTraction`. `PlatformEntity` has a controller of its own type, which uses plain forces, and has no motor after 3.6. A walker is now a `WalkerEntity`, which sets its own engine friction to zero; before, a body was a walker when its tuning's engine friction was zero.

  The controller interface is generic, `ICharacterController<in TEntity>`, and each subclass has a `Controller` of its own type. A walker's controller in a platform's body doesn't compile (checked). Neil strongly prefers invariants checked statically; the alternative was a cast inside each controller. Because of `in`, a controller written for any `Entity` fits every kind.

  A known weak spot is that a body that needs two kinds of motor, such as a walker with a thruster, has no place in a tree with single inheritance. This is not designed for. The way out would be to make each motor a child node that an entity has, which keeps the lifetimes matched.

  Results: all ten probes print the same as before the split, and 30 of 30 in-engine tests pass unchanged.
- [ ] 3.5 Where do the tests go? Not changed: `BodyCheck.Core.Tests` is still xUnit, with only the tile-grid tests, and everything that needs the engine is in `BodyCheck.Game.Tests`. Converting `BodyCheck.Core.Tests` to the Game tests' setup (Godot SDK, gdUnit4Net, a copied `project.godot`) was tried: a Core node gets its callbacks there, and the xUnit tests continue to run in the same project. Open: whether two test projects still earn their keep, now that Core's rules need the engine.
- [x] 3.6 Joint motors for the platform? Decision (Neil, 2026-10-13): no; the platform retains plain forces. Neil tried both axes himself, in `PlatformEntity`.

  Vertical option 1 was the joint's linear spring. Its equilibrium point is measured from where the joint was made (the platform's starting position), not in world coordinates, so an equilibrium of `_startHeight` made the platform rise by about that much. A plain spring also supports its load only by stretching, by weight ÷ stiffness.

  On the maximum thrust, the PD controller's vertical thrust is capped at 1.5 times the platform's weight, so that enough load sinks the platform. Future puzzles depend on that sinking (dropping crates on a platform to ride it over spikes). Jolt has a spring force limit, but Godot's built-in module only sets it through Jolt's own parameters, and the running engine exposes no methods for those. Enabling the axis's motor for its force limit doesn't help, because the motor then wins, and the axis is a velocity motor, not a spring.

  Vertical option 2 was a velocity motor on Y, steered by the controller and limited to the maximum thrust. It would keep the sinking but lose the sag, because a velocity motor cancels gravity whenever it is within its limit. Neil wants the sag, because it makes the player feel heavy, and shows that the platform is a physical thing that weight can push down.

  The horizontal option was a velocity motor. Without the drive's fade-out, the platform reached top speed in 21 ticks, and the platform riding probe failed: the player, dropped 3 tiles onto the platform, landed on its very edge and was left behind. No in-engine test drops a player onto a moving platform. With the fade-out on the force limit, the probe matched the force version to every printed digit, which is to say the motor was then exactly a force.

  A motor gave the platform nothing, in contrast with traction. Traction earns its place because its push lands on what the walker stands on, its target speed is reached when it brakes, and it resists pushes in the same tick. The platform's motor is anchored to the world, and its drive never brakes or reaches its target and has the rule that it never slows the platform when it is over top speed. The rule that came out of it: use a motor when its target speed binds (braking, holding a speed or a position against pushes) or when its push must land on another body. Otherwise use a force.

  While a platform that moves up and down was being tried, the player bounced on it each time it landed on it. This was not pursued; it belongs to the first vertically moving platform.

  To be checked first: whether the joint's linear spring has a force limit, which `MaxVerticalThrustFrac` needs.
- [ ] 3.7 The generalisation that started this: grip on other axes, against other anchors, with other gates. The joint gives these directly: axis (X, Y), anchor (`node_a`), gate (the enable flag) and limit (`force_limit`). Limits to know:
  - Godot exposes one symmetric force limit per axis. Jolt has separate minimum and maximum, which Godot doesn't expose, so a grip that pushes harder than it pulls isn't available.
  - The reaction always goes to the anchor in full. A push that nothing pays for stays a plain force, as air drive is now.
  - A second motor on the same axis against a different anchor needs a second joint.

  Ramping the target speed, to separate acceleration from strength, is the controller's business either way.

## 4. Decision

- [x] 4.1 Replace the traction stage with joint motors? Decision (Neil, 2026-10-13): yes, with drag retained as our own force (2.1). Claude recommended it. The remaining items of 1.4 are open questions in [movement.md](../designs/movement.md).

  It was done in two parts, in one pull request. Part one removes the traction stage: `World.ApplyTraction` and `TractionTests` are deleted, the motor is the only way, and `World.Step` only adds drag and passes on each body's impulse. The in-engine tests already state the goals that `TractionTests` did. Part two is section 3, discussed after Neil had read part one's diff.

## Notes

A warning was seen while probing: "Jolt Physics job system exceeded the maximum number of jobs". It is unrelated, because it appeared just as often with traction as with the motor: once in 16 runs of `--probe=ride-robot` with traction, and once in 16 with the motor. Its cause is unknown. It is to be watched (`001 §1.3` already asks for stability to be watched).
