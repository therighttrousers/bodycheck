# `game/bodycheck/input/`

Relevant decision records:
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [076: Upgrading to Godot 4.8](../../../docs/decision-records/076-godot-4.8.md)
- [092: Deleting saves, and confirming it](../../../docs/decision-records/092-deleting-saves.md)
- [093: Controller buttons for the interface](../../../docs/decision-records/093-controller-buttons-for-the-interface.md)
- [096: Icons for keys and buttons](../../../docs/decision-records/096-input-icons.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)
- [110: Showing and remapping the controls](../../../docs/decision-records/110-showing-and-remapping-controls.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)
- [112: Looking with the other stick](../../../docs/decision-records/112-looking-with-the-other-stick.md)

## What it is

This directory contains the game's input. Every key, button and stick is read through the G.U.I.D.E addon, in input contexts that the game enables and disables with its mode. The code here is a thin wrapper around G.U.I.D.E, so that the rest of the game reads input in one way. The directory also contains the table of icons that show the player which input to use, and the choice of the icon to show for an action.

## What it is not for

Deciding what an action does doesn't belong here. Each part reads its own actions and reacts to them. Deciding which contexts suit a mode doesn't belong here either, since that depends on the modes and on what presents them.

The bindings of the actions are content, not code. So are the icons.

## Its parts and how they relate

- `GameInput` is the node that owns the contexts, and evaluates G.U.I.D.E once per physics tick.
- `InputContext` is one G.U.I.D.E mapping context and its actions, which can be enabled and disabled as a whole.
- `InputAction` is one action of a context, read as a button or an axis.
- `UiJoyButton`, in `ui_joy_button.gd`, is a G.U.I.D.E input: the gamepad button that accepts or cancels in the interface.
- `ActionIcons` finds the icon of the input bound to an action, on the device that the player used last.
- `ActionPrompt` is the control that shows an action's icon beside a short word.
- `InputIcons` is the table of the icons of keys, and of each family of gamepads.
- `GamepadIcons` is the icons of one family of gamepads.

```mermaid
graph BT
    GameInput --> InputContext
    GameInput --> ActionIcons
    InputContext --> InputAction
    ActionPrompt --> ActionIcons
    ActionIcons --> InputContext
    ActionIcons --> InputAction
    ActionIcons --> InputIcons
    ActionIcons --> UiJoyButton
    InputIcons --> GamepadIcons
```

- `GameInput` uses `InputContext` to load each context, enable it and update it every tick.
- `GameInput` uses `ActionIcons` to pass it each input event, and to tell it when the bindings change.
- `ActionPrompt` uses `ActionIcons` to find its icon, and to find it again when it may have changed.
- `ActionIcons` uses `InputContext` to find every action, whose dead zones decide when a stick counts as used.
- `ActionIcons` uses `InputAction` to read which inputs are bound to an action, and their dead zones.
- `ActionIcons` uses `InputIcons` for the icon of each input.
- `ActionIcons` uses `UiJoyButton` to find a gamepad's family, and the button that accepts or cancels on it.
- `InputContext` uses `InputAction` to update each of its actions, and to make each button read as released when the context is enabled.
- `InputIcons` uses `GamepadIcons` for the icons of each family.

## What belongs to this level itself

### The contexts

Each context is a resource in `game/assets/input/`:

- **modes:** opening the menu, and opening and closing the map. It is enabled in every mode.
- **debug:** the keys for debugging and playtesting. It is enabled in every mode. Every key in it matches exactly, so Ctrl+F5 doesn't count as F5.
- **play:** the player's movement, jump, phase, spawn, cross and interact, and looking with a stick. It is enabled while playing, slowing for a phase and phasing.
- **dialogue:** advancing a dialogue and choosing a response. It is enabled in cutscenes.
- **menu:** Godot's `ui_accept`, `ui_cancel` and the four `ui_*` directions. It is enabled in the menu.

The keyboard has one set of bindings: the arrow keys for directions, and keys under the left hand for the player's other actions. Don't add a second key for one of the player's actions, so that there is one key to show and to remap (`110 §1.1`).

The menu and the dialogue share a set of bindings of their own, which the player can't remap and which never follow the play context's (`110 §3.7`, `§4.2`). Space and Enter accept in the menu and advance the dialogue. Space is first, so it is the key that the dialogue's prompt shows. The arrow keys, the D-pad and both sticks move the selection, so a player can use whichever stick they move with (`110 §3.8`).

The top-level scene enables the contexts that it reads, and changes them as the mode changes. The modes and debug contexts start enabled.

When a scene starts to leave, `GameInput.StopReading` makes every action read as released and zero for good, whichever contexts are enabled. So no key or button acts while the scene leaves, even if the mode changes meanwhile (`098 §1.2`).

### Accepting and cancelling on a gamepad

Godot names a gamepad's buttons by their position, but players expect the interface to follow their labels: on a Nintendo controller, A is at the right and accepts, and B is at the bottom and cancels. So the menu's `ui_accept` and `ui_cancel` and the dialogue's `advance` are bound to a `UiJoyButton`, not to one of G.U.I.D.E's joy buttons (`093 §1.1`, `§1.4`). Bind any new action that accepts or cancels in the interface in the same way. The player's actions, such as jump, are bound by position.

