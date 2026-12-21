# 093: Controller buttons for the interface

Status: closed. 2.3 is still in the open questions of [`game/bodycheck/menus/`](../../game/bodycheck/menus/architecture.md#open-questions).

## Context

The inciting event (2026-12-21) was issue #343, to use each platform's standard controller buttons in the interface. For example, A selects and B cancels on Switch. The menus and the dialogue accepted with Godot's `JoyButton.A`, and no controller button cancelled, which `092 §2.3` left open.

Godot names a controller's buttons by their position on an Xbox controller, so `JoyButton.A` is the bottom button of every controller. On a Nintendo controller, the bottom button is labelled B, and the button labelled A is at the right.

Goals:

- Accepting and cancelling use the buttons that players of each platform expect.

Anti-goals:

- Changing `GameModeManager`, which reads Escape and Tab.

## 1. Which buttons accept and cancel

- [x] 1.1 Which buttons are they?

  Decision (Neil, as Claude suggested): the right button accepts and the bottom button cancels on a Nintendo controller, and the other way round on every other controller. This settles `092 §2.3`.

- [x] 1.2 How does the game know a controller's type?

  Options:

  - (a) The way G.U.I.D.E does for its icons, which searches the controller's name for strings such as "Nintendo Switch".
  - (b) That, and also Nintendo's USB vendor ID, which might recognise more controllers.

  Decision (Neil): (a). If the game's code disagreed with G.U.I.D.E about a controller's type, a wrong guess would become harder to understand, and an icon could show a different button from the one that works. The game calls G.U.I.D.E's own function, so the two can't disagree.

- [x] 1.3 Where does the choice of button belong?

  Options:

  - (a) `GameInput` changes the bindings when a controller connects. With two controllers of different types connected, one of them would have the wrong buttons.
  - (b) A G.U.I.D.E input of the game's own, `UiJoyButton`, which the contexts bind as they do any other input. It chooses the button for each connected controller.

  Decision (Claude, during implementation): (b). It is written in GDScript, because G.U.I.D.E's inputs are GDScript classes, which C# can't extend.

- [x] 1.4 Which actions use them?

  Decision (Neil, as Claude suggested): the menu's `ui_accept` and `ui_cancel`, and the dialogue's `advance`, because the dialogue counts as interface. Jump and phase stay where they are on every controller, unless the player remaps them. Remapping never changes the buttons that accept and cancel.

## 2. What cancelling does

- [x] 2.1 What does cancelling do in a menu?

  Only the delete confirmation reacted to `ui_cancel`.

  Decision (Neil, as Claude suggested): it does the same as the screen's Back button. On the first page of the pause menu, it does the same as Resume, because Neil expects to return to the game by pressing one button repeatedly. The first page of the main menu has nothing to go back to, so it doesn't react. This settles `073 §2.1` for controllers, and for Escape on the title screen.

- [x] 2.2 How does a screen react to it?

  Decision (Claude, during implementation): the Back button is a `CancelButton`, a button that `ui_cancel` presses while it is visible. The confirmation's cancel button and the pause menu's Resume are too, so there is one rule, and no screen has input code of its own.

- [ ] 2.3 Does Escape in the pause menu's options close the options, or the whole pause menu?

  It closes the whole menu, as before. Neil set this aside. It raises the question of what Tab does there, and settling it might need a change to `GameModeManager`.
