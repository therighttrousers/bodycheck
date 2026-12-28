# 110: Showing and remapping the controls

Status: open. 4.4, 4.5 and 4.6 are still to be settled. 3.4 is left to issue #414. 2.5 and 2.7 are left undecided, and are in the open questions of [interface.md](../designs/interface.md#open-questions).

## Context

The inciting event (2026-12-28) was Neil's question whether issue #334 could be done in two steps: first show the icon of the input bound to each action, then let the player remap the controls. It can, because remapping only changes which input is bound. Issue #334 now covers showing the icons, and issue #413 covers remapping. This record tracks the decisions for both, so where it and an issue disagree, this record is right.

`096` made the table of icons. `088 §4.2` left open whether the interact prompt shows the player's own binding.

Goals:

- Every place that names a control shows the icon of the input bound to it, for the device that the player used last.
- The code that shows icons doesn't need to be rewritten when remapping is built.
- The player can remap the controls, and the remapping is saved.

Anti-goals:

- Chords and combos (Neil, 2026-12-17). Each action is shown as a single input.
- Showing inputs in a dialogue's lines (Neil, 2026-12-17), because "press [X] to phase" breaks the fourth wall.
- The design of the tutorial prompts in `Outside`, such as "[C] Jump". They come later, and can use what this record settles.

## 1. The default bindings

- [x] 1.1 Which keys does the keyboard have?

  It had two sets of bindings: W, A, S and D with J, K and L, and the arrow keys with C, X and Z.

  Decision (Neil): only the arrow keys with C, X and Z, because nobody uses the other set. Each of the player's actions then has one key to show and to remap. The menu's `ui_accept` still has several, C, Enter, the keypad's Enter and Space, but no prompt shows it.

- [x] 1.2 Does interact have an input of its own?

  The player interacts by pressing up, so an attempt to move can start a conversation. Neil once talked to a lampfly by accident, when trying to move with a controller's D-pad.

  Options:

  - (a) Interact is an action of its own, with the same bindings as up.
  - (b) Interact is an action of its own, with inputs that nothing else in play uses.

  Decision (Neil): (b). Up no longer interacts.

- [x] 1.3 Which inputs are interact's?

  Decision (Neil): Space on the keyboard, and the top face button on a controller, which is Y on an Xbox controller and X on a Switch controller. Space is a big, slow key, so it will never be a default for movement or for one of the player's abilities.

  Consequence (Claude): the button is bound by its position, as jump and phase are. Godot's name for it is `JoyButton.Y` on every controller.

- [x] 1.4 Does interacting stop the camera from looking up or down?

  Decision (Claude, during implementation): yes, as every other input except the one for looking does. Up no longer interacts, so the look's delay isn't needed to tell the two apart, but it is unchanged.

## 2. Showing an action's input

- [x] 2.1 Which icon shows movement on a controller?

  Movement is bound to both an analog stick and the D-pad.

  Decision (Neil): always an analog stick, never the D-pad. On the keyboard, the icons are those of the keys.

- [x] 2.2 How does the game know which device was used last?

  Decision (Claude, agreed by Neil): `GameInput` tracks it from the events that it receives. It ignores mouse motion, and stick movement within a deadzone.

- [x] 2.3 What do the prompts depend on?

  Decision (Claude, agreed by Neil): one lookup in `input/`, which returns an action's icon for the device used last. It is the only code that reads bindings in order to show them, so remapping changes the lookup and not the prompts. The prompts refresh when the device changes, and when G.U.I.D.E emits `input_mappings_changed`, which it also does when a remapping is applied. One reusable control, an icon beside a short translated word, serves every prompt. The details may change during implementation.

- [x] 2.4 Which icons does an unrecognised controller get?

  Decision (Claude, agreed by Neil): an Xbox controller's, because Godot names buttons by their positions on one.

- [ ] 2.5 What is shown for "Move" in a tutorial prompt?

  It needs an icon of a stick as a whole, or of its left and right directions together. The table has only one icon for each direction. Neil left this undecided.

- [x] 2.6 Do the icons change when the gamepad disconnects, or when the scene changes?

  Decision (Claude, agreed by Neil): no. The icons change only when the player uses another device. A gamepad that disconnects doesn't mean that the player has moved to the keyboard, and a console has no keyboard. So the game remembers the gamepad's family, not which gamepad it was. A player who starts the game from the title screen with a gamepad sees a gamepad's icons at once.

