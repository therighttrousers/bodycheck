# 089: A save's location and play time

Status: closed.

## Context

The inciting event (2026-12-17) was issue #331. The file select menu's buttons show placeholders for a save's location and its play time, because the save contains neither (`087 §3.1`). The issue leaves two questions to decide while building: what the location is, and what play time counts.

Goals:

- A file button shows where its save will continue, and how long the game has been played.
- A save written before these fields existed still loads.

Anti-goals:

- Deciding how a location is shown to the player. That can wait until there are areas and the artist's menus.

## 1. Location

- [x] 1.1 What is a save's location?

  Options: (a) the world, (b) an area, which groups rooms, or (c) the room.

  Decision (Neil): (c), the name of the room that contains the save point the game was saved at. The file button shows it as it is, for now. Later, the room's name could be mapped to an area's name, or to an area's name and a friendly name for the room, or the save point could state its own location. A room's name is the most precise of the three, so each of those can be derived from it, and none needs to be decided now.

- [x] 1.2 What is the location of a save made at no save point?

  The new game of Ctrl+F5 is saved before the player reaches a save point.

  Decision (Claude, following 1.1): the room that contains the player. At a save point, the player is within reach of it, but the reach can cross into the next room, so a save point's own room is used whenever there is one.

## 2. Play time

- [x] 2.1 Does play time count real time or game time?

  Decision (Neil): real time. The engine's time scale is the `GameplaySpeed` feature times the slowdown factor (`030 §1.1`), so game time depends on a setting, and it nearly stops while slowing for a phase. Godot has no clock of game time that ignores the time scale.

- [x] 2.2 Which modes does the clock run in?

  Decision (Neil): every mode except the menu. Phasing and the map are part of playing, so they count. The title screen and the file select menu are outside the play scene, so they don't count either.

- [x] 2.3 What is the clock's source?

  Neil asked for a precise monotonic clock as the source of truth, and to avoid adding up the deltas of frames, which can drift.

  Decision (Claude, to meet Neil's requirements): a `System.Diagnostics.Stopwatch`. On Windows it reads the performance counter, which is monotonic, precise to under a microsecond, and unaffected by the engine's time scale. It stops in the menu and starts again when the menu closes, so play time is the time saved with the game plus the stopwatch's elapsed time. The only sums are of whole stretches between pauses, which the stopwatch makes from the counter's readings.

- [x] 2.4 Does play time go back to the save's when the player dies?

  A death reads the save again, so that what the player did since the save is undone (`080 §3.6`). Play time read from the save would go back with it.

  Decision (Neil, as Claude suggested): no. Play time measures the player's time, and the player spent that time. The clock carries over from the game's state before the death to the state read from the save.

- [x] 2.5 Is play time since the last save lost when the player quits or returns to the title?

  Quitting and returning to the title write nothing, because the save already stores the last save point (`073 §1.5`).

  Options:

  - (a) Lose the play time since the last save.
  - (b) On leaving, read the slot's save, replace its play time and when it was saved, and write it back. The rest of the save is as it was at its save point.

  Decision (Neil, as Claude suggested): (b). With 2.4, time since the last save counts after a death, so it should count after leaving too, or the total would depend on how the player stopped. A player who explores for 20 minutes without reaching a save point would otherwise see no change on the file button. When the save was saved is what the file button shows as when it was last played, so it changes too. A crash still loses the time since the last write. A slot with no save gets none, since there is nothing to show.

- [x] 2.6 Does the clock run while the game is in the background?

  Neil decided to settle first whether losing focus opens the pause menu (§3.1). It does, so the clock stops then too.

  On Windows, the performance counter likely keeps counting while the machine sleeps, so a machine put to sleep with the window still focused would add the time it slept. Neil tested the ways of putting his laptop to sleep, or leaving it: Windows+L, the Start button, the sleep key, and closing the lid. Each made the window lose focus first, and the game was always at the pause menu when he came back. So sleep needs no handling of its own. A clock that leaves out sleep, such as Windows' `QueryUnbiasedInterruptTimePrecise`, remains an option if a way to sleep without losing focus turns up.

## 3. Losing focus

- [x] 3.1 Does the game open the pause menu when its window loses focus?

  Decision (Neil): yes. The game is single-player, and has nothing, such as a simulation or gathering resources, that a player would want to keep running. Pausing could also save energy, though that hasn't been measured.

- [x] 3.2 What does losing focus do in other modes?

  Decision (Claude, following 3.1): it opens the menu from any mode, as the menu key does, except that it never closes a menu that is open. A probe runs with nothing that pauses for it, so losing focus does nothing then. Nor does it while Godot's movie writer records, because the recording runs at a fixed frame rate with no player at the keys, and a capture that ends on the pause menu is useless (raised by Neil, after a capture paused when he clicked another window). Leaving the game, which plays the death's fault, also ignores it. The title screen, which has no clock and no world, ignores it too.
