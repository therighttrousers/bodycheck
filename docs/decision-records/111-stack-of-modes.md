# 111: A stack of game modes

Status: closed. The outcomes are in the docs of [the modes](../../game/bodycheck/modes/architecture.md), [the menus](../../game/bodycheck/menus/architecture.md), [the camera](../../game/bodycheck/camera/architecture.md), [the overlays](../../game/bodycheck/overlays/architecture.md) and [the input](../../game/bodycheck/input/architecture.md).

## Context

The inciting event (2026-12-28) was issue #422. The menu and the map replaced each other. Escape on the map closed the map, and closing the menu then returned to the game, not to the map. Tab in the menu closed the menu, from any of its screens. Neil disliked these behaviours, or was ambivalent about them at best.

`GameModeManager` stored the current state, and one saved state under it (`039 §1.2`). That is a stack of at most two states, encoded in two variables and the rules between them: `GameModeState.UiPause` decided whether a new state saved the current one or replaced it, and a null state meant "return to the saved one". `039 §1.5` rejected a real stack, because it was more than the gap that it would close was worth. The menu over the map is worth more.

Goals:

- The player can open the pause menu while looking at the map, and closing the menu returns to the map.
- The modes are an actual stack, in place of variables and rules that encode one.
- Closing the menu and the map leaves the game as it was, as `039 §1.2` requires.

Anti-goals:

- Changing when a tick is played or paused (`071 §1.1`), or what controllers see of a trip to the menu or the map (`050 §4.3`).

## 1. The stack

- [x] 1.1 What is on the stack?

  Decision (Neil): the game, the map and the menu can all be on it at once. The bottom is the game's own mode: playing, slowing for a phase, phasing or a cutscene. The world's requests change that mode, and never cover or replace the menu or the map.

  This supersedes `039 §1.5`. It also changes `039 §1.2`, under which closing the menu always returned to the mode from before the pause, even from the map.

- [x] 1.2 Does the map open over the menu?

  Decision (Neil): no. Tab does nothing in the menu, whether or not the menu is over the map.

- [x] 1.3 Is `EndingMap` a state of its own on the stack?

  Options:

  - (a) Yes. It takes the place of the map's state while the map closes.
  - (b) No. The map's state has a flag for closing. Every reader of the map's state would then have to check the flag, and `GameMode` would no longer tell the two apart.

  Decision (Claude, during implementation): (a). Tab while the map closes puts the map's state back, so the map opens again, which Neil wants unchanged.

- [x] 1.4 What happens if the camera arrives from the map just as the menu opens?

  The camera reports its arrival once, and the report waits for the manager's next tick. The menu can open on the same tick, before the report is applied. If the manager ignored a report made under the menu, the game would stay in `EndingMap` for good after the menu closed.

  Decision (Claude, during implementation): the report removes `EndingMap` from the stack wherever it is. This is the only change that the manager makes under the menu.

- [x] 1.5 How do subscribers learn that the map is under the menu?

  `GameModeChanged` reported only the current state.

  Options:

  - (a) The event reports the state on top, and the manager also shows the stack.
  - (b) The event reports nothing, and the subscribers read the manager, which shows the stack.

  Decision (Claude, during implementation): (b). There is one place to read the modes from, so a subscriber can't mistake the state on top for all of them.

## 2. The map under the menu

- [x] 2.1 What shows while the menu is over the map?

  Decision (Neil): the map, which doesn't move. The letterbox stays hidden, as it is on the map.

- [x] 2.2 Is the menu legible over the map?

  The menu has no panel (`087 §4.4`), and the map's tiles are brighter than the dark caves.

  Claude captured the menu's main page and the options over the map of `Main` and of `Testing`, with every room visited. The text is legible in all of them, because the buttons and the options have translucent dark backgrounds, and the title has a dark outline. Nothing needs to change.

- [x] 2.3 What does Escape do while the map opens or closes?

  Decision (Neil): it opens the menu, and freezes the map's animation until the menu closes. Neil expected that this might be awful to code, and then something else would have been needed. It wasn't, and he confirmed the behaviour in play.

  As built (Claude): the menu freezes the camera's tween and everything that fades with it, and they go on when the menu closes.

## 3. Leaving the menu's screens

- [x] 3.1 What does Escape do in the options and the developer menu?

  Decision (Neil): it closes only that screen. This settles `093 §2.3`.

  As built (Claude): the manager's `menu` action only opens the menu. In the menu, Escape is `ui_cancel`, which presses the screen's `CancelButton`, as it already did on the title screen. The menu needs no code of its own for it.

- [x] 3.2 Does a gamepad's Start do the same as Escape there?

  Options:

  - (a) Yes. Start is bound to `ui_cancel` too.
  - (b) No. Start closes the whole menu from any screen, and the button that cancels goes back one screen at a time. Start then needs an action of its own.

  Decision (Neil, as Claude suggested): (a), so that there is one rule for both devices.

  Consequence (Claude): Start also goes back one screen in the title screen's menus, because they use the same input context.

- [x] 3.3 Does Escape in a confirmation close only the confirmation?

  `092 §2.2` raised this for the pause menu, which has no confirmation yet.

  Decision (Claude, following 3.1): yes. The confirmation's cancel button is a `CancelButton`, and the last visible one in the tree is pressed, so it needs no rule of its own.
