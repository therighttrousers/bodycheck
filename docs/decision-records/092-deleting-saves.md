# 092: Deleting saves, and confirming it

Status: closed. 2.3 moved to the open questions of [`game/bodycheck/menus/`](../../game/bodycheck/menus/architecture.md#open-questions).

## Context

The inciting event (2026-12-21) was issue #340, a way to delete saves. Neil added a delete button to the file buttons of the file select menu (`087 §3.1`). A press deleted the save at once, which nothing could undo. Preventing accidents needed the first confirmation in the game's menus, which raised questions about cancelling with Escape, and about what draws above a menu.

Goals:

- The player can delete a save from the file select menu, with the keyboard, a gamepad or the mouse.
- A stray press doesn't lose a save.
- The artist can decorate the confirmation as she does the other menus (`087 §4.1`).

Anti-goals:

- Going back one screen at a time in every menu (`073 §2.1`).

## 1. Deleting a save

- [x] 1.1 What protects the player from deleting a save by accident?

  Options:

  - (a) Nothing. One press deletes the save.
  - (b) A confirmation before the save is deleted.
  - (c) An undo after the save is deleted, such as a button in the slot that the save left empty.

  Decision (Neil): (b). He expected it to be less work than (c). It took more work than he expected, because of 1.2. `FileNewButton` has a script, so that something like (c) can be added there later.

- [x] 1.2 Is the confirmation Godot's `ConfirmationDialog`?

  Decision (Neil): no. The window manager draws that dialog, so it isn't scaled up with nearest-neighbour sampling as the other controls are. `ConfirmationOverlay` is a scene of the game's own, `confirmation_overlay.tscn`, that covers the menu. Its text is set by the code that shows it, so other menus can use it.

- [x] 1.3 Which of the confirmation's buttons is focused when it opens?

  The first version focused the button that deletes, so pressing accept twice deleted a save.

  Decision (Claude, during implementation): the button that cancels.

- [x] 1.4 Where is the delete button in the file button's scene?

  Options:

  - (a) Beside the start button, in a row. The start button is then narrower than the one in an empty slot, and so is its focus border.
  - (b) Over the start button, as its sibling, in a container that gives both the same rectangle. The start button's content then needs a spacer as wide as the delete button.
  - (c) Inside the start button, at the end of its row of content.

  Neil tried (a) first, and didn't like the narrower border. Claude tested (b), and it works.

  Decision (Neil): (c). It works, and it continues to work if the buttons change size, but the spacer in (b) would have to be changed to match. The root of the scene is a container around the start button, so that the artist can decorate around the button or move the delete button, and so that the code doesn't assume that the container and the button are the same control.

- [x] 1.5 How does `SaveStore` report a failure?

  Reading threw `InvalidDataException`, and writing threw whatever the file system did, so each caller had its own list of exceptions to catch. Deleting would have added another.

  Decision (Neil): reading, writing and deleting all throw `SaveStoreException`. Its message includes the reason, so that a caller can log the message alone.

## 2. Cancelling with Escape

- [x] 2.1 How does Escape reach the confirmation?

  The confirmation's cancel button had a shortcut for `ui_cancel`. The shortcut worked when the file select menu ran on its own, but not from the title screen, for two reasons. `GameInput` removes the keys from Godot's `ui_*` actions, and the menu context had no `ui_cancel` to send. And even when the context sends it, Godot matches shortcuts only against events such as keys, not against the `InputEventAction`s that `GameInput` sends.

  Decision (Neil, as Claude suggested): the menu context binds Escape to `ui_cancel`, and `ConfirmationOverlay` handles it in `_UnhandledInput`. That works with `GameInput` and without it.

- [x] 2.2 Escape is also the modes context's `menu` action, which closes the pause menu. How do the two share the key?

  `073 §2.1` raised this. G.U.I.D.E lets an action block the actions of lower priority that share its input, and the menu context has the higher priority, because it is enabled later.

  Decision (Claude, during implementation): `ui_cancel` doesn't block other actions, so Escape still closes the pause menu. On the title screen nothing reads `menu`. The pause menu has no confirmation yet. If it gets one, Escape would both cancel the confirmation and close the menu, so `073 §2.1` has to be settled first.

- [ ] 2.3 Which gamepad button cancels?

  `ui_cancel` has no gamepad binding. A player with a gamepad cancels by pressing the cancel button, which is focused (1.3).

## 3. What draws above a menu

- [x] 3.1 Which canvas layer is the confirmation on?

  Options:

  - (a) A number of its own, such as 100. It would draw above the debugging information, which nothing should cover.
  - (b) `CanvasRole.Interface`, the menu's own layer. Claude tried it, and the file select menu drew over the confirmation, although the confirmation is inside the menu. Godot doesn't order canvas layers that have the same number by their depth in the tree.
  - (c) A new role between `Interface` and `Debug`.

  Decision (Neil): (c). The role is `CanvasRole.Modal`, for what covers the interface until the player answers it.
