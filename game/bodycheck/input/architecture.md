# `game/bodycheck/input/`

Relevant decision records:
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)
- [092: Deleting saves, and confirming it](../../../docs/decision-records/092-deleting-saves.md)

## What it is

This directory contains the game's input. Every key, button and stick is read through the G.U.I.D.E addon, in input contexts that the game enables and disables with its mode. The code here is a thin wrapper around G.U.I.D.E, so that the rest of the game reads input in one way.

## What it is not for

Deciding what an action does doesn't belong here. Each part reads its own actions and reacts to them. Deciding which contexts suit a mode doesn't belong here either, since that depends on the modes and on what presents them.

The bindings of the actions are content, not code.

## Its parts and how they relate

- `GameInput` is the node that owns the contexts, and evaluates G.U.I.D.E once per physics tick.
- `InputContext` is one G.U.I.D.E mapping context and its actions, which can be enabled and disabled as a whole.
- `InputAction` is one action of a context, read as a button or an axis.

```mermaid
graph BT
    GameInput --> InputContext
    InputContext --> InputAction
```

- `GameInput` uses `InputContext` to load each context, enable it and update it every tick.
- `InputContext` uses `InputAction` to update each of its actions, and to make each button read as released when the context is enabled.

## What belongs to this level itself

### The contexts

Each context is a resource in `game/assets/input/`:

- **modes:** opening and closing the menu and the map. It is enabled in every mode.
- **debug:** the keys for debugging and playtesting. It is enabled in every mode. Every key in it matches exactly, so Ctrl+F5 doesn't count as F5.
- **play:** the player's movement, jump, phase and spawn. It is enabled while playing, slowing for a phase and phasing.
- **dialogue:** advancing a dialogue and choosing a response. It is enabled in cutscenes.
- **menu:** Godot's `ui_accept`, `ui_cancel` and the four `ui_*` directions. It is enabled in the menu.

The top-level scene enables and disables the contexts as the mode changes. It disables every context while it plays a transition to another scene, so that no key or button acts during it.

### Buttons held across a change of mode

When a context is enabled, each of its buttons reads as released until it is released. So a button pressed in one mode doesn't act in the next one, such as the jump that closes a dialogue, or a button held as the menu closes. The rule applies to every button, phase included. It doesn't apply to axes, so a direction held as the menu closes moves the player at once, since a held direction is a continuing intent.

### Godot's controls

Godot's controls react to the `ui_*` actions, so the menu context sends its actions to Godot as `InputEventAction`s. While `GameInput` is in the tree, the `ui_*` actions have no keys or buttons of their own. Otherwise a focused button would react both to a key and to the action that G.U.I.D.E sends for it, and press twice. The mouse still reaches controls directly. A control can't react to the raw key, because Godot's buttons never accept the `ui_accept` event.

Godot doesn't match a button's `Shortcut` against an `InputEventAction`, so a shortcut for a `ui_*` action does nothing while `GameInput` is in the tree. Handle the action in `_UnhandledInput` instead (`092 §2.1`).

Escape is both the menu context's `ui_cancel` and the modes context's `menu`. In `menu.tres`, `ui_cancel` has `block_lower_priority_actions` off. Otherwise G.U.I.D.E could let it block `menu`, and Escape wouldn't close the pause menu (`092 §2.2`).

### The fullscreen shortcut

Alt+Enter toggles fullscreen, through Godot's own shortcut. Godot passes the key on, so `GameInput` consumes it before G.U.I.D.E sees it. Otherwise it would also act as Enter, and press the focused button (`076 §1.2`).

### Ticks

`GameInput` evaluates G.U.I.D.E in its own physics tick, which runs before the mode manager's and the world's. So every reader sees the same input for the whole tick, and the player's controller reads input from this tick rather than from the last frame. G.U.I.D.E's own evaluation in `_process` is turned off while `GameInput` is in the tree. Read the actions in a physics tick.

### Gamepads in tests

G.U.I.D.E ignores events from a gamepad that isn't connected, so tests press keys.
