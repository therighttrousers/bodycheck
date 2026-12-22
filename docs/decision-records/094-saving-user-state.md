# 094: Saving the user's state

Status: closed.

## Context

The inciting event (2026-12-21) was issue #330, to build what `087 §2` designed: `user://user.json`, which contains the current save slot and the settings that the options menu changes. These are the questions that `087` didn't answer. Claude decided them during implementation.

Goals:

- The settings outlast the game, as `087 §2` describes.
- A run that measures or tests something gives the same result on every machine.

Anti-goals:

- Saving the bindings of keys and buttons. Remapping isn't built yet.

## 1. When the file isn't used

- [x] 1.1 Do headless runs restore and save the user's state?

  The tests run inside Godot with the game's autoloads, and so do headless probes. `087 §2.5` assumed that a probe's run reads the file.

  Options:

  - (a) Yes, like any other run. A developer who chose Chinese would then run the tests in Chinese, and a test that presses Alt+Enter would write the developer's settings.
  - (b) No.

  Decision (Claude, during implementation): (b). A headless run has no real window either, so it would save the wrong mode.

- [x] 1.2 What is saved for the window while the game runs in the editor's Game tab?

  Godot ignores changes to the mode of an embedded window, so its mode isn't the user's choice.

  Decision (Claude, during implementation): nothing. A save from the Game tab leaves the mode out of the file, so the next run outside the editor is windowed. Preserving the file's value would need a copy of it, which `087 §2.4` avoids, and only developers run the game there.

## 2. What the file contains

- [x] 2.1 How is the window's mode saved?

  Decision (Claude, during implementation): as whether it is fullscreen, which is all that the options menu offers. The engine's own mode can also be minimized, which must not be restored.

- [x] 2.2 What happens to a file with an invalid value?

  Decision (Claude, during implementation): the same as an unreadable save (`065 §3.4`). The file is moved aside to `user.bad.json`, an error is logged, and nothing in it is applied. A name that the game doesn't know is skipped, as in a save.

- [x] 2.3 Does the file contain a version, as a save does?

  Decision (Claude, during implementation): no. Each setting is optional and independent of the others, so adding or removing one is compatible. A setting whose meaning changes gets a new name.
