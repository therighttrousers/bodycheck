# 095: Drop-down lists in low resolution

Status: closed. The outcomes are in [interface.md](../designs/interface.md#pop-ups) and [rendering.md](../designs/rendering.md).

## Context

The inciting event (2026-12-21) was issue #351. The list of the Language option was drawn above the game's viewport, at the window's resolution, so its text was blurry and its border too smooth, and it would be difficult to style. The box that shows the selected value was drawn correctly.

Goals:

- A drop-down's list is drawn at the game's resolution, and scaled up with nearest-neighbour sampling as the other controls are.
- The list works as before, with the keyboard, a gamepad and the mouse.

Anti-goals:

- Styling the list.

## 1. The list

- [x] 1.1 How is the list drawn at the game's resolution?

  Godot opens the list in a window of its own. A viewport can embed the windows that its nodes open, which means that it draws them itself. The game's window embeds them by default, but a `SubViewport` doesn't, so the game's window drew the list.

  Options:

  - (a) Set `GuiEmbedSubwindows` on the viewport of `LowResViewportContainer`.
  - (b) A drop-down of the game's own, made of controls that don't open a window.
  - (c) A control that needs no list, such as a button that steps through the languages.

  Decision (Claude, during implementation): (a). It is one property, and it applies to every menu. The list still uses the menus' theme, so the artist can style it there. (b) would duplicate the keyboard, gamepad and mouse handling that Godot's list has. (c) would show only one language at a time.

- [x] 1.2 How does a click outside the list close it?

  With (a) of 1.1 alone, it doesn't. Godot closes a pop-up when the window behind it regains the focus. A `SubViewport` isn't a `Window`, so it has no such signal, and the list only loses the focus.

  Options:

  - (a) The drop-down hides its list when the list loses the focus.
  - (b) `LowResViewportContainer` finds the open pop-ups on each click, and closes those that the click is outside.

  Decision (Claude, during implementation): (a). It is one line, and it uses the signal that Godot sends. Its cost is that each new drop-down needs it too. There is only one drop-down so far.

## 2. Earlier decisions that rested on this

Embedding applies to every window that a menu opens, which removes a reason behind two earlier decisions.

- [x] 2.1 Are tooltips still not used?

  One of the two reasons in `074 §1.1` was that a tooltip is drawn at the window's resolution.

  Decision (Neil, as Claude suggested): they are still not used. The other reason still applies: a tooltip needs a mouse.

- [x] 2.2 Does `ConfirmationOverlay` stay?

  `092 §1.2` rejected Godot's `ConfirmationDialog` because it isn't scaled as the other controls are.

  Decision (Neil): it stays, because an overlay is easier to style than Godot's dialog.
