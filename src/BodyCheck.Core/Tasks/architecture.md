# Tasks

Relevant decision records:
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [046: Actions as async methods](../../../docs/decision-records/046-async-actions.md)
- [047: `Once`, and routing actions](../../../docs/decision-records/047-once-and-routing.md)
- [044: Dialogue](../../../docs/decision-records/044-dialogue.md)
- [049: Doors and their stops](../../../docs/decision-records/049-doors-and-stops.md)
- [053: Cancelling tasks](../../../docs/decision-records/053-cancelling-tasks.md)
- [054: Scoped ticks](../../../docs/decision-records/054-scoped-ticks.md)
- [055: Unhandled task failures](../../../docs/decision-records/055-unhandled-task-failures.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)

## What it is

This directory contains tasks that resume only on a tick. A task is work in progress that can be awaited. An `async` method can return one, through `TickTaskMethodBuilder`. A `TickScheduler` runs the tasks. Its owner calls `Run` once for each tick, and calls `Stop` when it is done with the scheduler.

The code here knows nothing of games, worlds or engines. What a tick is, when it runs, and which clock waits count on are all decided by the owner.

## What it is not for

Don't put here the work that runs on tasks, such as actions, routing or scripts. Those belong to the code that uses the tasks. Don't put here the choice of when in a tick the scheduler runs, which is the owner's. Don't put here work on other threads. Don't put here work that should resume whenever something completes. .NET's `Task` is for both.

## Tasks and their scheduler

A `TickTask` finishes once: normally, cancelled, or failed with an exception. It has no result yet (`046 §1.5`). `TickTask.Finished` is a task that has already finished, for work that finishes at once. Only the scheduler and the method builder make and finish tasks, apart from `Finished` (`046 §1.4`). The scheduler makes tasks for its waits, and the method builder makes tasks for async methods.

A `TickScheduler` receives an unhandled sink, which receives failures that nothing has awaited, and optionally a cut-short sink, which receives cancellations caused by a scope ending. Without a cut-short sink, those cancellations are not reported. Tasks resume only during a call to `Run`, `EndScopes` or `Stop`, and tasks and their scheduler are for one thread. The owner calls `Run` with the length of the tick, on whatever clock the waits are to count. The scheduler's `Tick` property is the tick that its tasks receive.

`ITick` is what a task sees of its scheduler. Whatever starts a task receives the `ITick` to run on, so the scheduler a task belongs to is never hidden state (`046 §1.3`). Every `ITick` is a `ScopedTick`, and every `ScopedTick` makes its waits on its scheduler. So all the ticks of one scheduler count as one scheduler to its tasks, and a chain can await tasks from any of them. `Dt` is the length of the tick being run, which lets a task count time on the scheduler's clock (`049 §2.4`). `Time` is the scheduler's total run time, and a deadline is a `Time` plus an offset (`053 §3.3`).

## Async methods

An `async` method that returns a `TickTask` may await only `TickTask`s. Awaiting anything else would resume the method off the tick, so the method's task fails instead. The method runs at once, up to its first await of a task that hasn't finished. That task's scheduler then becomes the method's scheduler, so one scheduler runs all of a chain.

Nothing that awaits a task runs when the task finishes. The code after each `await` is queued on the task's scheduler. It runs later in the call to the scheduler in which the task finished, or in the next call if the task finished between calls. The scheduler keeps running such code until none is left, so a chain of tasks that finish at once runs to its end in one tick.

Before a method first awaits an unfinished task, it has no scheduler. A failure or cancellation in that period throws to the method's caller, as a method that isn't async would (`055 §1`).

## Waiting for time

`Wait(seconds)` finishes once that much time has passed on the scheduler's clock. The clock counts the ticks the scheduler has run, measured from the end of the last one. A wait of at least half a tick finishes in the run whose tick ends nearest its due time, so rounding never adds a tick. A wait never finishes in the run in which it is made. So a loop that waits can't spin within one tick, and a shorter wait such as `Wait(0)` finishes in the next run.

`NextTick` is a wait for no time. A task that the scheduler resumed gets the next run. A wait made before a run gets that run.