- [ ] 2.7 What would a port to a console need?

  The icons are the keyboard's until the player first uses a gamepad, so a console's build would have to start with its own controller's. The game also finds a gamepad's family by its name (`093 §1.2`), which chooses both the icons and the buttons that accept and cancel. A console might report another name, so its build would have to set the family itself.

- [x] 2.8 How far must a stick or a trigger move to count as used?

  Options:

  - (a) Past a constant, such as halfway. With a constant above the dead zone, a player who pushes the stick a little moves the character while the keyboard's icons still show.
  - (b) Past the dead zone that its own binding configures.

  Decision (Neil): (b). The icons then change when the stick starts to do something. A stick that drifts out of its dead zone changes the icons, but it also moves the player. A stick that isn't bound to anything never changes them (Claude).

## 3. Where inputs are shown

- [x] 3.1 Where does the interact prompt's icon come from?

  Decision (Neil): from interact's own binding, for the device used last. This settles `088 §4.2`.

- [x] 3.2 What does the dialogue box show?

  Decision (Neil): in its lower-right corner, the input that advances the dialogue, after a line has been typed out or its responses show. The words suggested in issue #334 are "Next", and "Choose" when there is a choice.

- [x] 3.3 Does interact's input also advance a dialogue?

  With 1.3, the player starts a conversation with Space and advances it with C. On a controller, they start it with the top button and advance it with the button that accepts. If interact's input advanced it too, the player could press one button throughout, but `advance` would have two inputs, and the box would need a rule for which to show.

  Decision (Neil): no. The dialogue box reads only the dialogue context's own bindings, and never looks up what interact is bound to.

- [~] 3.4 Can the player choose the response that leaves with one press?

  Leaning (Neil): yes. One response in a list can be tagged as the "cancel" response, which is usually "Never mind.", and an input chooses it, as in Nintendo's games. No prompt shows that input.

  While a line is typing out, that input does nothing: it neither finishes the typing nor chooses a response (Neil).

  Neil wants this in a PR of its own, so issue #414 has the questions that are still to be settled.

- [x] 3.5 What if the player binds interact to an input that the dialogue also uses, such as the one that advances it or the one that chooses the cancel response?

  Decision (Claude, agreed by Neil): allow it. In a dialogue, the input does what the dialogue's bindings say, whatever interact is bound to.

  Rationale (Claude): interact is in the play context and the dialogue's inputs are in the dialogue context, and the two are never enabled together. A button that is held when a context is enabled reads as released until the player releases it (`072`). So the press that starts a dialogue can't also advance or cancel it, and the press that ends it can't start it again.

- [x] 3.6 Where is the dialogue's prompt?

  The lower-right corner of the box contains the line, or the responses if there are any, so the prompt needs space there.

  Options:

  - (a) Over the text. A long line or a third response would run under it.
  - (b) Below the panels, in the lower-right corner of the screen, with the panels raised to leave space for it.
  - (c) Below the line, in the line's panel, or below the responses, in theirs.

  Decision (Neil): (b), which is simpler. It needs only one prompt, and the panels stay as they were.

  Claude built (c) first. It took two prompts, one in each panel, and made the panels taller for responses and for long lines.

## 4. Remapping

- [x] 4.1 What can the player choose for movement on a controller?

  Decision (Neil): the left or the right analog stick, and nothing else. The D-pad always moves the player too.

- [x] 4.2 Do the menus and the dialogue follow the player's remapping?

  Decision (Neil): no. Their contexts have bindings of their own, which stay as they are.

- [x] 4.3 Can the buttons that accept and cancel be remapped?

  No, as `093 §1.4` decided, and 4.2 extends that to the keyboard.

- [ ] 4.4 Must bindings be unique, so that no two actions share an input?

  The question covers the actions in the play context, and also the keys that open the menu and the map, which are read while playing. An input that is also used in the dialogue or the menus isn't a collision, because those contexts are never enabled with the play context (3.5). G.U.I.D.E's remapper reports collisions (`GUIDERemapper.get_input_collisions`).

- [ ] 4.5 What is shown for a key that has no icon?

  This is `096 §1.2`. A player can bind any key, so remapping needs an answer. The default bindings all have icons, so 2 doesn't.

- [ ] 4.6 In what form is the remapping saved?

  It belongs to the user's settings, not to a save slot (`087 §2`). G.U.I.D.E identifies a remapped binding by its context, its action and its index in the action's list, so once remapping ships, reordering an action's bindings would change what a saved remapping means.
