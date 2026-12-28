# 106: Dialogue loops, and responses beside the line

Status: closed. What is agreed in section 4 but not built is in [dialogue.md](../designs/dialogue.md)'s open questions.

## Context

Neil reworked the dialogue box and the dialogue files (2026-12-27, issues #403 and #404). Responses used to show under the line, and pushed it upward when they appeared. A player could ask only one question each time they talked to something.

Goals:

- The line stays where it is when its responses show.
- A player can ask everything they want to in one conversation.
- Writers have a short set of guidelines about how dialogue works, as opposed to what the characters say.

## 1. Guidelines for writing

- [x] 1.1 When should a dialogue loop?

  Decision (Neil): when there are several possible responses. A loop has a response that clearly leaves, which is mostly the same text everywhere, "Never mind." in English. A response that results in an important action ends the dialogue. A greeting isn't repeated in the loop.

  Refined (Claude, agreed by Neil): only when the responses are questions. A decision, such as whether to wake the robots, and a fake choice (`044 §5.4`) don't loop.

- [x] 1.2 What may a response refer to?

  Decision (Neil): whatever is visible on the screen when the player chooses it. Claude proposed the narrower rule that it must make sense beside every line that it can appear next to. Neil kept his wording, because the screen also shows other things, such as a door that the player is standing next to.

- [x] 1.3 How long may responses and lines be?

  Decision (Neil): avoid more than three responses, and try to avoid a response that wraps. More than three no longer push the line upward, but they look awkward beside a short line. A line that has responses should be short, but a long one matters less than a long response, and writers can split it.

- [x] 1.4 Is there a standard set of responses?

  Neil wants the same meaning to have the same text everywhere, such as "Where am I?" and never also "What is this place?". The set can't be closed before translation starts, and he was unsure about keeping a provisional one outside the dialogue files.

  Decision (Claude, for Neil's review): no separate list. Writers search the dialogue files for a response that means the same before they write a new one. A list would be a second source that has to be kept in step with the files.

- [x] 1.5 Where may a reply change the game's state?

  Dialogue Manager gives responses only to the line directly before them, so a mutation after a reply's last line makes the responses belong to an empty line. Neil had put one mutation in the line's text, with `[do ...]`, because the same line also read the state with `[if ...]`.

  Decision (Claude, agreed by Neil): before the reply's last line, and never in a line's text. Translators receive the text with the mutation in it. If a translation lacked it, the west door would never record that it refused, and the story would stop.

## 2. The box

- [x] 2.1 Where do the responses show?

  Decision (Neil): in a panel to the right of the line. Its width is reserved while the line types out, so that the line doesn't wrap again when the responses show. The chosen response is underlined. The marker `>` that it had before used too much of the width.

  The panels are aligned to the bottom of their containers (Claude). They were centred, so they moved up and down with the height of the line and the responses.

- [x] 2.2 When do the responses show?

  Decision (Neil): 0.25 seconds after the line has typed out, when the player can also choose one. Before, they showed at once, unmarked, and the player could choose one after 0.5 seconds. That was longer than necessary.

- [x] 2.3 How does a response that isn't allowed look, and can the player move to it?

  Options:

  - (a) Struck through. At this font size, the line runs along the tops of the lowercase letters, which makes them hard to read.
  - (b) Dimmed.

  Decision (Neil): (b), at 25% opacity, and the player can't move to it.

  Built so (Claude): a line with no allowed response fails the dialogue, because the player could never go on.

## 3. The garble

- [x] 3.1 How do garbled lines keep their wrapping?

  The tofu was 6 pixels wide whatever letter it replaced (`044 §3.3`). In 249 of 400 garbled versions of the Voice's lines, a word was on a different row than in the clean line, and in 25 the number of rows differed.

  Options, each of which left every word in its row in all 400:

  - (a) Fill in the garbled letters, with BBCode for the text and background colours (Neil). The background is taller than the letters, so it covers parts of the rows above and below.
  - (b) Make the garbled letters transparent, with BBCode (Neil). They look like stray spaces.
  - (c) A tofu for each width (Claude). It looks almost the same as before.

  Decision (Neil): (c). The tofu font is still one image that an artist can redraw (`044 §3.6`), now with 12 cells.

  Neil then filled the boxes in. They used to be outlines.

## 4. Remembering chosen responses

- [x] 4.1 How does a response that was already chosen look?

  Decision (Neil): dimmed to 60% opacity, to be tried.

- [x] 4.2 What is stored?

  Decision (Claude, agreed by Neil): the game's state contains a set of keys, each made from the dialogue's file, its title and the response's `StaticId`. The `StaticId` is the response's English text unless the file gives it an ID. A response whose text is changed counts as new.

- [x] 4.3 Which responses aren't remembered?

  "Never mind." shouldn't dim, and neither should a question whose answer changes each time it is asked.

  Decision (Neil): a tag on the response says so, since its text differs by language. This needs the parsing of tags to be moved out of `Garble` (#216).

- [x] 4.4 Which response starts as the chosen one?

  In a loop, a player who only presses jump asks the first question for ever.

  Decision (Claude, agreed by Neil): the first one that hasn't been chosen yet.
