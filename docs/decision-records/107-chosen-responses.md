# 107: Remembering chosen responses

Status: closed.

## Context

`106 §4` settled that the game remembers which responses the player has chosen in dialogue (#405), and that a tag marks the responses that it doesn't remember (#216). This record has what was decided while building it.

## 1. Identifying and marking responses

- [x] 1.1 What marks a response that isn't remembered, and which responses need it?

  Built so (Claude, agreed by Neil): the tag `[#untracked]`. "Never mind." has it everywhere, as does "Can you close?", whose answer changes each time. "Let's wait.", said to the system console, has it too, because the console offers the same decision again, and dimming one side of a decision would suggest that it is used up.

- [x] 1.2 What identifies a response?

  `106 §4.2` says that a response's `StaticId` is its English text unless the file gives it an ID. That is what Dialogue Manager's code means to do, but a response without an ID in fact has an empty `StaticId`. All the responses of a dialogue then had the same key.

  Options:

  - (a) Give every tracked response an ID in the dialogue file. An ID must be unique in the whole game, and it is also the translation key, so this would settle the open question of translation keys as a side effect.
  - (b) Find the response's text in the compiled dialogue. This would repeat Dialogue Manager's own search for the responses to a line.
  - (c) Use the text that the player sees. It changes with the language and with an `[if ...]` in the text.
  - (d) Change one expression in our copy of Dialogue Manager, so that `StaticId` is the text when there is no ID.

  Built so (Claude, agreed by Neil): (d). An upgrade of the addon undoes the change, and a test fails if it does.

- [x] 1.3 What are the response under the cursor and the responses chosen before called?

  Both were "chosen". Built so (Claude, agreed by Neil): the response under the cursor is "selected", and "chosen" means that the player has chosen it.

## 2. Loops

- [x] 2.1 Does a player who only presses jump always leave a loop?

  Not if the loop has an untracked question. "Can you close?" stays selected, and the player asks it until they move on.

  Built so (Claude, agreed by Neil): that is left as it is, because the question has a new answer each time, and the player can move on at any moment.
