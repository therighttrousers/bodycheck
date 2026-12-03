# 043: Triggers, actions and scripts

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

Inciting event (2026-11-04): breaking the first slice, "The call and the lock-in" (issue #142), into parts. The slice needs the first parts of issue #139, namely trigger areas laid out in LDtk, and story beats. The call plays in the level `Outside`, from fire-once triggers that start the Voice's dialogue, each clearer than the one before. In `Entrance`, a trigger that the player can't avoid has the Voice speak, then slams the door shut behind the player.

Goals:

- Where possible, ordinary gameplay drives story beats, so that the player retains a sense of agency. The game is about agency (Neil).
- What happens runs on game time, inside the tick, in a known order, as controllers do. Nothing depends on when frames are drawn.
- A level designer wires a beat in LDtk from a few kinds of control entity, each read and validated like the rest of the level data. C# is for what wiring can't say.
- The control entities are a small language, so language design applies to them: uniformity and compositionality. Each kind does one thing well, and the kinds combine (Neil).
- Leave room for what later slices need: the interact input, scripted input for the takeover, inventory, and robots that wake. None of them is designed here.

Anti-goals:

- A scripted camera. Overriding what the player chooses to look at needs a good reason (Neil). The door's trigger is placed so that the door is in view when it shuts (§6.4).
- Saving state, which is the game state's job (issue #2). Until then, state is stored in memory, and rebuilding the world forgets it.

## 1. The language

- [x] 1.1 The language's pieces (Neil). Every entity that a route can reach responds to actions from the LDtk enum `TriggerAction`: `ToggleOnOff`, `On`, `Off`, `ToggleOpenClose`, `Open`, `Close` and `Default`. A kind that does one thing responds to `Default`. A running action finishes at some point, and whatever ran it can wait for that.

  The control entities are in the `Control` layer:
  - **`Trigger`** runs its `Action` on its `Target` when it is touched, or on `Default`. It finishes when that action does. It can be `Once`.
  - **`Sequence`**, on `Default`, runs each of its `Actions` on the matching one of its `Targets` in turn, each when the one before has finished. It finishes when the last one does. It can be `Once`.
  - **`Fanout`**, on `Default`, runs each of its `Actions` on the matching one of its `Targets`, all at once. It finishes when all of them have finished. It can be `Once`.
  - **`Dialogue`**, on `Default`, presents the title `DialogueTitle` of the dialogue file `DialogueFile`, garbled by `Garble` (`044 §3`). It finishes when the dialogue does.
  - **`Script`**, on `Default`, runs a temporary instance of the C# class it names (§5).
  - **`Respawn`**, on `Default`, becomes the player's respawn. For respawns as they are now, see §4.4.

  Entities with bodies respond to actions too, through their controllers (§2.1): the `VerticalDoor` responds to `Close`.
- [x] 1.2 With these pieces, a beat is mostly routing, and the first slice needs no script. `Entrance` wires a `Trigger` to a `Sequence` of the Voice's `Dialogue` and then the door's `Close` (Neil).
- [x] 1.3 Routes are checked when the world loads. LDtk lets `Target` be any entity, so the reader checks that each target's kind responds to the action, and rejects the level if one doesn't. Each kind lists the actions it responds to. (Claude, agreed by Neil.)
- [x] 1.4 Only kinds that respond to a single action accept `Default`, so that `Default` never stands for one of several actions by convention. This was Claude's, agreed by Neil if the check is cheap. A `Trigger` is such a kind, because being touched is not an action.

  How it is checked (Claude): with the list of actions each kind responds to, which §1.3 needs anyway. The list is plain data, a table by kind, not found by reflection or by a second interface. A kind's list is either `Default` alone, or actions that don't include `Default`. A test checks the table against that rule once, and from then on §1.3's check enforces it in every level at no cost.
- [x] 1.5 `Sequence` and `Fanout` store their steps as two arrays, `Targets` and `Actions`. LDtk can't pair them. The reader checks that they are the same length.

  Decision (Neil): the two arrays, with that check. Pairing them by eye is easy up to about five steps, and a longer one should be rethought in a graphical language anyway. `Sequence` and `Fanout` nest.

  For the record, the alternative: each step is a `Trigger` that binds one target to one action, and `Sequence` and `Fanout` take only `Targets`, all run with `Default`. It is more uniform, but a beat of three steps needs three more entities.
- [x] 1.6 No cycles (Claude, agreed by Neil). A route that leads back to where it started could run forever within a tick, so the reader rejects a level whose routes (`Trigger` to target, `Sequence` and `Fanout` to each target) have a cycle. When something needs repetition, repetition becomes a kind of its own.
- [x] 1.7 What happens when an action is requested of an entity that is still running one? A `Trigger` that isn't `Once` may be touched again while its target is still running, and two routes may reach one entity.

  Options:
  - ignore the new action until the first finishes, and finish when the first does;
  - run it again alongside;
  - restart.

  Claude proposed ignoring it for everything that runs others. Neil's view was that a `Sequence` or a `Fanout` always runs on `Default`, alongside any run in progress, because what it runs comes down to controllers, and controllers decide for themselves. A `Trigger` differs from them in that it is touched, and a touch while it is running is ignored.

  Decision (Neil): a running `Trigger` ignores a touch or a `Default`, and that ignored `Default` finishes when the run in progress does. A `Sequence` or a `Fanout` runs every `Default`. A controller decides for itself: for a door that is already closing, for example, the action finishes when the door closes. A `Script` runs every `Default`, as a `Sequence` does, because it is never touched (Neil).

  Neil can't yet tell whether the rule for `Trigger` is right in every race, and has no reason to think it wrong. It is to be revisited when such a race comes up.
- [x] 1.8 `Once` is a field of each kind that runs others. A `Once` entity that has run doesn't run again. Saving `Once` needs the game state; until then, it is in memory.
- [x] 1.9 State that an action changes, such as what a toggle toggles, belongs to the controller that responds to the action, which also makes sure it is saved (Neil). The router stores no such state, so that persisted state isn't spread between the router and the controllers.
- [~] 1.10 Policies for re-entry (Neil): an easy way for a controller, or a runner, to say for each action what happens when it is requested again while running. It is to be test-driven with the `Trigger`'s `Default`.

  The policies so far, with names given by Claude:
  - run alongside: what `Sequence`, `Fanout` and `Script` do;
  - join: runs nothing and finishes when the run in progress does, as `Trigger` does;
  - ignore: runs nothing and finishes at once;
  - queue: runs again once the run in progress finishes.

  Claude's sketch: one small type per action, which stores the `ActionTask` of the run in progress and is given the policy and a function that starts a run, so that a controller's response to an action is one line.

  Which of these policies are needed, and their names, are open.
- [~] 1.11 `Impulse` (Neil): a control entity that responds to `Default` by giving a body an impulse, for the player's push at the spawn in `Outside`. Its fields are to be decided.
- [ ] 1.12 Actions every tick (Neil). A later `Force` control entity, such as for wind, would act on every tick that a body is in a trigger, not just once per touch. It is not designed now.

## 2. Running actions

- [x] 2.1 Controllers respond to actions, not entities, because behaviour is a controller's (Neil, Claude). A control entity has no body and no controller, so `Simulation` builds a small runner for each from its configuration. Controllers and runners both have one interface for running an action.
- [x] 2.2 Responding to an action records it, and the controller acts on it in its next `Apply`, so that the tick's order holds. The `Dialogue` runner asks the game's dialogue interface to start, and `GameModeManager` changes mode at its own point in the tick. (Claude, agreed by Neil.)
- [x] 2.3 Running an action is awaitable: whatever ran it can wait until it finishes, so that a `Sequence` can run its next step (Neil). Actions finish as follows:
  - a door's `Close`: when the door is frozen shut;
  - a `Dialogue`: when the dialogue ends;
  - a `Respawn`: at once;
  - a `Script`: when its method returns;
  - a `Trigger`, `Sequence` or `Fanout`: as §1.1 says.
- [x] 2.4 What is awaited?

  Options:
  - (a) `Task`, with `async` and `await`. Rejected: Godot's C# sets a `SynchronizationContext` on the main thread that runs continuations when Godot processes them, not at a point in our tick. How and when it does so is to be checked.
  - (b) An awaitable of our own, whose continuations the world runs at a fixed point in its tick. `async` methods can return it through a method builder of our own, and scripts use it too (§5.1). Chosen.
  - (c) Godot's `ToSignal`. Rejected: its continuations run whenever Godot emits the signal. Signals go on while the tree is paused, so an action could move on behind the menu. Godot's timers have their own rules for pausing and time scale. Godot logs an exception in a continuation instead of failing the tick, so the tick's deferred actions would run against a broken state.

  Rejecting (c) gives up awaiting any Godot signal with no code of our own: the game's side of the dialogue interface turns Dialogue Manager's signal into something our awaitable completes.

  Decision (Neil): (b). Nothing awaited runs outside the world's tick, for the reasons below.

  Neil asked what goes wrong if continuations do run outside it, and Claude listed:
  - The engine's queries fail. Godot lets the space's direct state, which ray casts and shape queries use, be used only during the physics process; elsewhere it reports an error and returns nothing. `Entity.CastRay` and `Entity.Overlapping` go through it, and the door's slam casts a ray.
  - Some changes fail while the engine reports its step, which is when it emits area signals. Changing a body's freeze, shapes, layers or monitoring then is refused, with an error that says to defer the change.
  - Forces and impulses set in `_Process` are still applied, at the next step. A frame may come after several ticks or after none, so how often they are applied would depend on the frame rate. They would also come after the controllers had already run for the tick. The convention that `_Process` only changes what is drawn or heard exists to rule this out.
  - What runs while the tree is paused, such as a node that processes always, would move actions on behind the menu.
  - An exception would not fail the tick, so the tick's deferred actions would run against a broken state.

  How to make an awaitable of our own, as Claude described it: C# awaits any type with a `GetAwaiter()` whose result has `IsCompleted`, `OnCompleted` and `GetResult`. An `async` method can return any type that names a builder with `[AsyncMethodBuilder]`: a class with `Create`, `Start`, `SetResult`, `SetException`, `AwaitOnCompleted` and `Task`, which the compiler's state machine calls.

  Claude's sketch:
  - An `ActionTask` is finished once, and holds its result or its exception.
  - Its awaiter's `OnCompleted` never runs the continuation itself, but adds it to the world's queue. The world runs the queue at the point of §2.5, until it is empty, so a chain that finishes at once runs in one tick (§2.6).
  - Waiting on game time is an `ActionTask` that the world finishes when enough game time has passed, counted in played ticks. Waiting for no time finishes at the next tick, so that a loop can't spin within one tick.
  - Something outside the tick, such as Dialogue Manager's signal, may finish an `ActionTask`. That only adds its continuations to the queue, so they still run in the tick.
  - Rebuilding the world drops the queue, and the state machines waiting on it are then collected.

  To watch for: a script that awaits a `Task` would resume in Godot's `SynchronizationContext`, outside the tick. Scripts must await only `ActionTask`s, which a test or an analyzer could check.
- [ ] 2.5 Where in the tick do awaited actions resume and touched triggers fire?

  Options:
  - before any entity steps, so that what they start acts in the same tick as the controllers;
  - after the entity steps and their deferred actions, beside the respawns' update, so that what they start begins with the next tick's controllers.

  Claude favoured after: it leaves controllers alone in their part of the tick, and the delay of a tick can't be felt.
- [ ] 2.6 Does a chain of actions that finish at once, such as a `Sequence` of respawns, run to its end in one tick, or take a tick a step? Claude favoured one tick, so that wiring adds no delays of its own. §1.6 keeps such a chain finite.
- [~] 2.7 Only played ticks run routing. A dialogue finishes while the game is paused for it, and what waits for it resumes at the next played tick. Rebuilding the world drops everything in progress along with it. An exception in an action fails the tick, as one in a controller does.

## 3. Where it lives in Core

- [x] 3.1 A new subsystem, `Scripts` (Neil), contains the routing, the runners of the control entities, and the C# scripts.
- [x] 3.2 Dependencies (Claude, agreed by Neil). `Simulation` uses `Scripts`, to build the runners and to resume them in its tick. Controllers respond to actions, so the interface for running an action can't be in `Scripts` if `Scripts` uses `Controllers`.

  Proposal: the interface is in `Entities`, beside `IController`, as a default interface member that responds to nothing, so that only controllers that respond have it. `Scripts` uses `Entities` only, and a C# script acts on an entity by running an action on it through the routing, not by reaching its controller. There is no cycle.
- [x] 3.3 The dialogue backend is an addon in the game, so the `Dialogue` runner reaches it through an interface that Core defines and the game implements (Neil), as `IAssetLibrary` does for assets.

## 4. Touch

- [~] 4.1 What is a `Trigger` in the engine?

  Options:
  - (a) An `Area3D` subclass on the `Trigger` physics layer, which already exists (Neil). The engine finds the overlaps, any kind of body can be detected, and the collision debug view shows it.
  - (b) A box test in code, as respawns are found now: each tick, `WorldNode` measures the gap between the player's box and each respawn's box. Its timing is plain, but it detects only what the code measures, and it is a second way of doing what the engine does.
  - (c) A shape query each tick, with the space's `IntersectShape`. It uses the engine's broadphase without a node, and costs a query per trigger per tick.

  Leaning (Neil, Claude): (a).
- [~] 4.2 How do touches reach the tick? Godot emits `body_entered` when the engine reports its step, which is outside the order of our tick.

  Options:
  - (a) Poll (Claude): at the point of §2.5, each trigger reads `GetOverlappingBodies`, which is as of the last step, and compares that with the bodies it held at the last tick, which it keeps. A body that is in it now and wasn't then has touched it.
  - (b) Handle `body_entered`, and queue the touch for that point (Neil).

  Both need what a trigger holds, so neither is hard (Neil). (a) has no handlers whose order matters. To be checked: that Jolt's areas update their overlaps in the step, and the cost of polling a few dozen triggers.

  Tunnelling, raised by Neil's question: an area's overlaps come from where bodies are at the end of a step, with no continuous detection, so both options miss a body that crosses a thin area within one step. A trigger must be as thick as the distance that anything which must set it off moves in a tick. At 60 ticks a second, a body at 30 tiles a second moves half a tile. To be checked with a test that throws a body through a thin trigger.
- [ ] 4.3 What can set a trigger off?

  Options:
  - the player only, found among the overlapping bodies;
  - a physics layer of the player's own, so that the trigger's mask filters, which [the root's doc](../../src/BodyCheck.Core/architecture.md#physics-layers) prefers;
  - a mask per trigger in LDtk, for later uses such as a block on a pressure plate.

  Claude's view is that the player only is enough for the first slice.
- [ ] 4.4 Triggers, not distance, make respawns current (Neil), so that designers don't have to shape a level around the respawns' reach. A respawn is the target of the triggers that make it current, which §1.1 already allows. For the migration, a respawn that no trigger targets could make a default trigger around itself, shown with the control entities on F2. This is not in the first slice; respawns keep their reach until then.

## 5. Scripts

- [~] 5.1 A `Script` runs a temporary instance of a C# class (Neil), made for each run and dropped when the run finishes. The class's method is `async` and returns the awaitable of §2.4, so it can wait for actions, for time on the game's clock, and for dialogue.

  Earlier options, now settled by the routing's need to await:
  - a class stepped each tick, as a controller is, which makes a sequence a hand-written state machine;
  - C# iterators, which can't return values or `await` other methods.
- [x] 5.2 How does a `Script` name its class? It contains a fully qualified class name, `FullyQualifiedClassName`, and the reader checks that it names a class that is a script. The name is required, because a `Script` with none does nothing (Claude, done by Neil). Renaming a class breaks the levels that name it. The load-time check, together with a test that loads every world, makes that a failure in CI rather than in play.
- [ ] 5.3 What can a script reach?

  Options:
  - an interface given to the script, with what scripts use, such as running an action on an entity, waiting on the game's clock, and `IDefer`;
  - the `WorldNode` itself.

  Claude favoured the interface: a script, like a controller, then can't reach past what it is given, and tests can give it a fake.
- [x] 5.4 Neither a script nor anything awaited can be saved partway. One that is in progress when the game saves restarts from the game state. So scripts and chains stay short.

## 6. The door

- [x] 6.1 The door is a `VerticalDoor`: a plain `Entity`, drawn for now as the debug box, with a new `DoorController` and no animation yet. Cues don't need a subclass (Neil).
- [x] 6.2 The door responds only to `Close`: it slams down and then beeps, as two cues. `Close` finishes when the door is frozen shut.
- [x] 6.3 What holds the door shut?

  Options:
  - (a) A `StaticBody3D`, or an `AnimatableBody3D` to move it. Nothing would ever move it. It is cheapest in the engine and is touched as tiles are. But it isn't an `Entity`, so it has no controller, no cues and no features, and the world doesn't step it. It is a kind of body with its own path through every part of the code, and its slam would be animated rather than pushed by forces, which goes against [the high-level design](../designs/high-level-design.md#simple-newtonian-movement-and-combat).
  - (b) An `Entity`, frozen once shut, with the same entity, controller and cues throughout. Unfreezing it later would let it open. Changing a body's freeze changes its motion type in the engine, so it is done through `IDefer`, and the bodies anchored to it, such as a player standing on it, may need their motors anchored again. To be checked with Jolt.
  - (c) An `Entity` held by its controller, very heavy, with a strong drive and no freezing. It is the purest Newtonian answer, but anything strong enough to push it can push it, and holding still against a push may jitter.
  - (d) From Neil: an `IEntity` that a `StaticEntity` and a `RigidEntity` both implement, so that a static door could have a controller. Rejected: implementing the interface twice is tedious and fragile, and the slam would still be animated.

  Decision (Neil): (b), simplified. The controller slams the door with an impulse, and freezes it once it has settled where a ray cast down from it found the floor. The door is locked on the X axis, so that nothing pushes it sideways. It must not be a target for the phase, which now takes any entity in reach. Both need new `BodyTuning` properties, beside `CanBeCarried`. Whether the door starts frozen while open is left to the implementation.
- [x] 6.4 No scripted camera (Neil). The trigger that shuts the door is one that the player can't avoid. It is past the door, close enough that the door is in view when it slams, and far enough that the player is never under it.
- [ ] 6.5 Stretch: the door explains why it can't open, from a trigger in front of it, with no interact input. It would use a `Dialogue` with the door as its speaker, when `Dialogue` gets a `Target` for a speaker (Neil).

## 7. Related, not decided here

- 7.1 `044` covers dialogue's backend, its mode in the game, its files, its text box and the garble.
- 7.2 Saving what has run, and each controller's state, waits for the game state (issue #2).
- 7.3 The interact input, scripted input and inventory (issue #139) wait for the slices that need them.
