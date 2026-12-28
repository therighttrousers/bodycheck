# 110: Showing and remapping the controls

Status: open. 3.4 is still to be settled, in issue #414. 2.5 and 2.7 are left undecided, and are in the open questions of [interface.md](../designs/interface.md#open-questions).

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

- [x] 3.7 Which keys accept in the menus and the dialogue?

  Both accept C, which is unexpected after the player binds jump to another key.

  Options:

  - (a) Space and Enter.
  - (b) Space, Enter and the key that is bound to jump in the play context. It would be an exception to 4.2, and the player can bind jump to a key that the menu already uses, such as an arrow key.
  - (c) Space and Enter by default, and let the player remap the controls of the menus and the dialogue.

  Decision (Neil): (a), and not (c) for now. Space is first, so the dialogue's prompt shows it. The keypad's Enter also accepts in both, as it did in the menus (Claude).

  Rationale: interpreting jump as "accept" is a poor substitute for interpreting all of the play context's bindings, which is itself a poor substitute for remapping (Neil). A player expects jump to advance a dialogue mostly because C did both by default, and the prompt showed C (Claude).

- [x] 3.8 Which inputs move the selection in the menus and the dialogue?

  They were the arrow keys, the D-pad and the left stick. A player who chose the right stick to move had to use another control.

  Decision (Neil): the right stick too. W, A, S and D, which Claude suggested for players who move with them, aren't added. Neil himself moves with E, S, D and F, so they would serve only one of the layouts that players choose.

- [x] 3.9 Can a stick that drifts change the icons during play, when it does nothing there?

  With 3.8, both sticks are bound in the menus, and a stick counts as used in any context, enabled or not (2.8).

  Decision (Claude): accept it. It could already happen to a player who moves with the right stick and whose left stick drifts.

- [x] 3.10 Does Space restart a conversation by accident?

  Space interacts by default, and with 3.7 it also advances. The press that ends a conversation can't start it again (3.5), but one more press can, if the player presses Space quickly to get through the lines. Putting Enter first would change only the prompt, so a fix would have to prevent the restart itself (Claude).

  Decision (Neil): leave it as it is. He tried it in the game, and had no problems with restarting conversations by accident.

## 4. Remapping

- [x] 4.1 What can the player choose for movement on a controller? Superseded in part by §4.11.

  Decision (Neil): the left or the right analog stick, and nothing else. The D-pad always moves the player too.

- [x] 4.2 Do the menus and the dialogue follow the player's remapping?

  Decision (Neil): no. Their contexts have bindings of their own, which stay as they are.

- [x] 4.3 Can the buttons that accept and cancel be remapped?

  No, as `093 §1.4` decided, and 4.2 extends that to the keyboard.

- [x] 4.4 Must bindings be unique, so that no two actions share an input?

  The question covers the actions in the play context, and also the keys that open the menu and the map, which are read while playing. An input that is also used in the dialogue or the menus isn't a collision, because those contexts are never enabled with the play context (3.5). G.U.I.D.E's remapper reports collisions (`GUIDERemapper.get_input_collisions`).

  Options, for an input that another action already uses:

  - (a) The two actions swap inputs.
  - (b) Refuse the input. To swap two actions, the player would need a spare input.
  - (c) Unbind the other action. The player could leave the menu with no way to jump.
  - (d) Let two actions share an input.

  Decision (Neil, as Claude suggested): (a). The bindings stay unique, every action always has an input, and the menu needs no error message.

- [x] 4.5 What is shown for a key that has no icon?

  This is `096 §1.2`. A player can bind any key, so remapping needs an answer. The default bindings all have icons, so 2 doesn't.

  Options:

  - (a) The player can't bind such a key. The game ignores it and continues to wait.
  - (b) A blank keycap with the key's name in Fusion Pixel.

  Decision (Neil, as Claude suggested): (a). The table has the letters, the digits, the punctuation, F1 to F12, the arrows, the modifiers and the keypad's digits, so few keys are lost. Every prompt then has an icon, and adding an icon to the table makes its key available.

- [x] 4.6 In what form is the remapping saved?

  It belongs to the user's settings, not to a save slot (`087 §2`). G.U.I.D.E identifies a remapped binding by its context, its action and its index in the action's list, so once remapping ships, reordering an action's bindings would change what a saved remapping means.

  Options:

  - (a) By the names of the action and the input, such as `"Jump": "Space"`, for each device, and only where they differ from the defaults.
  - (b) G.U.I.D.E's own form, by context, action and index.

  Decision (Neil, as Claude suggested): (a). It can be validated, the order of a context's bindings can change, and a new default reaches every player who didn't change that action.

  Consequence (Claude): a new version's default can be an input that a player has bound to another action. Loading binds the saved inputs in turn, with the swap of 4.4, so the bindings stay unique.

