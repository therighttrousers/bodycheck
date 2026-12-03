# 051: The scripted run at the spawn

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

Issue #167 (2026-11-06), the last of the slice #142, prompted this. At the spawn in `Outside`, the player starts up on the ledge and, in a cutscene, runs off it. This replaces the earlier plan, an `Impulse` control entity that pushed the player (`043 §1.11`), because a run gives the eye time to find the player before it falls, which a push doesn't.

Decided in the issue: there is no impulse, and the player spawns up on the ledge. During a cutscene, the player's controller acts on input from a script instead of the player's input, and the script makes it run off the ledge. That input comes in at `PlayerController.GetInput`, which gives no input in a cutscene for now (`050 §1.5`). `GameModeChanged` clears the player's leniency timers and buffered presses only at a cutscene's edges, so a scripted run and jump keep their own (`050 §4.3`).

What this needs that doesn't exist yet:

- A way to start a cutscene with no dialogue, since only the game's `GameModeManager` enters `Cutscene`, and it does so when a dialogue waits in the box.
- Something that holds the script: the `Script` control entity of `043 §1.1` and `§5`, which the reader rejects as not yet supported (`045 §5.1`).
- A way for that script's input to reach the player's controller.

Goals:

- The run goes through the player's own controller and actions, as the player's input would, so it moves, animates and sounds as play does, with no second writer to the player's body (`046 §1.8`).
- The first use of scripts shapes scripts as little as it can. What a script can reach grows when a script needs more.

Anti-goals:

