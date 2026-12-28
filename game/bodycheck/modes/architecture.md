# `game/bodycheck/modes/`

Relevant decision records:
- [013: The world as a container of rooms](../../../docs/decision-records/013-world-of-rooms.md)
- [015: The phase ability](../../../docs/decision-records/015-phase.md)
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [022: Actions at the end of a tick](../../../docs/decision-records/022-end-of-tick-actions.md)
- [030: Gameplay speed](../../../docs/decision-records/030-gameplay-speed.md)
- [039: Pausing for the menu and the map](../../../docs/decision-records/039-modes-kept-across-pauses.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [071: Every engine step follows a played turn](../../../docs/decision-records/071-every-step-follows-a-played-turn.md)
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [077: Interface sounds](../../../docs/decision-records/077-interface-sounds.md)
- [089: A save's location and play time](../../../docs/decision-records/089-location-and-play-time.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)

## What it is

This directory contains the game's modes. `GameModeManager` stores a stack of them, and a `GameModeState` is a mode together with what accompanies it, such as how a cutscene is presented. One mode is playing. The menu and the map are modes, and so are phasing and cutscenes. `Muffler` gives each mode its proper sound.

The menu and the map are opened with Escape and Tab, or with Start and Back on a gamepad. These are the `menu` and `map` actions of the modes input context, which is enabled in every mode. Phasing is a mode that applies while the world requests a pause. During phasing, `GameModeManager` steps the world's controllers along their paused path.

The tree is paused in every mode except playing, slowing for a phase and cutscenes. That pause also stops the entities' controllers (`013 §1.2`).

## What it is not for

Anything that shows a mode, such as the pause menu, the letterbox or the dialogue box, is presentation, and it belongs with the code that presents it.

Tracking what keeps a cutscene open doesn't belong here. Core stores those requests, since it reads them (`051 §3.2`).

## The modes

### The stack

`GameModeManager.ModeStates` is the stack, from the bottom up (`111 §1.1`):

1. The game's own mode, which is always there: playing, slowing for a phase, phasing or a cutscene.
2. The map, if it is open. While it closes, `EndingMap` takes its place (`111 §1.3`).
3. The menu, if it is open. It opens over the map, and the map doesn't open over it (`111 §1.2`).

The current mode, `GameMode`, is the one on top. It decides whether the tree is paused, the slowdown factor, and what the world sees as the game's mode.

The world's requests change only the game's own mode, and only while nothing is over it. So closing the menu and the map leaves the game as it was, and a slowdown resumes where it stopped (`039 §1.2`).

`GameModeChanged` carries no state. Its subscribers read the manager. Read `GameMode` for what only the current mode decides, such as which input is read. Read `ModeStates` for what must also work under the menu, such as whether the map is shown (`111 §1.5`).

### What stops while the game is paused

Pausing the game pauses the game's viewport, and everything in it that inherits its process mode, including the world and the dialogue box. Anything that has to run during a pause is set to process always, such as the camera rig.

The viewport's container processes always, so that it forwards input to the viewport during a pause, and the viewport itself is pausable. A pause menu inside the viewport can then receive input while the world is paused (`072 §1.1`).

### Ticks, speed and slowing for a phase

Any one tick is played or paused, and never both. On a played tick the world has its turn and the engine steps, and on a paused tick neither happens. `GameModeManager` is the only code that pauses or unpauses the game. It does so only in its physics tick, which has a priority one below the world's, so it runs before the world's turn and the engine's step both (`071 §1.1`, `§1.2`).

The menu and the map are opened and closed by separate requests to the manager: `OpenMenu`, `CloseMenu`, `OpenMap` and `CloseMap`. Opening what is open, or closing what isn't open, does nothing. So two requests to open the menu can't cancel out, such as when the window loses focus just as the player presses Escape (`089 §3.2`). At the start of its physics tick, the manager turns the input actions into these requests: `menu` opens the menu, and `map` opens or closes the map by the current mode. It ignores both actions while the menu is open, because the menu reads its own input, and `Play` calls `CloseMenu` when the player resumes (`111 §3.1`). `NotLookingAtMap` arrives in the camera's physics tick. The manager queues these requests, and applies them on its next physics tick, oldest first. It then changes the mode as the world's requests for a cutscene or a pause require, as they stood at the end of the last tick. The world's requests are standing state, not events, so the manager reconciles the mode with them on every tick. Last, if the tick is paused for phasing, it calls `WorldNode.StepPaused`.

On every physics tick, `GameModeManager` sets the engine's time scale to the `GameplaySpeed` feature multiplied by the slowdown factor (`030 §1.1`). When it leaves the tree, it unpauses the tree and sets the time scale to 1, and `Muffler` disables its filter, so that the next top-level scene, such as the title screen, isn't paused, slowed or muffled.

`GameModeManager` slows the game toward the pause before phasing begins. Its `SlowdownFactor` drops from 1 to `GameModeState.SlowestSlowdownFactor`, which is 0.05, over 0.5 seconds of real time. The engine's time scale drops along with it. Lowering the time scale keeps the rate at 60 physics ticks per second and makes each tick shorter.

The factor stops above 0 so that steps don't become very small (`015 §5.12`, `030 §1.2`).

The factor remains at its slowest during phasing. The reason is the camera, whose damping uses game time. With the factor held, the camera keeps creeping at an unchanged pace, and doesn't speed up and snap into place (`039 §1.3`).

Probes run with nothing that pauses for them, so a probe's player aims while the world is running.

### The menu and the map

The menu and the map are pauses meant for the user. The slowdown factor is 1 while either is open (`039 §1.2`).

After the map is closed, the game stays paused in `EndingMap` until the camera rig calls `NotLookingAtMap`, once the camera has finished tweening back (`039 §1.1`). Opening the map meanwhile puts `Map` back in the place of `EndingMap`.

If the menu opens while the map opens or closes, the camera rig freezes the move, and it goes on when the menu closes (`111 §2.3`). The camera can still arrive just as the menu opens. It calls `NotLookingAtMap` only once, so the manager then removes `EndingMap` from under the menu (`111 §1.4`).

### Cutscenes

Dialogue plays inside cutscenes. A cutscene doesn't pause the game. The world, its controllers, its scripts and its animations keep running as they do in play. The camera keeps running too, but the player can look up or down with it only while playing, not in a cutscene.

The player's controller acts only on the script's input, and still samples the user's. So unless a script drives the player, the player comes to rest in the normal way. All cutscenes follow these same rules, both those where the player talks and those where the player is scripted, and sound is not muffled in them (`050 §1.2`, `§2.1`, `§3.3`).

The world requests a cutscene through `RequestCutscene`, with `CutsceneOptions`. Core's `DialogueRunner` requests a cutscene while it shows a dialogue, and a script makes its own request if it wants one. Core's `ScriptRunner` makes no request.

`GameModeManager` can enter the cutscene mode from playing or from slowing for a phase, when the world asks. It makes this switch at its own point in the tick. The switch is immediate, and the game goes to full speed. Once the world stops asking, the mode returns to playing.

The state for this mode is a `GameModeState.Cutscene`, which carries the request. A new state is created each time the request changes, as options are added and removed, so that the presentation of the cutscene keeps up (`051 §3.6`). `GameModeManager` has no knowledge of dialogue (`051 §3.1`, `§3.5`).

A phase being aimed when a cutscene starts is released, unless the script's input is still pressing phase. When it is released, the aim is cancelled if the script's input contains no direction, and thrown if it contains one. The menu and map can be opened from a cutscene, and closing them returns to it.

## Muffling

`Muffler` muffles every sound but the interface's with the first low-pass filter on the `Game` bus (`077 §1.1`). The bus layout has that filter turned off, and `Muffler` enables it only while muffling. `Muffler` receives `GameModeManager` in its constructor and keeps no muffling state of its own. It sets the filter's cutoff every frame from the game's mode and `GameModeManager`'s slowdown factor, so the sound can't drift from the slowdown.

The filter is open during play and cutscenes. While slowing for a phase, the cutoff drops by octaves as the factor drops, and most of that drop happens early. The filter is closed during a pause of any kind, at the cutoff that the bus layout sets on it (`021 §2.2`, `§2.5`).

## Open questions

Should the game check, as it runs, that every tick is played or paused as a whole, for example with a warning when the tree's paused state changes outside the manager's physics tick? A test checks it now (`071 §3.2`).