- [x] 4.7 Can the inputs that open the menu and the map be remapped?

  Decision (Neil, as Claude suggested): only the map's. Escape and a gamepad's Start always open the menu, so the player can always reach the options to repair a remapping. They also cancel the wait for a new input.

- [x] 4.8 Which other inputs can't be bound?

  Decision (Claude, during implementation): the directions of the sticks, and the keys that the debug context uses, such as the digits, some punctuation, and F1 to F5. The debug context is enabled in every mode and every build, so a key that it shares with jump would do both. If a release disables the debug context, its keys can be allowed.

- [x] 4.9 What happens in the menu and the dialogue if the player binds the map to an input that they use?

  The map's action is read in every mode, so on a gamepad, accepting could open the map from the menu. G.U.I.D.E lets one action block another that shares its input, but it can't tell that the menu's button to accept, a `UiJoyButton`, is the same button as the map's.

  Decision (Claude, during implementation): allow it, as 3.5 does for interact. While the menu or the dialogue is open, the input does only what their bindings say.

- [x] 4.10 Is `GUIDERemapper` used? Superseded in part by §4.15.

  `073 §1.1` planned to use it. Its methods require typed GDScript arrays of G.U.I.D.E's classes, which C# can't make, and what it does is small: it finds collisions and writes a `GUIDERemappingConfig`.

  Decision (Claude, during implementation): no. The game writes the `GUIDERemappingConfig` itself.

- [x] 4.11 Can the player bind an ability to the D-pad?

  With 4.1, they can't, so a left-handed player can't move with the right stick and use their abilities with the left hand's D-pad. Neil found this when he tried the menu.

  Options:

  - (a) Each direction of the D-pad is an ordinary button. The four directions have a gamepad binding each, which is the D-pad's by default, and they swap as other actions do.
  - (b) An option chooses whether the D-pad moves the player or can be bound. It is all or nothing, and it needs a rule for the abilities that are bound to the D-pad when the player changes it back.
  - (c) Binding an ability to a direction of the D-pad takes that direction from movement. The menu wouldn't show what the D-pad still does.
  - (d) A preset layout for left-handed players. It serves only that layout.

  Decision (Neil, as Claude suggested): (a). This supersedes the part of 4.1 that says that the D-pad always moves the player. The chosen stick always does, so the player can always move.

  Consequence (Claude): a player who moves only jump to the D-pad's down gets "down" on the button that jumped. A player who moves every ability to the D-pad gets the directions on the face buttons, which mirrors the default layout.

- [x] 4.12 Do both sticks always move the player, with no choice between them?

  It would remove a setting. It would also leave no stick for looking around, and a player couldn't turn off a stick that drifts.

  Decision (Neil): no. The player chooses the stick, as 4.1 says. Neil likes the idea of looking with the other stick, which is issue #420. Without the choice of a stick in the menu, a player who reads it before playing could think that only the D-pad moves.

- [x] 4.13 What does restoring the defaults restore?

  One button restored both devices' bindings, which was more than Neil wanted while he tried the menu.

  Decision (Neil): one device's. There is a button under each column. The gamepad's also restores the stick (Claude).

- [x] 4.14 In what order does the menu list the actions?

  Decision (Neil): roughly by how likely a player is to change them. The abilities are first, in the order in which the player gets them: jump, phase, cross and spawn. Then come interact, left, right, up, down, the stick that moves, and the map.

- [x] 4.15 Where are the player's bindings while the game runs?

  With 4.10, the defaults were in the contexts' resources and the player's changes were in a `GUIDERemappingConfig`. Everything that read a binding had to merge the two. The game also had to set a private variable of G.U.I.D.E's, because settings are restored before G.U.I.D.E accepts a config, and to disable and enable every context, because G.U.I.D.E ignores a config's changes to an enabled context. Two reviews of the finished code, by Claude, suggested the alternative.

  Options:

  - (a) In a `GUIDERemappingConfig`, as in 4.10.
  - (b) In the contexts' loaded resources. `Remapping` remembers the defaults.

  Decision (Neil, as Claude suggested): (b). Each binding is in one place, and the workarounds aren't needed. This supersedes the part of 4.10 that says that the game writes a `GUIDERemappingConfig`.

  Consequence (Claude): the game must keep the contexts' resources loaded, because an unloaded resource loses the player's bindings.