## Waiting for conditions

`While` checks its condition in each run of the scheduler, and finishes in the first run where the condition doesn't hold. If the condition doesn't hold when `While` is called, it finishes at once. Use it to wait for something that changes off the tick, such as the player's input to a menu, as well as for something that changes in the world.

`While` can also run a body. With an `Action` body, the loop runs the body once a tick while the condition holds. With a body that returns a task, the loop awaits that task. After such a body, the loop waits for the next run only if the body let no time pass. So "do this while that" is one call. A timeout is written as a deadline in the condition (`053 §3.3`).

`UntilCompleted` waits for a .NET `Task`, such as one from an engine plugin. It checks the `Task` in each run, so it finishes in the first run after the `Task` completes. If the `Task` failed, `UntilCompleted` fails with its exception, and if the `Task` was cancelled, it is cancelled. An async method can't await a `Task` itself, because the await would resume it off the tick. Polling keeps other threads away from the scheduler (`053 §3.2`). `Task.Delay` is no substitute for `Wait`. It counts real time on a timer, so it keeps running through pauses and ignores the game's speed. It resumes in whichever tick its thread's timing gives, and it outlives a stopped scheduler.

`All` finishes when every one of its tasks has finished. It enumerates the whole sequence before it awaits any task, so that a sequence that starts its tasks as it goes, such as a `Select` of calls, starts them all at once. There is no `Any`, which would finish when the first task does. The other tasks would keep running and act on the world, so a race used for a timeout needs a way to cancel the losers. Scopes are that way (`053 §3.3`).

## Scopes

`Scoped` makes a tick whose waits are cancelled once its condition stops holding. Whatever awaits a cancelled wait unwinds the same way it does when the scheduler stops. A scope can stand for a lifetime, such as "while the entity is there". It can also stand for a timeout, such as `tick.Scoped(() => tick.Time < deadline)`. A scope inside a scope ends when either scope ends, and it checks the outer condition first. So the outer condition can guard the inner one, such as by checking that an entity still exists before the inner condition reads it. Only the waits on a scope are cancelled. A method suspended on a task of another scope unwinds only once that task settles (`054 §1.4`).

A scope is nothing but the condition its waits carry. Nothing registers, links or disposes it. The scheduler records each wait with its tick's condition, and checks that condition when the wait is made, and again in each run before it checks whether the wait is due. So a wait is not finished in the run in which its scope ends. A wait made in a scope that has already ended is cancelled at once, not queued. A run settles waits in the order they were made. Settling a wait only queues what awaits it, so every condition sees the world as the run found it. A condition is called often, so it must be cheap and free of side effects.

A condition that throws ends its scope, and its exception goes to the unhandled sink (`055 §3`). The scheduler reports it once in each call to the scheduler that checks the condition, such as `Run` or `EndScopes`. It clears the record of thrown conditions at the end of every such call. A wait whose scope has ended is cancelled with a `ScopeEndedException`. That type lets the scheduler tell what a scope cut short apart from what stopping cut short.

`While` and `Scoped` both last while a condition holds, but they end differently. `While` checks its condition between steps, and when the condition fails, what comes after the loop goes on. It suits open-ended work, where the condition failing is the natural end, such as pulling bodies together while there are any. `Scoped` cuts a run short partway through a wait and cancels what awaits it. It suits work with a goal, such as a door closing. When a scope ends, the goal wasn't met, so nothing after the scoped work acts as if it were (`056 §3.6`).

`EndScopes` cancels the waits whose scopes have ended, and then runs what that cancellation unwinds. No tick passes, and no wait finishes. An owner calls it after a scope's condition stops holding, when the tasks in that scope must unwind now, while what their cleanup needs still exists (`056 §3.5`).

## Cancellation caused by a scope is reported

A task that a scope's ending cancelled can cut short work that nothing hears of. An example is a route's later steps after a script whose scope ended. So the scheduler gives such a cancellation to the cut-short sink, if nothing has awaited the task by the end of the call. It does this at the top of each chain, the same way it gives unhandled failures to the unhandled sink. When the owner gives a cut-short sink, a cancellation caused by a scope is never silent. Without one, it isn't reported. A cancellation caused by stopping is never reported, because stopping cuts everything short on purpose (`056 §3.6`).

