# 077: Interface sounds

Status: closed.

## Context

The inciting event (2026-12-12) was the upgrade to Godot 4.8 (`076`), which lets a theme set the sounds that its controls play. Neil added placeholder sounds to the menu theme, for buttons and tab bars when they are hovered, focused and pressed. The project's settings send these sounds to a new `UI` bus.

The menu muffles the game's sound (`021 §2.5`), with a filter on `Master` (`021 §2.1`). Every bus sends to `Master`, so the filter would muffle the interface's sounds too.

## 1. Muffling

- [x] 1.1 Are the interface's sounds muffled with the rest? Decision (Neil): no. They play while the menu is open, which is when the game's sound is muffled, and they should sound clear.
- [x] 1.2 Where does the filter go, so that it doesn't muffle the interface? Options:

  - (a) A filter on each of `Sfx` and `Music`, which `Muffler` sets together.
  - (b) A `Game` bus with the filter, which `Sfx` and `Music` send to, and which sends to `Master`. `UI` sends to `Master` directly.

  Decision (Claude, during implementation): (b). There is still one filter, so `Muffler` and the layout's single closed cutoff stay as they were, apart from the bus's name. A bus added later for the game's sound is muffled when it sends to `Game`, with no change to `Muffler`.

## 2. Volume

- [x] 2.1 Does the options menu get a volume slider for the `UI` bus? Decision (Neil): no, for now. The `Master` slider sets the interface's volume.
