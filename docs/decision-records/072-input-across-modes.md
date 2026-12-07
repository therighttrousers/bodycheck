# 072: Input across the game's modes

Status: closed. The outcomes are in the design docs of [the game's input](../../game/bodycheck/input/architecture.md) and [the modes](../../game/bodycheck/modes/architecture.md).

## Context

The inciting event (2026-12-06) was issue #174, taken up ahead of the real pause menu (#278). #174 is not strictly a prerequisite for #278, but it decides how the pause menu reads its input.

Some of #174 no longer applies. Cutscenes don't pause the tree (`050 §1.2`), so the dialogue box doesn't need input during a pause, and the game's viewport pauses with the game again (`050 §4.2`). The player's controller doesn't treat a button held through the end of a cutscene as a new press (`050 §4.3`).

The rest still applies, and the pause menu makes part of it urgent:

- **Nothing in the game's viewport receives input while the game is paused.** `WorldViewportContainer` forwards events to its `SubViewport` only while the container processes, and the container pauses with the game. The pause menu, `PauseMenuOverlay`, is in that viewport, so a menu with buttons would receive no presses. The map, which is also a pause, would have the same problem if it ever gained controls.
- **A press that a node handles still reaches play.** `Play` gives the player's controller input that it polls with `Input.IsActionPressed` and `Input.GetAxis`. Polling sees every action that is pressed, whether or not a node marked the press handled. The menu and the map are pauses in which no controller steps, so `IController.GameModeChanged` doesn't fire for a trip to them (`050 §4.3`). If a menu button is pressed with jump (A on a gamepad, which is also Godot's default `ui_accept`), and jump is still held when play resumes, the player jumps on the first played tick.
- **Input is read in several places, in two ways.** `GameModeManager`, `DialogueBox`, `DebugOverlay`, `CollisionDebug` and `LookSwitches` read events. `Play` polls for its playtesting and debug keys, and polls for the player's input. `Play`'s keys use `exactMatch`, but `DebugOverlay`, `CollisionDebug` and `LookSwitches` compare physical keycodes and ignore modifiers, so Ctrl+F3 counts as F3.

Goals:

- Each mode receives its own input: play, the menu, the map, dialogue, and later the interact input and the scripted input of #139.
- A press that one mode handles doesn't act in another mode.
- The pause menu can be built with Godot's own controls and focus navigation, so that it is laid out and decorated in the editor (#278).
- Hotkeys match exactly: Ctrl+F5 doesn't count as F5.

Anti-goals:

- Rebinding, which comes with the real menu.
- The real menu itself.

## 1. Input during a pause

- [x] 1.1 How do nodes in the game's viewport receive input while the game is paused?

  Options:

  - (a) `WorldViewportContainer` processes always, and its `SubViewport` is pausable, so that everything in the viewport that inherits its process mode still pauses with the game. A node that must run during a pause states so itself, as the camera rig and the pause menu do now. #174 reports that making the `SubViewport` pausable stopped the map's zoom-out. At that time the viewport was made to process always for dialogue, and the camera rig may not have set its own process mode yet. To be checked.
  - (b) A node that processes always pushes the window's events into the `SubViewport` itself, with `SubViewport.PushInput`, in place of the container's forwarding. It also has to scale the mouse's position, which the container does now.
  - (c) The menu moves out of the game's viewport, into the window's viewport. It would then be drawn at the window's resolution, outside the colour pass, unless it gets a low-resolution view of its own.

  Neil suggests (c), unless there is a good reason for the menu to stay in the game's viewport.

  Claude recommends (a). It is one line in the container, it leaves the pausing of everything else as it is, and it states the rule in one place: the viewport pauses with the game, and only the container that delivers input doesn't. (b) re-implements what the container already does. (c) changes how the menu looks, which is #278's and the artist's decision.

  Claude, after item 2.3: G.U.I.D.E reads events in the window's viewport, so it doesn't need the container. The menu's controls still do, for the `ui_*` actions that G.U.I.D.E emits and for the mouse. (c) would remove that need; (a) and (b) meet it.

  Decision (Neil): the menu stays in the game's viewport, so that it shares the game's pixel grid. That rules out (c). Claude's recommendation between (a) and (b) is still (a), with the zoom-out of the map checked when it is built.

  Decision (Neil): (a). `WorldViewportContainer` processes while the game is paused. Its `SubViewport`, and the `WorldNode` in it, still pause with the game. The zoom-out of the map is to be checked when this is built.

## 2. Where input is read

- [x] 2.1 How does each mode receive its own input? Settled by item 2.3.

  Godot delivers each event first to the focused control (`_GuiInput`), then to `_ShortcutInput`, `_UnhandledKeyInput` and `_UnhandledInput`, and a node that handles the event stops it there. Polling with `Input` sees state, not events, and ignores all of that.

  Options:

  - (a) Follow Godot's order. Controls read their own events through focus, with the `ui_*` actions, as the pause menu's buttons would. Mode keys and hotkeys are read as events in `_UnhandledInput`. A node reads input only while its mode is current, as `DialogueBox` does now by checking that it is shown. Play's input is the one exception: the player's controller samples it once per tick, so it reads state, but only state that came from presses that no other node handled (item 3.1).
  - (b) One input router reads every event, and dispatches each to the reader for the current mode. It is explicit, but it duplicates Godot's focus and propagation, and it fights the controls that a menu built in the editor brings with them.

  Claude recommends (a). It is the standard way in Godot, so a menu from the editor or from a third-party library works without changes. The rule a contributor needs is short: read events, not state, except for play's input.

  - (c) Proposed by Neil: an `InputManager`, which every input passes through, in place of Godot's order. No other class has an `_UnhandledInput` method. It builds the input map, moved from `Play.AddInputActions`. It creates the function that `Play` assigns to `PlayerController.UserInputSource`. It knows the game's mode, and raises events according to the mode, which everything that needs presses listens to.

    Neil: it would be highly uniform, which is a strength, and it would be involved in every other part's work, which is a weakness. Compromises between (a) and (c) are to be explored after the two extremes.

    Claude: Godot's controls, such as buttons and focus navigation, read their events before `_UnhandledInput`. To come before them, the manager must read in `_Input`, and must let the `ui_*` events through to the controls in the menu, or the menu's navigation has to be written again. The mode alone doesn't tell the manager when the dialogue box wants input, since a cutscene may have no dialogue. The manager depends on `modes/`, so `GameModeManager` can't subscribe to it without a cycle, and `Play` would connect them.

  Compromises, identified by Claude:

  - (d) An owner of play's input only. A class owns the input map, the player's input source, and the rule about whose presses play sees (item 3.1). It isn't aware of modes. Everything else follows (a).
  - (e) A manager at the bottom of Godot's order. Controls read their own events through focus, and the manager is the only class with `_UnhandledInput`, so it receives every event that no control handled. It is aware of modes and raises events, as in (c), but it needs no rule for letting events through. The dialogue box could become a control that takes focus while it presents a dialogue, so the manager wouldn't need to know about dialogue.
  - (f) A stack of input contexts. The manager dispatches each event, but it doesn't know the modes. Whatever becomes active, such as the menu, the map, a dialogue or play, pushes its context onto the manager's stack, and pops it when it ends. The manager offers each event to the contexts from the top down, until one handles it. This is the pattern of Unreal's Enhanced Input, which calls them mapping contexts.
  - (g) (a), with shared helpers and no manager. The root has the action names, the code that builds the input map, and one method that matches a hotkey exactly. Each part reads its own events.

  The addon G.U.I.D.E implements (f) for Godot, with remapping, which #278 will need. It is written in GDScript. A third-party C# wrapper, G.U.I.D.E-CSharp, exists.

  Neil corrected Claude: the takeover of #139 is already designed and built. In a cutscene, `PlayerController` acts on `ScriptedInput` in place of the user's input, and a script that requests a cutscene sets `ScriptedInput` to drive the player, as `RunRightOffLedge` does at the start of the game. The takeover therefore needs no context of its own.

- [x] 2.2 Would G.U.I.D.E, through its C# wrapper, work for us? Neil asked for it to be checked.

  Claude read both projects' sources on 2026-12-06:

  - **G.U.I.D.E** is by Jan Thomä (godotneers), under the MIT licence, at 0.15.1, and it is actively maintained. It is an autoload that processes always. It receives events in `_unhandled_input`, through a tracker node in each viewport, so a press that a control handled never reaches it. That is the rule of item 3.1, for free. Mapping contexts have priorities, and an action that triggers can block actions of lower priority that share its input. Contexts and actions are resources, edited in the editor. It also has remapping, with input detection and saving, and it can show input prompts, such as a gamepad's button icons, which the menu will want. An action can also be emitted as a Godot action, so that Godot's controls react to it.
  - **It evaluates actions in `_process`, once a frame, not in physics ticks.** A trigger that lasts one frame, such as `Pressed`, can therefore be missed by a physics tick when the frame rate is higher than the tick rate (G.U.I.D.E issue #183, open). The player's controller would read only held values, such as `value_bool` and axes, and continue to find presses itself, as it does now. Those values are at most one frame old when a tick reads them.
  - **G.U.I.D.E-CSharp** is by a single maintainer (Phlegmlee), under the MIT licence, with 11 stars. Its latest release, from 2026-09-08, bundles G.U.I.D.E 0.14.0, two releases behind. It is an interop layer. Each wrapper class calls the GDScript object by name, with `Call`, `Get` and `Set`. Some of its methods require a function to be added by hand to G.U.I.D.E's own GDScript files, because typed arrays don't cross from C# to GDScript, and they warn at runtime if it is missing. Creating a G.U.I.D.E resource in the editor also creates a wrapper resource beside it.

  Options:

  - (a) Use G.U.I.D.E with G.U.I.D.E-CSharp.
  - (b) Use G.U.I.D.E, and call it from C# through a thin wrapper of the game's own, covering only what the game uses: enabling and disabling contexts, and reading actions' values. Dialogue Manager is used the same way, through its own C# API.
  - (c) Don't use G.U.I.D.E. Build whichever option of item 2.1 is chosen.

  Claude leans to (b), to be checked by a trial in a copy of the project. The wrapper's value is its coverage of the whole API, but the game needs little of it, and the wrapper's lag and its edits to G.U.I.D.E's files would be the game's to manage.

  Claude tried both on 2026-12-06, in two copies of the project, with Neil's approval to download them. Copy A had G.U.I.D.E 0.15.1, called from C# through its GDScript objects. Copy B had G.U.I.D.E-CSharp 0.5.7, which contains its own copy of G.U.I.D.E 0.14.0 under `addons/guideCS/guide/`. Each copy had one mapping context, `assets/input/play.tres`, which bound jump to J, Space and gamepad A. The resource was written by hand, in the editor's format, and loaded without errors. Results:

  - **Both work with Godot 4.7.2 and the game.** Each imports with only the two errors that the unmodified project also shows on its first import. Each builds with `-p:CI=true`, passes `dotnet format --verify-no-changes`, and passes every existing test with its autoloads in place. `.editorconfig` treats `game/addons/**` as generated code, so the wrapper's C# isn't checked against the project's analyzers.
  - **The import changes the addons' files.** Godot 4.7 adds settings to their `.import` files and generates a missing `.uid` file. These generated files would be committed with the addon, so that CI's no-changes check passes.
  - **A held key reads as held in a physics tick,** through either API. `allow_additional_modifiers = false` on a key makes Ctrl+J not count as J, which gives the exact matching of item 4.1.
  - **Godot's buttons don't mark their own press as handled.** In Godot 4.7.2, `BaseButton` presses on `ui_accept` but never accepts the event, and the viewport marks only focus navigation as handled. So the Space that pressed a focused button still reached `_unhandled_input`, and G.U.I.D.E counted jump as held. Item 3.1's option (a) and item 2.1's option (a) both rely on handled events, so the same gap affects them, with or without G.U.I.D.E. A fix worked in both copies: the button accepts the event in its `ButtonDown` and `Pressed` signals, which Godot raises while the button handles the event. G.U.I.D.E then saw neither the press nor the release, and the next press after the button closed counted as jump.
  - **A release that a button receives still reaches G.U.I.D.E.** If a key is held in play, and a menu's button has focus when the key is released, the button doesn't accept the release, so jump doesn't stick.
  - **Remaining edge:** in copy A, a release and a new press in the same frame, just after a press that the button accepted, left jump released. The same pair in separate frames worked, and so did the same pair in one frame without the button. The cause isn't known.
  - **Gamepad events can't be faked in a headless test.** G.U.I.D.E ignores events from a device that isn't connected, so tests have to use keys.
  - **The wrapper adds typed C# classes and C# events,** such as `GuideAction.ValueBool` and `Triggered`, in place of `Get("value_bool")` and string signal names. Its editor plugin saves a companion `CS.tres` beside each context and action that is saved. Its copy of G.U.I.D.E is relocated, and six of its scripts still name icons at the original path, `res://addons/guide/`, which doesn't break the import.

  Decision (Neil): (b). The game uses G.U.I.D.E, at its current release, through a thin wrapper of its own.

  Rationale (Claude): the game needs only a few of G.U.I.D.E's calls. The full wrapper would bring a second, older copy of G.U.I.D.E, maintained by one person, and companion resources beside every context and action.

- [x] 2.3 Which input passes through G.U.I.D.E?

  G.U.I.D.E builds its own record of which keys and buttons are held from every unhandled event, whichever contexts are enabled. Disabling a context therefore doesn't forget a held key. When the context is enabled again, an action bound to that key reads as held at once.

  Options:

  - (a) G.U.I.D.E receives play's input, and the mode keys, debug keys and playtesting keys, in contexts. The menu and the dialogue box read their own events in Godot's order, before G.U.I.D.E, and mark every press they act on as handled, so G.U.I.D.E never records those presses. Menu buttons need the fix from item 2.2's trial. This covers item 3.1 for the menu and dialogue without a rule of the game's own.
  - (b) All input passes through G.U.I.D.E, including the menu's and the dialogue's, each in its own context. The menu's actions are emitted as Godot actions, so that Godot's focus navigation still works. A key held across a change of context then needs a rule in the game's wrapper: after a context is enabled, its actions read as released until their inputs are released. That rule covers item 3.1 for every mode, in one place.

  In both options, the contexts that are enabled follow the game's mode. `Play` switches them on `GameModeManager.GameModeChanged`, because `scenes/` already uses both `modes/` and whatever part contains the wrapper.

  Decision (Neil): (b).

  Rationale (Claude): one path for all input, and one rule for keys held across a change of context, which covers modes added later without changes.

  Consequence (Claude): Godot's `ui_*` actions must then be fed only by G.U.I.D.E. If `ui_accept` were still bound to Space in the input map, a focused button would react to the raw key and to the action that G.U.I.D.E emits, and press twice. So the game removes the keyboard and gamepad events from the `ui_*` actions, and the menu's context emits them instead.

  This also settles item 2.1: option (f), a stack of contexts, as G.U.I.D.E implements it. The game's code reads input only through its wrapper. The menu's controls still receive the mouse directly.

## 3. Buttons held across a change of mode

- [x] 3.1 What happens to a button that is held when the mode changes?

  Options:

  - (a) The user's input owns its presses. A game-side source reads the player's actions as unhandled events, and reports a button as held only from a press that it received and until `Input` shows the button released. A press that the menu, the map or the dialogue box handled never reaches it, so a button held from that press doesn't count in play until it is released and pressed again. Axes are read from `Input`, as now, so a direction held when the menu closes moves the player at once. This is the "input that owns its own presses" that `050 §4.3` left with #174.
  - (b) The world calls `IController.GameModeChanged` for trips to the menu and the map too, and the player's controller counts jump and spawn as held when play resumes, as it does when a cutscene ends. That reverses part of `050 §4.3`, in which a trip to the menu or the map is no change. It also covers only the player's controller, not the camera or any later reader.
  - (c) The game releases the player's actions with `Input.ActionRelease` when a mode ends. A key that is still held sends echo events, which press the action again, so this is fragile.

  Claude recommends (a). It uses Godot's own notion of a handled event, so it covers every mode, including modes added later, without a list of transitions. It also makes the leaving-a-cutscene half of `050 §4.3` redundant for the user's input, since the dialogue box handles the jump that ends a dialogue. The controller's rule can stay, because it also covers a button held from before the cutscene started.

  To decide with it: does phase behave like jump and spawn? Phase starts an aim while it is held, not on a press (`050 §4.3`). Under (a), phase held from a press that a UI node handled would not count until it is pressed again.

  After item 2.3, the answer is a fourth option, the rule in the game's wrapper: after a context is enabled, its actions read as released until their inputs are released. It replaces (a), since the menu and the dialogue no longer handle events of their own. Two questions remain:

  - Does the rule apply to axes, such as movement? If it does, a direction held as the menu closes doesn't move the player until it is released. If it doesn't, the player moves at once.
  - Does it apply to phase? Phase starts an aim while it is held, so under the rule, phase held through a dialogue or the menu no longer aims when play resumes. Now it does, after a dialogue (`050 §4.3`).

  Claude suggests: buttons yes, axes no. A held direction is a continuing intent, as in most platformers, and moving a little isn't a commitment the way a jump or a phase is. Phase follows jump and spawn.

  Decision (Neil): the rule applies to buttons only, phase included, and not to axes.

  Rationale (Claude): a held direction is a continuing intent, as in most platformers, and moving a little isn't a commitment the way a jump or a phase is.

## 4. Hotkeys

- [x] 4.1 How are hotkeys read, and where do they live?

  The hotkeys are the menu and map keys, `Play`'s playtesting and debug keys, F3 and F4, and the look keys 1 and 3 to 0.

  Options for reading:

  - (a) Every hotkey is an action in the input map, read as an event in `_UnhandledInput` with `IsActionPressed(name, allowEcho: false, exactMatch: true)`. `Play` stops polling for its keys. A focused control, such as a future rebinding field, then receives a key before any hotkey does.
  - (b) Hotkeys stay as they are, and the event readers check for modifiers by hand.

  Options for where:

  - (a) Each part handles its own keys, as now, and the actions are all registered in `Play.AddInputActions`.
  - (b) One node handles every debug and playtesting key, and calls the parts.

  Claude recommends (a) for both. Exact matching then comes from one call that every reader uses. Keeping each key with the part it controls leaves no part that has to know all the others.

  After item 2.3, the options for reading no longer apply: every hotkey is a G.U.I.D.E action, and a key bound with `allow_additional_modifiers = false` matches exactly. What remains is where the keys are defined and handled. Options:

  - (a) The menu and map keys are in a context that is always enabled. The debug and playtesting keys are in a context of their own, also always enabled. Each part reacts to its own actions through the wrapper, so `DebugOverlay`, `CollisionDebug` and `LookSwitches` each use the part that contains the wrapper.
  - (b) The contexts are the same, but only `Play` reacts to the debug and playtesting actions, and it calls the parts, so only `scenes/` and `modes/` use the wrapper's part.

  Claude recommends (a). A key then lives beside the code it controls, as now. Each part needs only the names of its own actions.

  Decision (Neil): (a).

## Implementation notes

- Claude decided to evaluate G.U.I.D.E in the physics tick of the wrapper's node, which runs before the mode manager's and the world's, and to turn off G.U.I.D.E's own evaluation in `_process`. Every reader then sees the same input for a whole tick, and the player's controller reads input from this tick, not from the last frame.
- While the wrapper's node is in the tree, the `ui_*` actions that controls react to have their keyboard and gamepad events erased, as item 2.3 requires. Leaving the tree reloads the input map from the project settings.