`UiJoyButton` chooses the button for each connected gamepad. It uses G.U.I.D.E's own detection of the gamepad's type, so that it never disagrees with the icons that G.U.I.D.E would show (`093 §1.2`). It is a GDScript class, because C# can't extend G.U.I.D.E's classes. The contexts bind it directly, so the only C# code that uses it is `ActionIcons`, to show its icon. The player can't remap these bindings (`093 §1.4`).

### Remapping

The root's `Remapping` changes the bindings of the play context's actions and of the map, in the contexts' loaded resources (`110 §4.15`). Whatever reads a context's bindings, such as the icons and the dead zones, therefore follows a remapping (`110 §2.3`).

The player chooses the stick that moves them, and the other stick looks. `Remapping.MoveStick` changes both, so the two sticks always have different uses (`112 §1.1`).

`GameInput.ListenForInput` waits for the player to press the input to bind. Meanwhile, every action reads as released. When the wait ends, every button reads as released until it is released, so the input that was chosen does nothing else. `ListenForInput` ignores an input that the player can't choose (`110 §4.5`, `§4.8`).

The modes context is always enabled, and the player can bind the map to an input that the menu or the dialogue uses. So `GameInput` ignores a press of the map's input if it also presses an action of the menu or the dialogue on the same tick. G.U.I.D.E blocks a shared input itself, but it doesn't recognise that a `UiJoyButton` is the same button as one of its own (`110 §4.9`).

### Icons

The table of icons is the resource `game/assets/prompts/input_icons.tres`, an `InputIcons`, which an artist edits in Godot's inspector. It maps each key, and each gamepad button and axis direction of a family, to a texture (`096 §1.1`). The families are those that G.U.I.D.E detects: Microsoft, Nintendo, Sony and Steam Deck. The art is described in [interface.md](../../../docs/designs/interface.md#icons-of-keys-and-buttons).

The table has no icons for the mouse, or for a stick's axis as a whole.

`ActionIcons` is the only code that reads bindings in order to show them, so a prompt doesn't depend on remapping (`110 §2.3`). It returns the icon of the action's first binding that is on the device used last and has an icon. The order of an action's bindings in its context is therefore their order of preference. It finds no icon for a stick, whether for an axis, such as `move_x`, or for one direction. It also returns the icon of a given input on either device, for the menu that remaps the controls.

`ActionPrompt` is the script of every prompt's scene. Each scene in `game/assets/prompts/` has the font that suits where it shows: `interact_prompt.tscn` over the world, and `dialogue_prompt.tscn` below the dialogue box. Whatever shows a prompt sets its word, already translated.

The keyboard counts as the device used last until a gamepad is used. Moving the mouse doesn't change the device, and nor does a stick or a trigger that is within its dead zone. The dead zone is the one that its binding configures: the `actuation_threshold` of a direction, or the `GUIDEModifierDeadzone` of an axis. The smallest counts, if several bindings use the same axis. Every context's bindings count, enabled or not. The menu binds both sticks, so a stick that drifts out of its dead zone changes the icons even when it doesn't move the player (`110 §2.8`, `§3.9`). `ActionIcons` remembers the gamepad's family, so the icons stay the same when the gamepad disconnects, and when the scene changes (`110 §2.2`, `§2.6`).

### Buttons held across a change of mode

When a context is enabled, each of its buttons reads as released until it is released. So a button pressed in one mode doesn't act in the next one, such as the press of Space that closes a dialogue, or a button held as the menu closes. The rule applies to every button, phase included. It doesn't apply to axes, so a direction held as the menu closes moves the player at once, since a held direction is a continuing intent.

### Godot's controls

Godot's controls react to the `ui_*` actions, so the menu context sends its actions to Godot as `InputEventAction`s. While `GameInput` is in the tree, the `ui_*` actions have no keys or buttons of their own. Otherwise a focused button would react both to a key and to the action that G.U.I.D.E sends for it, and press twice. The mouse still reaches controls directly. A control can't react to the raw key, because Godot's buttons never accept the `ui_accept` event.

Godot doesn't match a button's `Shortcut` against an `InputEventAction`, so a shortcut for a `ui_*` action does nothing while `GameInput` is in the tree. Handle the action in `_UnhandledInput` instead (`092 §2.1`).

Escape and a gamepad's Start are both the menu context's `ui_cancel` and the modes context's `menu`, so that the input that opens the pause menu also leaves its screens (`111 §3.1`, `§3.2`). In `menu.tres`, `ui_cancel` has `block_lower_priority_actions` off, so that G.U.I.D.E never treats `menu` as blocked by it.

### The fullscreen shortcut

Alt+Enter toggles fullscreen, through Godot's own shortcut. Godot passes the key on, so `GameInput` consumes it before G.U.I.D.E sees it. Otherwise it would also act as Enter, and press the focused button (`076 §1.2`). `GameInput` also requests a save of the user's state then, because the window's mode is one of the user's settings (`087 §2.5`).

### Ticks

`GameInput` evaluates G.U.I.D.E in its own physics tick, which runs before the mode manager's and the world's. So every reader sees the same input for the whole tick, and the player's controller reads input from this tick rather than from the last frame. G.U.I.D.E's own evaluation in `_process` is turned off while `GameInput` is in the tree. Read the actions in a physics tick.

### Gamepads in tests

G.U.I.D.E ignores events from a gamepad that isn't connected, so tests press keys, or connect one of G.U.I.D.E's virtual gamepads and inject its events. A virtual gamepad has no type, so a test can't press the buttons of a Nintendo controller.
