# 046: Actions as async methods

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event (2026-11-04) was issue #160, `ActionTask` and its queue. Neil, thinking ahead to the door (issue #163), asked how a `DoorController` would wait for its door to finish closing. Under `043 §2.2`, a controller records an action and acts on it in its next `Apply`, so the door would keep the `ActionTask` of the close in progress in a field and finish it by hand. Neil found that unsatisfying. With `async` and `await` for actions, he wants to write `public async ActionTask Close()`, with all of its logic in it (the ray cast, the impulse and the wait while watching the door settle) and no `new ActionTask`.

Goals:

- An action that takes several ticks reads as one method, as a script does (`043 §5.1`).
- No hidden state says which world a task belongs to.
- What awaits still resumes inside the world's tick (`043 §2.4`).

Closed on 2026-11-05. Outcomes are in the architecture docs: the root's conventions, and those of Core, `Controllers`, `Simulation` and `Tasks`.

## 1. Async actions

- [x] 1.1 Decision (Neil): a controller's response to an action may be an `async` method that returns an `ActionTask`. Such a method runs where the world runs its queue rather than in the controller's next `Apply`.

  This supersedes `043 §2.2` for controllers. The `Dialogue` runner and `GameModeManager` are unchanged. What a controller does every tick stays in `Apply`, and a controller whose `Apply` and async actions drive the same body keeps them out of each other's way.

  Neil asked whether this is reasonable, and Claude answered yes: it is what the awaitable is for, and controllers respond to actions as scripts do (`043 §2.1`). The costs are the two places a controller acts; that the order of resumptions follows the order in which tasks finish; and that a method in progress is not saved (`043 §5.4`), so an action sets the state that persists itself (`043 §1.9`).

- [x] 1.2 Where the queue runs (`043 §2.5`): after the entity steps and their deferred actions, before the engine's step, on played ticks, and only while controllers are enabled (Claude, agreed by Neil).

  Every controller has run by then, so an async method's action changes a body at once, such as freezing the door, with no `IDefer`, and its impulses act in this tick's step. It sees what this tick's deferred actions changed, which a controller doesn't.

- [x] 1.3 Which queue does a task belong to, without the action naming the queue?

  Options:

  - (a) A current queue, set by the world around its tick. It is ambient state, but making a task outside the tick becomes an error.
  - (b) One static queue for the game, as `Features.Current` is. Rebuilding a world has to clear it, and two worlds at once break it.
  - (c) Tasks with no queue, which take one when awaited, down a chain whose top the world hands its queue. It is hidden machinery, and a chain that nothing hands to a queue never resumes, silently.
  - (d) The world's tick passed as a parameter, an `ITick`, as `IDefer` is to `Apply`: `Close(ITick tick)`, with `await tick.NextTick()` or `await tick.Wait(seconds)`.

  Decision (Neil): (d). Which queue is always the one passed, and the compiler checks it.

- [x] 1.4 Only Core makes and finishes `ActionTask`s: the queue's waits and async methods' tasks. Nothing else writes `new ActionTask` (Neil).

  How the game finishes a task from outside the tick, such as when Dialogue Manager's dialogue ends (`043 §2.4`), is for the dialogue interface (issue #164).

- [x] 1.5 An `ActionTask` has no result for now (Claude, accepted by Neil), because nothing that awaits one needs a value yet. A generic one comes when something returns a value, such as a dialogue's choice.

- [x] 1.6 Failing a task fails the tick (`043 §2.7`) (Claude, accepted by Neil). The queue throws the exception when it next runs, whether or not anything awaits the task, and then forgets everything queued.

  A method's task fails if the method awaits anything but an `ActionTask`. Awaiting something else would resume the method outside the tick, so the rule of `043 §2.4` is checked as it runs.

- [ ] 1.7 Should `IDefer` become awaitable points of `ITick`? (Neil asked.)

  Async code needs no `RunAfterEntitySteps`, since it runs after the entity steps. A wait made before the queue's run, such as `NextTick` in `Apply`, finishes in that tick's run, so `Apply` could await one for its one-tick work. That work would then run after all of the tick's deferred actions rather than in turn with them, and only on played ticks.

  Neil tried it on the phase's moves, with an async method that awaited nothing. Such a method runs at once, so the moves weren't deferred.

  `RunAfterPhysicsStep` has no counterpart. The queue never runs before the entity steps, so it can't land a change such as gravity that controllers reckon with. `IDefer` and `ITick` would be one mechanism if the queue also ran at those points and `ITick` offered them to await.

  Claude: not until a second use needs it.

- [x] 1.8 When does a controller respond to an action with an async method, and when from `Apply`? (Neil, refined by Claude.)

  There are now two ways for a controller to run what takes several ticks. The first is `Apply` and `ApplyPaused` as the steps of a state machine, with the controller's fields and its small actions as its state. It gives full control of the state and the order of events. It is for entities whose actions are often interrupted or interact in tricky ways, such as the player; for machines that run continually; and for machines that run in paused modes. Its cost is that logic and state are apart, which the actions mitigate. It works and is well tested.

  The second is an async method. It hides the state machine behind a task and reads as a linear sequence of events, as scripts will. Its cost is implicit concurrency, which is hard to reason about. It is new.

  Neil proposed that a controller of an always-controlled entity, such as the player, respond to actions by returning at once. He also proposed that an async method beside an `Apply` that already runs actions wrongly splits its state from the controller's. Claude: what decides it is who changes the entity's state over time, since two writers to one body is where unseen interactions come from.

  Decision: a controller whose `Apply` drives its entity records the action and returns at once. A controller with nothing to do between actions may respond with an async method that contains the whole action. The two don't mix on one entity.

  What ran a returned-at-once action can still wait for it to end, such as with an async loop that watches the controller's state until `Apply` has finished it (Neil). But that is harder and not obvious. It is to be made easier when something needs to chain onto such an action, such as onto the player's, and not before, so that the need shapes the design.

- [ ] 1.9 Guidance on implicit concurrency in async actions and scripts (Neil). It is to be written once the router, the door and scripts have used them.

- [x] 1.10 What was `ActionTask` is general (Neil). Nothing in it is about actions, or even games: it is tasks that resume only on a tick, with a scheduler its owner runs once a tick and a clock that counts the ticks it runs. Only the wording said game time and the world.

  Decision (Neil): keep it general and doing one job, renamed for that. `ActionTask` is `TickTask`, `ActionTaskMethodBuilder` is `TickTaskMethodBuilder`, and `ActionTaskQueue` is `TickScheduler`, since it is both the queue and the clock. `ITick` stays.

  It moves out of the root into a subsystem of its own, named `Tasks` rather than `Task`, which would hide .NET's `Task` inside Core's namespaces (Claude, agreed by Neil). The game's use of it, when in the tick it runs and on which clock, is `Simulation`'s. The items above keep the old names.