## Stopping

`Stop` cancels every wait that hasn't finished. It then runs what awaits those waits, meaning the continuations that the cancellations queue, until nothing is left. Each method waiting on the scheduler unwinds within the `Stop` call, through its `using` and `finally` blocks, while what those blocks clean up still exists. Every suspended method waits, somewhere down its chain, on one of the scheduler's waits, so none is missed. A wait made after stopping, such as by a `finally` block, is cancelled at once. A stopped scheduler runs no more ticks, and `Run` throws once it has stopped. Calling `Stop` again does nothing, and `Stop` throws if the scheduler is running.

A cleanup that throws fails its method's task, like any failure. If nothing awaits that task, its failure goes to the unhandled sink once everything has unwound (`053 §1.1`, `§2.1`, `§2.2`, `055 §1.6`).

## Cancelled isn't failed

A cancelled task is never reported as unhandled. An async method that throws an `OperationCanceledException` is cancelled rather than failed, so a cancellation that travels up a chain is not reported as a failure on the way. Awaiting a cancelled task throws that exception, so cancelling a chain unwinds each method through its cleanup. A method whose cleanup throws anything other than a cancellation fails as usual. Only the scheduler cancels a wait, either when it stops or when the wait's scope ends (`053 §1.2`, `§1.3`, `054 §1.4`).

A single run can't be cancelled on request. A run that should end early either ends itself cooperatively, or runs on a scope that ends (`053 §4.1`).

A method that catches every exception also catches a cancellation, and then runs on until its next `await` throws again. That goes against the root's conventions (`053 §1.4`).

## Failures

A failed task throws its exception where it is awaited, as `await` does with any exception, so a failure unwinds its chain through its `using` and `finally` blocks. A task that failed, and that nothing has awaited by the end of the call in which it failed, is unhandled (`055 §1`). The scheduler gives each unhandled exception to the unhandled sink, in the order the tasks failed, so that a failure is never lost. Each chain is reported once, at its top. Everything else carries on in the same run. `Run` and `Stop` never throw a task's failure. A sink that throws makes `Run` or `Stop` throw.

## Re-entry

A `ReentrantTask` runs work with a rule for requests that arrive while a run is in progress, so that code that responds to requests can say in one line what a second request does. Its `Reentry` policy decides what a request does. Each request passes the function that starts a run, and the policy decides whether to call it. A request made during a run gets that run and starts nothing under `Reentry.Join`. Under `Reentry.Queue`, a request starts a run once the run in progress, and any queued before it, have finished. Queued runs follow one another in the order they were asked for. If the last run asked for fails or is cancelled, the queued run does not start. It fails or is cancelled with that run, and its start function is never called. A cancelled run has ended, so a later request starts a run of its own (`043 §1.10`).

Work that can run alongside any run in progress needs no `ReentrantTask`, and just starts its run. One `ReentrantTask` can serve several kinds of request, such as opening and closing a door. Those requests then count as runs of the same work. So under `Reentry.Join`, a request for one kind gets the run of the other kind (`047 §2.1`).

A request made while a run is starting throws `InvalidOperationException`, under every policy and even when no run is in progress. A run is starting until its start function returns, which an async start function does at its first wait. No policy can serve such a request. Under `Reentry.Queue` it would deadlock, waiting for a run that waits for it, but only when another run was in progress. So work that shares a `ReentrantTask` calls the work itself, not a request. A door's toggle, for example, starts the work of opening, not a request to open (`049 §3.1`).

## Open questions

- An `Ignore` re-entry policy may be added when something needs it. It would finish at once while a run is in progress (`043 §1.10`).
- Cancelling everything without stopping the scheduler is undecided. An example use is starting an important cutscene (`053 §4.2`). Two concerns are open. One is what is left half done, such as a door left unfrozen partway through closing, unless its `finally` freezes it. The other is whether waits made while unwinding are cancelled.
