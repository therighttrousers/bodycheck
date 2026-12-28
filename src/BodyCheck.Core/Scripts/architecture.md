# Scripts

Relevant decision records:
- [043: Triggers, actions and scripts](../../../docs/decision-records/043-triggers-and-scripts.md)
- [044: Dialogue](../../../docs/decision-records/044-dialogue.md)
- [045: Control entities in the world](../../../docs/decision-records/045-control-entities-in-the-world.md)
- [046: Actions as async methods](../../../docs/decision-records/046-async-actions.md)
- [047: `Once`, and routing actions](../../../docs/decision-records/047-once-and-routing.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [052: The talking door](../../../docs/decision-records/052-talking-door.md)
- [054: Scoped ticks](../../../docs/decision-records/054-scoped-ticks.md)
- [056: Scripts for entities](../../../docs/decision-records/056-scripts-for-entities.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [064: Starting again at a respawn](../../../docs/decision-records/064-starting-again-at-a-respawn.md)
- [065: Persisted game state](../../../docs/decision-records/065-persisted-game-state.md)
- [066: Actions that name what they do](../../../docs/decision-records/066-actions-that-name-what-they-do.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [099: The first repair](../../../docs/decision-records/099-first-repair.md)
- [105: Creating entities while the game runs](../../../docs/decision-records/105-creating-entities.md)
- [108: Entities that take part in a cutscene](../../../docs/decision-records/108-cutscene-participants.md)

## What it is

This subsystem runs the control entities. Control entities are a small language in which a level wires its story beats together. Each kind of control entity that runs other entities has a runner here, and a runner runs actions on its targets. A runner finishes in the way its kind defines (`043 §3.1`).

The subsystem also defines what a script is: C# code that a `Script` entity names. Scripts are for what wiring control entities can't express. The subsystem also defines what a script can see in the world and what it can do there (`043 §3.1`, `051 §1.2`).

## What it is not for

What a body does when an action reaches it belongs to that body's controller. The scripts themselves are the game's content, so they don't live here. Reading and checking routes is the job of the world's data, and building runners from routes is the simulation's job, as is deciding when touches are polled. Tasks and their scheduler, in general, belong elsewhere.

## Runners

A runner receives its steps as `Call`s (`045 §3.3`, `047 §2.3`). A `Call` pairs an action with a function that returns the `IActionTarget` that runs it, so a runner knows nothing of ids or configurations. The function is called each time the step runs, so a runner can be built before its targets. That allows a route to lead back to its own trigger, to turn it off (`099 §4.1`). `Call` is the only place that maps a `TriggerAction` to the target's method for that action.

Each runner runs its steps on the `ITick` it is given, and returns a `TickTask` that finishes as its kind defines (`043 §2.3`).

A runner implements only the actions it responds to: `IActionTarget.Run`, `IActionTarget.Show`, or the switching actions. A runner holds only what its kind needs to decide whether to run. What an action changes belongs to the controller that responds to the action, not to the runner (`043 §1.9`).

A `Sequence`, a `Fanout` and a `Script` start a new run on every `Run`, alongside any run already in progress (`043 §1.7`), because what they run ends up at controllers, and controllers decide for themselves what a second request does. A runner that behaves differently when asked again declares that with a `ReentrantTask`, in one line. A `Trigger` and a `Once` join the run in progress when asked again.

### Sequences and fanouts

`SequenceRunner` runs its steps one at a time. It starts each step after the previous one finishes, and it finishes when the last step does. `FanoutRunner` starts all its steps together, in their listed order, and it finishes when all of them have finished.

### Switched runners

A `Trigger` and a `Once` run their step only while their switch is on. The switch is stored as its `ISwitchState` in the game's state, and it outlives the world. The runner is the only thing that writes that switch (`065 §1.6`).

`TriggerRunner` runs its step when it is fired and the switch is on. It finishes when its step finishes. Firing it while its step is running starts nothing new (`043 §1.7`). Turning the switch off doesn't stop a run that is in progress.

`TriggerRunner` responds to `TurnOn`, `TurnOff` and `ToggleOnOff`, and those three finish immediately. It doesn't respond to `Run`, so a route can switch a trigger on or off, but can't fire it. Only the player fires a trigger (`047 §1.1`, `052 §1.1`).

`OnceRunner` runs its step on `Run` when its switch is on, then turns the switch off at the end of its step, not at the start, so that a world rebuilt while the step runs runs it again from the start instead of leaving a beat half done. A `Run` that arrives while the step is running finishes when that run finishes. A `Run` that arrives after the switch has turned off finishes immediately (`047 §1.2`).

Like `TriggerRunner`, `OnceRunner` responds to `TurnOn`, `TurnOff` and `ToggleOnOff`, which lets a route arm it again.

## Dialogue

`IDialoguePresenter` shows dialogue. The game implements it with its dialogue backend (`043 §3.3`), so that Core knows nothing about the dialogue backend or the game's presenter. To show a dialogue, it receives a tick, a dialogue file's name, a title in that file, and the entities the dialogue is about. Showing returns a task that finishes when the dialogue ends.

The dialogue may ask its entities for actions through their controllers, and those actions run on the tick the presenter was given (`063 §3.3`).

The presenter plays no cutscene of its own. Whatever shows a dialogue requests a cutscene itself, if it wants one, so that the game's modes know nothing about dialogue. Dialogue without a cutscene, such as a callout, can be presented the same way (`051 §3.5`).

`IDialoguePresenter` also says whether a file contains a given title (`044 §5.2`). A world calls this when it is built, so a wrong file or title fails then, not when the dialogue is presented.

`DialogueRunner` handles a `Dialogue` control entity. On `Show`, it shows its title from its dialogue file, about the entities it is given. It requests a cutscene while the dialogue is shown, as a script would, and it finishes when the dialogue ends (`043 §2.3`, `050 §1.4`, `051 §3.5`). Each `Show` shows the dialogue again, queued after any dialogue already presented or waiting. Calls are not joined.

## Scripts

A script is a class that implements `IScript` (`043 §5.1`). Its one method, `Run`, is usually `async`. It receives an `IScriptWorld`, and the task it returns finishes when the script does. A new instance of the script is made for each run, and the instance is dropped when its run finishes, so a script keeps nothing between runs.

`ScriptRunner` makes a new script on each `Run`, and it finishes when that script finishes (`043 §1.7`). It also makes a new script to [restore](#restoring-what-a-script-did) what a finished one did.

### Where scripts come from

The scripts belong to the game and live in the game's project, so that level designers seldom need to touch Core (`051 §2.2, §2.3`, `056 §2.3`).

`IScriptLibrary` makes scripts by the name a `Script` entity gives. The game implements it, as it implements `IDialoguePresenter`, which hands the world what it needs from the game, so a test's dependencies are plain (`051 §2.2, §2.3`, `056 §2.3`).

`IScriptLibrary` also says whether a name belongs to a script that receives entities of given classes. The world checks its scripts this way when it is built, before it has any entities.

A script receives the entities its `Script` entity gives through its one public constructor, as `ScriptArguments` defines (`056 §2.2, §2.3`). A constructor parameter whose type is an entity type receives the next entity, and that entity must be of the parameter's type. A last parameter of type `IReadOnlyList` of an entity type receives all the entities that are left, each of which must be of its element type. That lets a script declare that it is about any number of entities. Every entity given must be received by some parameter, and a script with no entity parameters receives no entities.

Any other constructor parameter receives a service that the game supplies for its type, such as the game's state, so that a script can use the game's own types while Core knows nothing of them (`091 §1.3`). The game's library gives `ScriptArguments` a function that returns the service for a type, and a parameter with no service makes the match fail, so the world's check when it is built catches it. Constructor parameters are a script's only arguments (`056 §2.2, §2.3`).

### What a script sees

The simulation implements `IScriptWorld`. It extends `IWorldView`, which is what controllers see. `IScriptWorld` adds the player's controller, the ability to request a cutscene, the world's `Tick`, every entity by id, the target of every entity's actions, and creating entities (`046 §1.3`, `063 §3.2`, `105`).

The script waits on the `Tick` to pass time. An action gets the tick as an argument instead (`046 §1.3`). Entities by id are for code that knows an entity only by its id, such as a dialogue's actions (`063 §3.2`).

Controllers don't see the player's controller, so only scripts can drive the player (`051 §2.4`).

Every script sees the same `IScriptWorld`, whatever it is about, because a narrower view would only get widened, one request at a time (`056 §2.5`).

A script sees none of the level's data. `IScriptWorld` has no rooms and no configurations, so that what a script does depends on the live entities and colliders in the world, like everything else does (`056 §2.6`).

### Creating entities

A script creates an entity with `IScriptWorld.CreateEntity`, from a `BodyConfig`. It can't create a control entity, because a script can already sequence, branch and wait, and the world checks routes only when it is built (`105 §1.1`).

The id of a created entity must be new, or `CreateEntity` throws. A script creates only one entity, ever, or derives each id from the id of an existing entity, such as one that it receives (`105 §1.2`).

`CreateEntity` is in `IScriptWorld`, not in `IWorldView` beside `RemoveEntity`, because controllers run while the world steps its entities, when none can be added. The world puts off a removal until the end of the tick, so a controller can request one.

### Restoring what a script did

A world that is built again is built from its levels' data and the game state, so it lacks what scripts created and has what they removed. A script puts that back in `IScript.Restore`, which does nothing by default (`105 §2.1`). `Restore` puts back the result of a run, and doesn't replay the run.

`ScriptRunner` records in the game state, as the `HasFinished` of an `IScriptState`, that a run of its script has finished. When a world is built, it calls `Restore` once for each script that has finished in this game. A script that was cut short isn't restored, and neither is one that never finishes, such as one that a `WorldStart` trigger runs for as long as the world lasts (`105 §2.2`).

A script that needs to know more in `Restore` keeps it in the game state itself, in a field for that script. Examples are how many times it has run, and whether something has undone what it did (`105 §2.2`).

`Run` must work in a world that `Restore` has changed. A `Once` turns off only when its whole step finishes, so a save made while a later step of a `Sequence` runs replays a script that has already finished (`105 §2.4`). The simplest way is for `Run` and `Restore` to call one method that returns the entity if it exists and creates it otherwise.

### Scripts about entities

A script sets the scope of its own runs. It makes a scope from its world's `Tick`, such as "while its entities are live", and waits on that scope, so the script ends when its entities go away. It ends through its `using` and `finally` blocks, while the entities are still whole. When a scope ends, it cancels the script and the route that awaits it. The world logs that cancellation as a warning, because a script is usually a beat with an end, so one cut short is worth noticing (`054`, `056 §3.6, §3.8`).

A script with no end of its own, which goes on as long as its entities last, loops with `While` instead. Such a script finishes when its entities go away, and it is usually doing a controller's job (`054`, `056 §3.6, §3.8`).

A script drives a body that has a controller through that controller whenever it can. It may push a body that has no controller. When it must push a body that has a controller, such as lifting the player for a powerup, it requests a cutscene first, so that the script doesn't fight the controller (`056 §2.4, §4.2`).

Requesting a cutscene first is guidance, not a rule. A script may push a controlled body outside a cutscene when that is the better trade-off. An example is wind in only one place, which could be nicer as a script than as support in Core. Once something like that is needed twice, it belongs in Core (`056 §2.4, §4.2`).

### Driving the player

A script drives the player by setting the player's controller's `ScriptedInput` (`051 §3.3`). `ScriptedInput` is input as the player would press it. The controller acts on it during a cutscene, and applies its own leniency and actions to it, so that a scripted run is one the player could make.

Helpers that wait for what the player does can be written on top of this as plain async code, which keeps scripts short (`051 §3.3`).

### Cutscenes

A script requests a cutscene with `IScriptWorld.RequestCutscene`. The request is a handle that the script disposes with `using`, so that the cutscene ends when the script ends, even if the script fails. A script that doesn't drive the player, such as one for a robot, needn't request a cutscene (`051 §3.1`, `§3.2`).

A cutscene request carries a `CutsceneOptions`, which says how the game should show the cutscene, such as with a letterbox, and which entities take part in it. The letterbox, black bars at the top and bottom, tells the player that their control has been taken away. Requests can overlap, as a dialogue's request does inside a script's request, so the options of overlapping requests are joined. `CutsceneOptions.Join` joins each field by that field's own rule. The rule for `Letterbox` is "or", and the rule for `Participants` is their union. The default options ask for nothing beyond the cutscene, and they are the join of no options. Adding a new option means adding a new field and its rule (`051 §3.6`).

`Participants` are the entities whose controllers should know about the cutscene, which they learn from `IWorldView.IsCutsceneParticipant`. A `DialogueRunner` gives the entities that its dialogue is about. A script that lists an entity can't also rely on what the entity's controller normally does, since a robot, for example, then stands still (`108 §1.1`).

### Running scripts

`RunningScripts` holds the scripts a world is running, in the order they started. The world keeps one, and every `ScriptRunner` runs its scripts in it. A script is listed until its run finishes, including when it throws or its scope ends.

## Open questions

Helpers for writing scripts are undecided (`051 §1.5`). One option is a fluent interface like `Promise`. Another is a small async library over what scripts and async actions see. The goal is that a wait such as "until the player is on the ground" takes one line. The helpers are to be shaped by writing scripts.

It is undecided whether anything besides a script's own timeout should stop a cutscene from lasting forever (`064 §1.2`, `§3.1`). For now, each script that waits for something it can't tell won't happen guards itself with a timeout. `RunRightOffLedge` is an example. The options are:
  - nothing more;
  - a timeout on every cutscene request, given when the request is made, such as in `CutsceneOptions`;
  - a debug key that cancels every script;
  - a warning in debug builds when a cutscene request lasts too long.
