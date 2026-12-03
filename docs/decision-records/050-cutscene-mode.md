# 050: The cutscene mode

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-06, playtesting The Call (issue #168), two things went wrong.

First, the player doesn't stand up for a dialogue. Dialogue pauses the scene tree (`044 §2.1`), so the player stays in whatever pose it had, such as the fall's. `DialogueRunner` waits for the player to be on the ground, but it presents on the tick the player lands, before the player's animation has left the fall, and while the player may still be sliding. Running animations while the tree is paused isn't enough: `WalkerEntity` sets what its AnimationTree reads, such as `IsGrounded` and `GroundSpeed`, in `Control`, which isn't stepped while paused, so the animations would only replay the last tick's state.

Second, the jump that ends a dialogue makes the player jump. The player's input is polled, and it sees the held key on the first played tick after the dialogue (issue #174).

Neil's view is that freezing the world is a symptom of a bigger question. At least animations should keep going, including shader animations such as flowing water. Physics might keep running while controllers are paused or taken over.

Goals:

- During dialogue, the world looks alive: animations, shaders and the camera keep going, and the player comes to rest standing.
- One set of rules for every cutscene, whether the player is talking with a character or being scripted to walk up to a powerup.

Anti-goals:

- Redesigning input across the game's modes. That is issue #174; this settles only what the player's controller sees during a cutscene.
- The impulse on the player at the spawn, from #168. It waits for scripted control of the player.

Closed 2026-11-06. Outcomes are in `dialogue.md`, `progression.md`, `rendering.md` and the architecture docs of Core, `Entities`, `Controllers`, `Simulation`, `Scripts` and `game/main`. Item 3.2, the clock of the shader time uniform, is open in `rendering.md`.

## 1. What dialogue stops

- [x] 1.1 What could pause, and what pausing would mean for each (Claude):

  - **Physics** (bodies, gravity, joints, motors): stopped, or running, so that things settle.
  - **The player's controller**: not stepped, or stepped with neutral input, as a scripted takeover would step it.
  - **Other controllers** (robots, platforms, doors): not stepped, which needs physics stopped too, or bodies drift without their motors; held, braking to a stop; or running.
  - **Scripts and triggers**: they run only on played ticks.
  - **Game time** (coyote time, cooldowns, a door's timing): follows physics.
  - **Animations** and **shader animations**: should run, and look right only if what drives them runs too.
  - **The camera**: already runs while paused.
  - **Sound**: muffled in every mode that pauses.
  - **Input**: the box needs jump, up and down; the player's controller shouldn't act on them.
  - **The menu and the map**, opened from dialogue: still a full pause.

- [x] 1.2 What does dialogue pause? Decision (Claude, agreed by Neil): not the tree. Physics, every controller, scripts, game time, animations, shaders and the camera run as in play. The player's controller gets neutral input, through `WorldNode.PlayerInput`, which `Main` already supplies. The player then falls, lands, slows to a stop and stands by the normal path, with no special case.

  Rationale: animations are driven from properties the controllers set as they step, which already means the world's simulation has to run for the animations to look right. Neil: "I like the idea that the game world exists and moves independently of the player's story."

  Cost (Neil): keeping physics running makes scripting cutscenes and dialogue harder, a challenge he expects to be fun.

- [x] 1.3 Other controllers keep running, and aren't held (Claude, agreed by Neil). Holding them would need a hold behaviour in each, such as a robot braking and not firing, before any dialogue needs it. Dialogue is placed where the world can't harm the player, as in The Call.

- [x] 1.4 `DialogueRunner`'s wait for the player to be on the ground (`044`'s, up to 2 seconds) was there so the game didn't pause with the player in the air. With the world running, the player lands under the box. Decision (Neil): the wait is gone; it was unnecessary.

- [x] 1.5 Dialogue requested while a phase is aimed. The time scale goes back to 1 at once, and neutral input releases phase with no direction held, which cancels the phase. Neil, playing: starting a dialogue while aiming cancels the phase, and the player moves on. Phase held through the dialogue aims again as soon as the dialogue ends (#174's held button).

  Claude, from `PhaseAction`: with a direction held when the dialogue starts, the player's controller sees phase and the direction let go of on the same tick, so the release leniency (`018 §3.1`) phases in that direction on the cutscene's first tick. Neil confirmed this in play. It is to be changed, likely once controllers can see the game's mode (item 2.3).

  Should actions know the game's mode? Decision (Neil): no. Scripts must be able to drive actions in cutscenes: the story's climax scripts a laser blast on the player, and walkers will walk in cutscenes. When an action acts is its controller's job.

  The leniency is the player's fingers, so it moved from `PhaseAction` into the player's controller (Neil, as Claude suggested), which gives the action the direction it means. There are two changes in play, which Neil likes: the buffered direction also chooses the target, through the reach's offset toward the direction, and a direction let go of just before phase is pressed counts too, since starting an aim no longer clears it. Neil renamed the feature `PlayerPhaseDirectionBufferTicks`, from `PlayerPhaseReleaseTicks`.

  Decision (Neil): in a cutscene, the player's controller acts on no input, and clears its leniency timers and buffered presses, so that nothing from before the cutscene acts during it. This moves the no-input rule from the world (item 2.3) into the controller. So the world's `PlayerInput` is what the player is pressing, whatever the mode, and the camera rig looks only while playing.

  Not done here (Neil): a jump held through the end of a dialogue still jumps on the first tick of play. Claude suggested that a cutscene count jump and spawn as held, so that only a fresh press counts after it. Neil finds that indirect and fragile. It is to be designed after this, with #174. Done in item 4.3.

## 2. Cutscenes

- [x] 2.1 The mode is `Cutscene`, not `Dialogue` (Neil), because the same game rules should apply whether the player is being scripted to walk up to a powerup or talking with a character. When `GameModeManager` has dialogue state to track, that state becomes optional state of the cutscene mode.

- [x] 2.2 Controllers, and other parts of `Simulation` and `Entities`, are given the game mode (Neil). Whether or not robots come to stop attacking or walking in a cutscene, other rules will need to know the mode. For example, kinetic damage, if it is built, would likely be off in cutscenes.

- [x] 2.3 How does the mode reach them? `GameMode` was the game's, in `GameModeManager`, where Core can't see it. A second enum for Core was rejected (Neil): it would mean predicting which modes scripting needs to tell apart.

  Decision (Neil): `GameMode` moves to Core's root, which the game and every subsystem may use. Core code tests for the modes that matter to it rather than switching over all of them, since the world never runs in some, such as the menu (Claude).

  Passing the mode to `Apply` was rejected (Neil): actions, which are async and outside `Apply`, couldn't see it, and a mode passed to an action goes stale as the action waits across ticks. So controllers query the mode. They don't query it through their entity, which is a body, not a way into the world (Neil).

  Decision (Neil): an interface in `Entities`, beside `IController`, that the world implements and gives controllers. It is for all that controllers see of the world beyond their entity, and is named `IWorldView` (Claude). It replaces the robot's target function and the player's block and input source. It has the player, the player's block, the game's mode and the player's input. It is small, and grows when a controller needs more. `PlayerInput` moves to Core's root, since `Entities` can't see `Controllers` (Claude). Controllers read it each time, so that what they see is current.

  When does a controller get the world? It was first built to get it in its constructor, with a rule that it reads nothing the world hasn't built yet. Neil: that puts the burden of knowing the world's build order on controllers, which is brittle. Decision (Neil): `IController.Ready(IWorldView)`, after Godot's `_Ready`. It is a default member that does nothing. The world calls it for every controller once the world is built, and at once for an entity added later. Controllers get the world only there, so they can't read it too early.

  `SpawnAction` is given the block each time it is applied, read from the world, rather than when it is built (Claude).

  The world reads the mode and the input through functions the game gives it, `GameModeSource` and `PlayerInputSource`, keeping no copy (Claude). The world gave no input in a cutscene, so the rule moved from the game into Core, where a test checks it (Claude). Item 1.5 changed this: the rule is the player's controller's.

  `IWorldNode`, which only the dialogue's runner used to wait for the player to land, was removed with the wait (Neil). Runners can use `IWorldView` if they need the world again.

## 3. Time and sound

- [x] 3.1 Shader time. Neil, from reading online: a shader's `TIME` follows `Engine.TimeScale` but not the tree's pause. So the slowdown before a phase would slow every shader animation for half a second, and releasing the phase would snap it back to full speed.

  Decision (Neil): the game defines a time uniform of its own and advances it, when the first animated shader comes. There is no issue for it: anyone would notice the first time an animated shader is on screen.

- [ ] 3.2 Which clock does that uniform run on? The options are real time, as `AnimationStepper` counts its steps, or game time that the phase's slowdown and pause leave alone. It is open until the first animated shader.

- [x] 3.3 Muffling: the cutscene mode doesn't muffle sound (Neil). Neil liked dialogue muffled, but cutscenes in general shouldn't be muffled. He is considering musical cues during dialogue, or motifs played after the player's responses, which need sound clear.

## 4. Input

- [x] 4.1 The press that ends a dialogue doesn't reach the player's controller during the cutscene, since the controller gets neutral input then. A button still held when play resumes is #174's: for example, play ignores a button until it is released.

- [x] 4.2 The game's viewport processed always, so that the dialogue box got input while dialogue paused the tree (#174), and the world in that viewport was made pausable. With the tree running for cutscenes, dialogue no longer needs either. Neil took both out and the game, the map included, still works. So the viewport pauses with the game again.

  The dialogue box processed always too, for the same reason. It now pauses with the game, so its typing stops while the menu is open over a cutscene (Neil).

- [x] 4.3 The jump that ends a dialogue jumps on the first tick of play. Neil's framing of the general problem: a controller keeps state that makes sense in one mode, and then uses it in another as if it had been set there. It should detect the mode change and change that state, in transition logic, where the change is clearly not an accident.

  Claude: the state at risk is almost all input history, such as edge detectors like `_jumpWasHeld` and leniency timers, which assume the last tick's input came from the same source as this tick's. So the rules are: entering a cutscene, forget the history; leaving one, a button already held is no new press.

  How is the mode change detected? Options (Neil):

  - A method on `IController`.
  - An event or flag on `IWorldView`.
  - Each controller detects it in `Apply` and `ApplyPaused`.

  Claude argued against an event, which would change controllers' state off the tick, since the mode changes outside the world's step, even in `_UnhandledInput` for the menu and the map; against a flag, which must mean changed since when, where the only right answer is per controller; and against detection in each controller, which repeats the same bookkeeping on both paths.

  Decision (Neil): `IController.GameModeChanged(from, to)`. It is a default member that does nothing, like `Ready`. The world calls it on the tick, before the controller steps, when the mode differs from the one the world last stepped its controllers in. A trip to the menu or the map and back is no change, since no controller ran. It fires for the phase's slowdown and pause too, so a controller tests for the modes it cares about.

  The player's controller clears its leniency timers and buffered presses on entering a cutscene, not on every tick of one, so that a script that runs and jumps the player in a cutscene keeps its own (Neil). Leaving a cutscene, it counts jump and spawn as held if they are, so that only a fresh press counts. Phase held through a dialogue still aims at once when the dialogue ends, since an aim starts while phase is held, not on a press.

  Input that owns its own presses, re-baselined on a change of mode, would also cover the menu, the map, the camera and scripted input. It stays with #174.
