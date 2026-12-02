# `game/bodycheck/overlays/`

Relevant decision records:
- [015: The phase ability](../../../docs/decision-records/015-phase.md)
- [039: Pausing for the menu and the map](../../../docs/decision-records/039-modes-kept-across-pauses.md)
- [052: The talking door](../../../docs/decision-records/052-talking-door.md)

## What it is

This directory contains the things that are drawn over the world, in the game's viewport. It contains four overlays: `Letterbox`, `PauseMenuOverlay`, `InteractPrompt` and `PhaseAimMarker`. How they are drawn is described in [rendering.md](../../../docs/designs/rendering.md).

## What it is not for

The dialogue's text box doesn't belong here. It belongs to the dialogue.

Debugging tools that draw at the window's resolution don't belong here.

Deciding when most overlays are shown doesn't happen here. The top-level scene decides for the letterbox, the pause menu and the interact prompt, by the game's mode.

## Letterbox

`Letterbox` draws black bars across the top and bottom of the game's viewport. The bars slide in while its `Shown` is set, and slide out while it isn't. `Shown` is set while a cutscene's request asks for black bars.

Under the menu, the bars stay as they are, because the tree is paused. The bars are hidden in the map.

## Pause menu

`PauseMenuOverlay` is the menu. It is a placeholder: a panel that says the game is paused. It is shown only in the menu mode.

## Interact prompt

`InteractPrompt` shows that the player can interact. It draws while the world's `InteractTriggerTop` isn't null, which requires that the world's `InteractTrigger` isn't null and that the trigger is live.

It draws `assets/prompts/interact.png`, a placeholder speech bubble, centred over the top of that trigger's area. It is placed from where the area is now, so it follows a trigger that moves. It is drawn at whole pixels, under the colour pass and under the menu. It is shown only while playing (`052 §3`).

## Phase aim marker

`PhaseAimMarker` shows a phase that is being aimed. It is a placeholder (`015 §5.7`). It draws only while the player controller's `Phase` is a `PhaseAction.PhaseAim`, and it is drawn under the colour pass and under the menu (`039 §2.3`).

It draws a box around the target (`015 §5.7`). It draws arrows only while a direction is held; without one, it draws just the box. There is an arrow for the player and one for the target, each showing the velocity that body would leave with. The arrows start from the centre of mass of the player and the target (`015 §5.7`).