- A `Force` control entity, such as for wind, which raises triggers that act on every tick rather than once per touch. It is for later.
- Input that owns its own presses across modes (#174).
- A scripted camera (`043 §6.4`).

Closed 2026-11-06. Outcomes are in `dialogue.md` and the architecture docs of Core, `Controllers`, `Simulation`, `Scripts`, `game` and `game/main`. Item 1.5, helpers for writing scripts, is open in `Scripts`.

## 1. What runs the run

- [x] 1.1 What sets the run off? A `Trigger` around the `PlayerStart`, which a player that starts in it sets off (`048 §1.5`). It goes through a `Once` to what scripts the run (Claude). This needs nothing new. Neil wired it to a `Script` naming `RunRightOffLedge` (§2.3).

- [x] 1.2 What scripts the run? Options:

  - (a) A `Script` control entity, running a C# class (`043 §5`). It is the mechanism already planned for what wiring can't say, and the first script is a small one to shape it with. It costs the most infrastructure: naming and making the class, and what a script can reach (§2).
  - (b) A control entity for this one need, such as `PlayerRun`, whose fields in LDtk would be its direction and how long, or until the player leaves the ground. It would be data only, with no C#. But the language grows a verb for each scripted move, and "until the player leaves the ground" is already logic.
  - (c) An action on the player's controller, such as a new `TriggerAction`. Rejected (Claude): actions name what a kind of entity does, and a run in a direction for a while doesn't fit `TriggerAction`'s verbs.

  Decision (Neil): (a). The control entities are a visual language for level designers. Keeping that language minimal, uniform and compositional requires design and, above all, watching it used, and entities like `PlayerRun` would get ahead of that. Cutscenes will need `Script` anyway, so this is the chance to build it. It may be that the language never needs to go beyond `Script`: Neil's kids can all code a little.

- [x] 1.3 What the run is (Claude, agreed by Neil): the script starts a cutscene, waits a moment so the eye finds the player, holds right until the player leaves the ground, lets go, waits until the player is on the ground, and ends the cutscene. The details are for playing. Neil writes the script, to get a feel for writing scripts.

- [x] 1.4 Where the player starts: up on the ledge, in the trigger of §1.1 (Neil).

- [ ] 1.5 Helpers for writing scripts (Neil): maybe a `Promise`-like fluent interface, or a small async library over what scripts and async actions can see, such as `IWorldView` or `Entity`. The aim is that a wait like "until the player is on the ground" is one line. Such helpers would have helped with the door's open and close. They are to be shaped by writing this script.

## 2. Scripts

- [x] 2.1 What is a script? Decision (Claude, built so with Neil's go-ahead): a plain class that implements `IScript`, with a constructor of no arguments. An instance is made for each run and dropped when it finishes (`043 §5.1`). It has one `async` method, `TickTask Run(IScriptWorld world, ITick tick)`, which is given what it can reach (§2.4) and the world's tick. The tick is passed apart, as it is to an action (`046 §1.3`).

  A `Script` runs every `Default`, alongside any run in progress (`043 §1.7`).

- [x] 2.2 Where do script classes live? The options were (a) Core, in `Scripts`, beside the runners, and (b) the game's project.

  Decision (Neil): (b), in `game/scripts/`, in the namespace `BodyCheck.Scripts`, so that level designers seldom need to dig into Core. Scripts straddle art and logic, so it isn't clear-cut. The tests are in the game's project (`031`), so they can run the scripts.

- [x] 2.3 How does the world find the class? Core can't name the game's types, but it could find them by name at run time in the loaded assemblies. In option (a), the world looks the name up in every loaded assembly when it is built, and fails if the name isn't a class that implements `IScript` with a constructor of no arguments. In option (b), the game gives the world a way to make a script by name.

  Decision (Neil): (b), an `IScriptLibrary`. It is a third instance of the pattern of `IDialoguePresenter` and `IAssetLibrary`: what a world needs from the game is given to it, so that a test's dependencies are plain when the test has to give them. The world checks each `Script`'s name against it when the world is built, as it checks dialogues (`044 §5.2`), so a wrong name fails in CI.

  For ease of writing levels, the field is `ClassName`, not `FullyQualifiedClassName` (`043 §5.2`). It holds the name without the namespace, for example `RunRightOffLedge`, and the game's library adds `BodyCheck.Scripts.` (Neil).

- [x] 2.4 What can a script reach (`043 §5.3`)? It is given an interface, so that it can't reach past it and so that a test can give it a fake. For the run, the script needs the player's controller, for its input (§3.3), whether the player is on the ground, and the cutscene (§3.2).

  Neil: `IWorldView` could move into `Controllers`, and give the player's controller. All of its users are in `Controllers`, except the simulation, which implements it and already uses `Controllers`. Claude: one user is outside, `IController.Ready(IWorldView)`, in `Entities`, since an entity holds its controller (`034 §1.5`).

  Option (a) was to move `IWorldView` into `Controllers` and give it the player's controller. `Ready` would come off `IController`, onto an interface in `Controllers` that the world tests each controller for, and scripts would get `IWorldView`, with the cutscene beside it. For it: there would be one view of the world for everything that runs in it. Against it: every controller could then drive the player, and `Ready` would become a type test.

  Option (b) was to keep `IWorldView` in `Entities` and give scripts a view of their own, `IScriptWorld`, in `Scripts`. It extends `IWorldView` with the player's controller and holding a cutscene, and the simulation implements it. `Scripts` then uses `Controllers`, a new arrow with no cycle, since `Controllers` uses only `Entities`. Controllers don't see the player's controller.

  Decision (Neil, as Claude suggested): (b).

## 3. The cutscene and the scripted input

- [x] 3.1 How does Core request a cutscene? Option (a) was a request that the game polls, as it does `WorldNode.PauseRequested` for a phase: `WorldNode.CutsceneRequested`, true while any script holds a cutscene. Option (b) was an interface that the game implements, as with `IDialoguePresenter`, through which a script starts and ends a cutscene.

  Neil: controllers won't request cutscenes. Scripts usually will, since they usually control the player, though a script for a rogue robot running around wouldn't. The world could keep the scripts that are running, as it keeps its entities. Claude: that separates running a script from holding a cutscene, and the world requests a cutscene while any script it runs holds one.

  Decision (Neil): (a), with the world keeping its running scripts. `GameModeManager` enters `Cutscene` while the world requests one or a dialogue waits, and leaves only when neither is the case. So a dialogue that ends partway through a script's cutscene doesn't end the cutscene.

- [x] 3.2 How does a script hold the cutscene? By a handle, which the script disposes with `using`, so that the cutscene ends when the script does, even if the script throws (Claude). Core keeps the handles held, not `GameModeManager` (Neil), because the game's mode state is for what Core doesn't read, such as, one day, what gives a cutscene its look, like a sepia filter for a cutscene set in the past.

- [x] 3.3 How does the script's input reach the player's controller? Options:

  - (a) The world holds the input. The script sets it on what the script can reach, and the player's controller reads it through `IWorldView` in a cutscene.
  - (b) (Neil) The script calls public methods on `PlayerController`.
  - (c) Scripts drive the player's actions directly, such as `RunAction`. Rejected: there would be two writers to one body (`046 §1.8`), and the run wouldn't feel like the player's.

  What do the methods receive? Input, such as `SetScriptedInput(new PlayerInput(XAxis: 1))`, goes through all of the player's logic (its leniency, edge detection and actions), so a scripted run is one the player could make. But it is low-level: a jump is a press held for some ticks. Intent, such as `Jump()` returning a `TickTask`, is easier to write with. But it is either a second writer to the body or an action recorded for `Apply` that the script waits on, and `046 §1.8` leaves that until something needs it.

  Decision (Neil, as Claude suggested): (b), with methods that receive input. The scripted input is stored in the controller, which is its only reader. The controller clears it when a cutscene ends, in `GameModeChanged`, beside what it already does there. A library of helpers, written on these methods as plain async code, keeps most scripts short while leaving them full control when they need it (§1.5). The tests may suggest the library's shape.

- [x] 3.4 Scripted input during a dialogue: the player's controller acts on it, since a dialogue is a cutscene, and the input is none unless a script sets it (Claude).

- [x] 3.5 Dialogue's cutscene (Neil). `GameModeManager` entered a cutscene when a dialogue waited in the box, started each waiting dialogue, and left when none was left, beside the world's request for scripts. Neil asked whether scripting could keep `GameModeManager` from knowing anything of dialogue.

  Decision (Neil, as Claude proposed): `DialogueRunner` holds a cutscene while it presents, as a script would. The box starts each dialogue itself: at once if none is presented, and otherwise as the one before ends. So `GameModeManager` reads only `CutsceneRequested`. This supersedes `044 §2.5`'s starting of dialogues by `GameModeManager`.

  A dialogue that holds no cutscene, such as a callout (`044 §2.2`), becomes possible. Scripts don't present dialogue yet: that waits for the design of scripting.

- [x] 3.6 How a cutscene is presented (Neil). The player needs feedback that its control is taken away. Games give it with black bars across the top and bottom of the view, but not in every cutscene. A dialogue is feedback enough, though it might want the bars too. So a hold requests how the cutscene is presented, and the world joins the requests of every hold, in the lattice sense: each field by its own rule rather than always "or".

  Decision (Neil): `HoldCutscene` takes a `CutsceneRequest`, a record with a field for each thing it can request, for now `BlackBars`. The world's `CutsceneRequest` is the join of every hold's. `GameModeState.Cutscene`, now the game's public type, carries it, for what presents the cutscene, such as the bars, which Claude added.

  Claude, reviewing it:

  - The cutscene's state is made again whenever the joined request changes, not only on entering the cutscene, since holds come and go during a cutscene, such as a dialogue's hold within a script's.
  - Whether anything holds a cutscene is whether the world's request is null. It is not a field of the request, which only the join could mean.
  - The world keeps its holds, not their requests, so two holds that share a request count twice.

## 4. `Impulse`

- [x] 4.1 `043 §1.11`'s `Impulse` is dropped (issue #167). A `Force`, for wind and the like, is for later.
