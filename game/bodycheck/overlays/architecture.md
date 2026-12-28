# `game/bodycheck/overlays/`

Relevant decision records:
- [015: The phase ability](../../../docs/decision-records/015-phase.md)
- [039: Pausing for the menu and the map](../../../docs/decision-records/039-modes-kept-across-pauses.md)
- [052: The talking door](../../../docs/decision-records/052-talking-door.md)
- [088: The interact prompt's button and text](../../../docs/decision-records/088-interact-prompt.md)
- [096: Icons for keys and buttons](../../../docs/decision-records/096-input-icons.md)
- [110: Showing and remapping the controls](../../../docs/decision-records/110-showing-and-remapping-controls.md)
- [111: A stack of game modes](../../../docs/decision-records/111-stack-of-modes.md)

## What it is

This directory contains the things that are drawn over the world, in the game's viewport. It contains three overlays: `Letterbox`, `InteractPrompt` and `PhaseAimMarker`. How they are drawn is described in [rendering.md](../../../docs/designs/rendering.md).

## What it is not for

The dialogue's text box doesn't belong here. It belongs to the dialogue.

Menus don't belong here, the pause menu included, because a menu is something the player acts in, and menus share their screens and controls with each other.

Debugging tools that draw at the window's resolution don't belong here.

Deciding when most overlays are shown doesn't happen here. The top-level scene decides for the letterbox and the interact prompt, by the game's mode.

## Letterbox

`Letterbox` draws black bars across the top and bottom of the game's viewport. The bars slide in while its `Shown` is set, and slide out while it isn't. `Shown` is set while a cutscene's options ask for a letterbox.

Under the menu, the bars stay as they are, because the tree is paused. The bars are hidden while the map is open or closing, and also while the menu is over the map (`111 §2.1`).

## Interact prompt

`InteractPrompt` shows that the player can interact. It shows while the world's `InteractTriggerTop` isn't null, which requires that the world's `InteractTrigger` isn't null and that the trigger is live.

It shows the scene `assets/prompts/interact_prompt.tscn`: the icon of the input that interacts and the trigger's `Prompt`, such as "Talk", translated in the context `interact prompt` (`088 §2.2`). The scene's root is an `ActionPrompt`, which finds the icon (`110 §2.3`). An artist lays out the scene. `ActionPrompt` finds its image and its label by the unique names `Icon` and `Text`, and the rest of the scene is free to change (`088 §3.2`). It is placed centred over the top of the trigger's area, from where the area is now, so it follows a trigger that moves. It is placed at whole pixels. It is a canvas layer with the interface's role, above the colour pass, so dither, when it is on, doesn't change its colours (`088 §3.1`). It is shown only while playing (`052 §3`).

## Phase aim marker

`PhaseAimMarker` shows a phase that is being aimed. It is a placeholder (`015 §5.7`). It draws only while the player controller's `Phase` is a `PhaseAction.PhaseAim`, and it is drawn under the colour pass and under the menu (`039 §2.3`).

It draws a box around the target (`015 §5.7`). It draws arrows only while a direction is held; without one, it draws just the box. There is an arrow for the player and one for the target, each showing the velocity that body would leave with. The arrows start from the centre of mass of the player and the target (`015 §5.7`).
