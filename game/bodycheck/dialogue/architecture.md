# Dialogue

Relevant decision records:
- [044: Dialogue](../../../docs/decision-records/044-dialogue.md)
- [050: The cutscene mode](../../../docs/decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../../../docs/decision-records/051-scripted-run-at-the-spawn.md)
- [053: Cancelling tasks](../../../docs/decision-records/053-cancelling-tasks.md)
- [063: World state, and talking to entities](../../../docs/decision-records/063-world-state-and-talking-to-entities.md)
- [072: Input across the game's modes](../../../docs/decision-records/072-input-across-modes.md)
- [074: The interface's text, and translating it](../../../docs/decision-records/074-interface-text-and-translation.md)
- [098: Parts that top-level scenes share](../../../docs/decision-records/098-shared-parts-of-scenes.md)
- [106: Dialogue loops, and responses beside the line](../../../docs/decision-records/106-dialogue-loops.md)
- [107: Remembering chosen responses](../../../docs/decision-records/107-chosen-responses.md)
- [110: Showing and remapping the controls](../../../docs/decision-records/110-showing-and-remapping-controls.md)

## What it is

This directory contains `DialogueBox`, the game's dialogue presenter. `DialogueBox` implements Core's `IDialoguePresenter`, and it is also the text box that shows each line.

`DialogueState` is what a dialogue file can see of the entities that the dialogue is about. `GarbledDialogueLabel` and `Garble` display a line in garbled form. `ResponseLabel` displays a response. `DialogueTags` reads the tags of a line or a response, such as `[#garble=0.5]`, and throws a `FormatException` for one that is written wrongly.

For how dialogue is written, displayed and translated, read [dialogue.md](../../../docs/designs/dialogue.md).

## What it is not for

Dialogue files are content, not code, so they don't belong here. Neither do the scenes and the theme that give the box its look. Running a dialogue when a level asks for one is the job of a runner, not a presenter. The cutscene that a dialogue plays in is a mode.

## Presenting a dialogue

Set `GameState` before any dialogue runs. Set `World` too if a dialogue may request an action, since the action runs in it. The `GameState` must then be the one that the world was built with.

A scene without a world, such as a cutscene of its own, leaves `World` null, and shows a dialogue on another tick, such as a `RealTimeScheduler`'s. A dialogue that requests an action then fails (`098 §1.2`).

The `GameState` supplies the entities and speakers. A dialogue file receives it as an extra game state, so that lines can branch on the state of the game. The file also receives a `DialogueState`, which contains the states of the entities that the dialogue is about, taken from the `GameState`. `GameState` and `DialogueState` are each a separate script, because Dialogue Manager only finds a C# method on an object whose script is a C# file (`063 §3.2`, `§3.3`).

A dialogue refers to its file by name, with no directory and no extension. The box loads the file from `assets/dialogue`. The world checks, as it is built, that each dialogue's file contains its title, using `Contains`. A file contains a title if Dialogue Manager's resource for the file lists the title among its cues.

### Requested actions

`DialogueState.Act` requests that an entity run an action, and it returns a .NET `Task` that completes when the action ends. `Act` is called off the tick, so it only queues the action. The presenting method starts queued actions on the tick, at its next check. Those checks happen in each of its waits. The `Task` from `Act` is what makes `do` wait for the action.

An action is a `TriggerAction` given by name. It runs on the controller of the entity in the world that has the state's ID. If no dialogue is presented, the task finishes at once and the action doesn't run. The task also finishes if the dialogue ends before the action starts. A started action's task finishes only when the action finishes, fails or is cancelled, so the dialogue can end while the action still runs.

An action that throws before its first unfinished wait fails the dialogue. That covers an unknown action name, an entity not in the world, an entity with no controller, and an action the controller doesn't respond to. A failure after that wait doesn't fail the dialogue. It goes to the world's unhandled sink, and the dialogue goes on. The task still finishes, so the caller doesn't wait on a failed action.

### Queueing and ending

The box presents one dialogue at a time. If no dialogue is presented, a new one starts at once. Otherwise it waits in a queue, and starts when the dialogue before it ends. If that dialogue fails or is cancelled, the new one fails or is cancelled with it, and never starts. The queue is a `ReentrantTask` with `Reentry.Queue`, so two dialogues requested in the same tick, for example by a `Fanout`, play in turn. Each dialogue runs as an async method on the tick of the world it is presented for, and that method ends when its dialogue ends (`044 §2.5`, `051 §3.5`, `053 §3.1`). The method's task finishes in the same tick, so anything awaiting it resumes in that tick. If that world is dropped, the method unwinds, and the box drops the dialogue.

When a dialogue ends for any reason, the box clears its line, completes the tasks of any requested actions that never started, and hides its UI. Completing those tasks releases the mutations that called `Act`, since no wait will start those actions now.

### Errors

A missing dialogue file or an unset `GameState` throws before the dialogue's first wait. With no dialogue ahead of it, the exception reaches the caller of `Show`. For a dialogue that a trigger starts, it comes out of the world's physics step.

An invalid garble tag fails the dialogue's task. The message for a bad tag names the file and the starting title, not the line with the tag.

An error from Dialogue Manager fails the dialogue's task only if the .NET `Task` that Dialogue Manager returns faults. The addon's C# bridge only ever sets a result on that `Task`, so an error raised inside the addon's GDScript doesn't reach the box.

A failure after the dialogue's first wait fails its task, and so does any failure of a queued dialogue. The failure passes to whatever awaits the task. A failed dialogue task doesn't make the world's tick throw, and a failure that nothing awaits is logged as an error by the world.

## The text box

The box is a `CanvasLayer` in the interface's canvas layer, so no post-process, such as the colour pass, changes it. It sits along the bottom edge of the game's viewport. Its `Visible` is set from outside, and is true only in a cutscene. Within a cutscene, the UI shows, and takes input, only while a dialogue is presented. So a cutscene without a dialogue, such as a script's cutscene, shows no box. The box pauses along with the viewport, so it reads no input while the game is paused (`050 §4.2`).

The box shows the speaker's name, which arrives already translated, so the box doesn't translate it again. The speaker is the one that the line names, found through `GameState`. The box shows the speaker's avatar beside the line if `assets/avatars/` has a PNG named for the speaker's untranslated kind name, `KindName`. Avatars are meant to be 48 by 48 pixels. The avatar has a border. A speaker without an avatar shows no avatar area.

The box's look is content, so that an artist can change it in the Godot editor. Its layout is the scene `assets/dialogue/dialogue_box.tscn`, in which `DialogueBox` finds the controls that it fills by their unique names. Each response is an instance of `assets/dialogue/response.tscn`, whose root is a `ResponseLabel`. That label's exported properties set how a response looks when it is selected, when the player has chosen it before, and when it isn't allowed. The scene of the box contains a sample speaker, line and responses, so that the layout can be judged in the editor. The box clears them when it is created, because it shows before its first line arrives.

The panels and margins of the box are placeholders. Its font, styles and colours come from the theme `assets/dialogue/dialogue_theme.tres`. The font sets each line's height. The box's height also depends on its avatar area, which is 50 pixels tall, and on how many lines and responses show. The panels in the scene are aligned to the bottom of their containers, so that their bottom edges stay in place while the box's height changes.

The responses are in nested containers. `ResponsesOuter` has a fixed width, and is visible for the whole of a line that has responses, so that the line wraps the same way before and after they show. `ResponsesInner` is visible only once they show.

An `ActionPrompt`, `NextPrompt`, shows which input advances (`110 §3.6`). It is visible only while the box waits for the player to go on or to choose a response, and the box sets its word to match. It is beside `OuterHBox`, which contains the panels, so showing and hiding it doesn't move them. The scene raises `OuterHBox` with an offset transform, to leave space for the prompt below.

A locale with a version of the font of its own remaps the font file, so the theme's fallback applies in every locale ([interface.md](../../../docs/designs/interface.md#fonts-for-each-language)).

The box shows each line in a `GarbledDialogueLabel`. Dialogue Manager answers each line request through a .NET `Task`, on Godot's frames, at least a frame after the request. The box polls that `Task` on each tick, and then calls `ITick.UntilCompleted`, so a line appears in the first tick after it arrives. The box reads the player's request to go on from the dialogue input context's `advance` action, in its own physics tick, which runs before the world's (`044 §1.4`, `053 §3.2`). The `choose_up` and `choose_down` actions move the selection through the responses. The box stores the last press, and the dialogue takes it in its wait on the world's tick, so each press does one thing. When a press ends a wait, such as by skipping the typing, the dialogue goes on in the same tick.

### The presenting method

The presenting method reads as the dialogue runs, one line at a time: fetch the line, show it, type it out, and wait for the player to go on or choose a response. Each step that takes time is an async method of its own. A `TickTask` has no result, so a step that produces a value, such as the fetched line or the id of the next line, passes it to a callback. The state of a line, such as whether it has typed out and which response is selected, is in the method's local variables. Only what arrives off the tick is in the box's fields: the requested actions and the player's last press. Every wait in a dialogue checks its condition on each tick, starts the requested actions, and passes the player's press, if any, to the code that handles it.

### Typing and choosing

The box learns that typing has finished from the label's `FinishedTyping`, not from its `IsTyping`. `IsTyping` is false during an inline wait partway through the line, so using it would end the line too early.

While the line types, a press of `advance` skips to the end of the typing, which runs the line's remaining inline mutations. Once the line has typed out, a press advances the dialogue. A line without responses sets the next line. A line with responses records the selected response as chosen, and sets that response's line, but only once the responses show.

Responses show 0.25 seconds after the line has typed out, and presses before then are ignored. The first allowed response that the player hasn't chosen before starts out selected, or the first allowed one if there is none. Up and down move the selection, wrapping at either end and skipping each response that isn't allowed. If no response is allowed, the dialogue fails, since the player could never go on (`106 §2.3`).

`GameState` contains which responses have been chosen. The box records each one unless its tag `untracked` says not to, and identifies it by the dialogue's file, its title and the response's `StaticId` (`107 §1.2`). The game's copy of Dialogue Manager is changed so that `StaticId` is the response's untranslated text when the file gives it no ID. Upstream's is empty. Make the change again after upgrading the addon: it is in `create_response` in `dialogue_manager.gd`, and `DialogueTest` fails without it.

## Garbled lines

`Garble` replaces letters and digits in a line's text with tofu, which are glyphs from U+EB01 to U+EB0C in the Unicode private use area. There is one for each width from 1 to 12 pixels. `Garble.TofuOf` returns the tofu of a width, and each letter is replaced by the tofu of its own width, so that garbling a line doesn't change where it wraps (`106 §3.1`). `GarbledDialogueLabel` measures the letters in its font. Only the tofu font, which is the dialogue font's fallback, may have glyphs there, so the tofu look the same in every locale. A locale's font must have none there. A test checks that the dialogue theme's base font lacks them, and that the fallback has them with the right widths. Fusion Pixel, the dialogue theme's font, draws glyphs from U+E000 to U+E24F, below the tofu. Each tofu is one UTF-16 code unit, because Dialogue Manager counts text in code units and a two-unit glyph would put pauses in the wrong place.

Garbling is for the Voice's broken lines. The fraction of garbled letters comes from the line's `garble` tag, written as `garble=0.5`. A line with no garble tag has a fraction of 0. `DialogueTags` reads the tag. A line with more than one garble tag, or a value that isn't a number from 0 to 1, throws a `FormatException`.

`Garble.Apply` chooses which letters to garble from a seed and a step. The seed is the line's static ID, or Dialogue Manager's ID when the line has none. A translation keeps the seed, though its text differs. The letters are ranked by a hash, and the first ones are garbled. So a larger fraction garbles the same letters as a smaller one, and more. A new step garbles a different set of letters. BBCode tags, spaces and punctuation are never garbled, so lines wrap and pause as written, and character positions stay the same at every step.

`GarbledDialogueLabel` extends Dialogue Manager's `DialogueLabel`. The label takes its settings from the box's scene, and some of them must stay as they are. BBCode is enabled, for inline tags. The height fits the text, because a label in a container shows nothing without `FitContent`. Visible characters are counted after shaping, which is how inline mutations are placed. The base label types the line out, pausing at punctuation, and it runs inline tags and mutations as it reaches them.

The box sets `GarbleFraction` before it sets `DialogueLine`, because the label garbles the text when the line is set. The garble step is the time since the line was set, divided by half a second. When the step changes, the label reshuffles the garbled letters. It restores the visible count afterwards, since garbling replaces letters one for one. A line with no garble is never reshuffled. A line that Dialogue Manager has freed shows no text.
