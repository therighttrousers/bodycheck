# 044: Dialogue

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event, on 2026-11-04, was the breakdown of the first slice, "The call and the lock-in" (issue #142). That slice needs the first parts of the dialogue infrastructure (issue #128): a text box at 320x240, lines in order, and fake choices. Later slices need branching, conditions on the game state, flags set from choices, and a "Sleep" option for every robot.

Neil stated the goals and requirements. The dialogue system is not to be our own. It needs good support for translation, which is tied to the game's text being drawn at 320x240, where scripts differ a lot in how many pixels they need: Latin letters can be 8 or 9 pixels tall, while Chinese characters are at least 16. Using the system may need coding, since every prospective collaborator codes, or wants to learn.

## 1. The backend

- [x] 1.1 The candidates were Ink (through GodotInk), Yarn Spinner, Dialogue Manager, and Clyde. Neil added the last two.

  Decision (Neil): Ink is ruled out because translation is not part of its model.
- [~] 1.2 Findings of a desk spike by Claude, on 2026-11-04, from the projects' docs and not yet tried:
  - **Yarn Spinner** is the official C# integration for Godot. Lines get IDs, and its tools write CSV string tables, which become Godot `.translation` files that are read through `Tr()`. Its docs name Godot 4.1 and newer and recommend 4.5. Support for 4.7 is unconfirmed. A GDScript version is in alpha.
  - **Dialogue Manager** is an addon in GDScript with first-class .NET support. It uses Godot's own translation: static line IDs (`[ID:...]`), extraction through Godot's "Extract Translatable Strings", and CSV or PO. Its releases name Godot 4.7, and it is actively maintained.
  - **Clyde** is an addon in GDScript only, so C# reaches it through Godot's dynamic calls. Translation is a stated requirement of every feature, and it has tools to export lines for translators. Its minimum is Godot 4.3. Its repository was last updated in August 2025, so its maintenance is in doubt.
- [x] 1.3 Decision (Neil): use Dialogue Manager, provisionally. There is to be no hands-on spike. Instead, we find out what Dialogue Manager costs us while implementing. These are the things to watch for, which a spike would have checked:
  - It builds and runs.
  - It passes CI's checks: the build changes no files, and no file Godot writes is left uncommitted.
  - It has a C# API that is typed, or that can be wrapped thinly.
  - We can drive it: we request the next line when our dialogue mode is ready for it, on our clock, rather than it running itself on Godot's timers or signals.
  - Translation goes through Godot's `TranslationServer`, with stable line IDs.
  - Its presentation can be ours: our text box, our font, and the garble (§3).
- [~] 1.4 Findings from installing it, by Claude, on 2026-11-05 (issue #164). The version was v4.2.0, the latest. It was vendored whole into `game/addons/`, with its editor plugin and its autoload on.

  Building and tests: it builds, and the tests pass, but only once the project has been imported in full. gdUnit4Net imports a project it finds unimported by running the editor for 100 frames, and with Dialogue Manager's editor plugin, those frames end before the import does. As a result, the scripts' classes are missing and the tile's mesh isn't imported. `scripts/dev-setup.ps1` now runs `--import`. On a fresh project, the plugin reports two errors as it imports, an unrecognized UID and a resource saved to an empty path, which change nothing.

  C# API: it is a typed wrapper over the GDScript singleton, with static methods and events. `DialogueLine` and `DialogueResponse` are plain C# classes. The wrapper is thin enough to use directly.

  Driving it: we drive it by requesting each line, and nothing runs on its own timers. However, it answers on Godot's frames, a frame or more after the request, with a .NET `Task`, so it can't be called from the tick. The text box, which only draws and runs on frames, calls it while the world is paused. Only the end of a dialogue reaches the tick (§2.4).

  Presentation: it is ours, since we use none of its balloons.

  Translation, tried by Claude on 2026-11-05 in a copy with the debug dialogue, with IDs written by hand and a French `.po` file: by default, a line's static ID (`[ID:...]`) is its translation key, in the context `dialogue`, and a line without one is keyed by its text. Lines and responses came out in French through Godot's `TranslationServer`, with `--language fr`, from a `.po` file listed in the project's translations. Its editor plugin adds each dialogue file to the project's translation templates, `locale/translations_pot_files` in `project.godot`, for Godot's "Extract Translatable Strings". A new dialogue file therefore changes `project.godot` once the editor or an import sees it. The plugin's extraction runs headless only inside the editor (`--headless --editor -s` with a script), and gives each key and context, and a comment for translators with the speaker and the English line.

  Translation and English: once any translation is loaded, every locale looks lines up by ID, English included. So, with no English translation, English shows the IDs. A line missing from a locale's file shows its ID too (§5.3).

  Speaker names: they are extracted for translation, but Dialogue Manager doesn't translate them when it shows a line. So the box has to translate them, with `Tr(character, "dialogue")`.
- [x] 1.5 The text box uses Dialogue Manager's `DialogueLabel` (Claude, 2026-11-05, issue #165). A plain label was rejected because it shows Dialogue Manager's inline tags as raw text and silently skips its inline mutations.

  Our subclass sets the settings that `DialogueLabel`'s scene has, because its class alone is a plain `RichTextLabel` that requests no height in a container. The subclass garbles the line in `UpdateText`, which the label calls before typing the line out. The label doesn't read input. Jump skips the typing while the label types, and goes on only after the typing.

  The label's C# version indexes its parsed text as a .NET string, in UTF-16 code units, but Godot's visible characters count codepoints. Because of this mismatch, a character outside the Basic Multilingual Plane shifts the label's punctuation pauses and splits a surrogate pair in its `Spoke` signal (§3.5).

## 2. The game while dialogue plays

- [x] 2.1 Dialogue pauses the game (Neil). It is a new mode in `GameModeManager`, like phasing. The menu and the map can be opened from the dialogue mode, and closing either one goes back to it.
- [x] 2.2 Dialogue that plays without pausing, such as a rocket's "Yeehaw!" and a human's remarks, is a callout. A callout is a separate feature, for when one is needed. It waits because of the question of what would cancel a dialogue in progress (Neil).
- [x] 2.3 The Voice has no avatar, or a big question mark as a placeholder (Neil). Decision (Neil, 2026-11-06): the question mark, as a placeholder.

  Avatars are 48 by 48 pixels, chosen over 32, 24, or 16. 48 gives room for a detailed portrait, at the cost of a box taller than three lines of text.

  The player gets one too, which Neil drew, in a light border on a dark background, and is named `B-CON` in the dialogue files (Neil, 2026-11-06).

  The box finds a speaker's avatar, in a directory of PNGs, by the name the dialogue files give the speaker (Claude). So a speaker gets an avatar by having an image, with nothing to list in code (Claude).
- [~] 2.4 How the game finishes the task of a dialogue from off the tick (Claude, for Neil's review). `046 §1.4` left this to the dialogue interface.

  Built: `ITick.NewCompletion()` returns a `TickCompletion`, whose `Task` the scheduler makes. The game calls its `Finish` and `Fail` when the dialogue ends, as with .NET's `TaskCompletionSource`. Finishing it only queues what waits.

  The alternative was a loop that awaits `NextTick` until a flag is set. It needs nothing new in `Tasks`, but has to be written at every such edge.
- [~] 2.5 Requests that come while a dialogue plays (Claude, for Neil's review). The game's presenter queues them, and `GameModeManager` starts each in turn while it stays in the dialogue mode. The purpose is that two dialogues requested in one tick (such as by a `Fanout`) play one after the other, each finishing its own task.
- [~] 2.6 Dialogue requested while slowing for a phase (Claude, for Neil's review). The game pauses for the dialogue at once. When the dialogue ends, the slowdown starts again from full speed, if the phase is still being aimed. Routing runs only on played ticks, so dialogue can't be requested while phasing.

## 3. Garbled text

- [x] 3.1 The Voice's broken lines are garbled when they are shown, not as written (Claude, agreed by Neil). Each trigger, or line, says how garbled it is. The text box replaces that fraction of the glyphs, using a seed taken from the line's ID, so a line garbles the same way every time. Writers and translators write the clean line, and lose control over exactly what shows. This matters little as long as the last of the call is clear (Neil).
- [x] 3.2 The garble can be animated, to draw attention to it (Neil).

  Decision (Neil, 2026-11-06): the garble shifts. Every half second, which glyphs are garbled changes. The change comes from the line's seed and a step that counts the shifts since the line was shown. The fraction garbled stays the same.

  Shifting was chosen over these options:
  - (a) The same glyphs stay garbled, each flickering to its letter now and then. This reveals the line more slowly.
  - (b) The tofu jitters by a pixel or flickers in brightness. This hides the same letters for good.

  The reason for shifting is that it lets a patient player piece the whole line together, as the story's player pieces together the Voice's request. Also, the line still shifts the same way every time it is shown.

  The label sets its text again at each step, retaining how much of it has typed out (Claude). The garble replaces glyphs one for one, so the label's indices remain valid (Claude).
- [x] 3.3 The garbled glyph is a box, "tofu" (Claude, agreed by Neil). It comes from a fallback font of one glyph, at a codepoint in the Private Use Area, so that it looks the same whatever the locale's font. This is needed because tofu is not a codepoint but whatever a font draws for a codepoint it lacks. Godot draws its own missing glyph with the hex code inside, and may fall back to a system font first.
- [x] 3.4 Only letters and digits are garbled (Neil, 2026-11-05). Spaces remain, so lines wrap as written. Punctuation remains, so the typing still pauses where it is written. Garbling every glyph but spaces would drop the pauses wherever punctuation was garbled.
- [x] 3.5 The tofu's codepoint is U+EB00 (Claude, 2026-11-05). Fusion Pixel draws glyphs of its own in the Private Use Area, among them U+E000 to U+E24F, so a fallback at U+E000 was never reached. Supplementary Private Use Area-A, at U+F0000, which Fusion Pixel leaves empty, was tried and rejected: one codepoint there is two UTF-16 code units, which Dialogue Manager's C# label miscounts (§1.5).

  Any locale's font might have a glyph at the tofu's codepoint, so a test checks that the dialogue font has none there.
- [x] 3.6 The tofu font is a PNG imported by Godot as an image font, so that an artist can redraw it (Neil, 2026-11-05). A font built in code was rejected. Godot places an image font's glyph with the cell's middle on the baseline, whatever ascent it is given. So the box goes in the top half of a cell that is the font's line high.
- [x] 3.7 Each line says how garbled it is, with a tag, `[#garble=0.75]` (Neil, 2026-11-06). The `Dialogue` entity no longer says how garbled it is (Neil, 2026-11-06), because garbling by the entity's fraction garbled every line of the dialogue, the player's lines too.

  Options:
  - (a) Writers tag the broken lines. Dialogue Manager supports such tags and takes them out of the text, so translators don't see them.
  - (b) Garble every speaker but the player.
  - (c) Garble only the Voice.

  Both (b) and (c) single out a speaker by a name that is translated, and (b) also garbles any third speaker in the scene.

  Decision: (a), with the fraction in the tag rather than on the entity, which leaves nothing to keep in step between the map and the file.

  The first slice's `Plea1` and `Plea2` were set to 0.75 and 0.25 in LDtk, for their lines' tags once `TheCall` is written.

## 4. Fonts

- [~] 4.1 Fonts with good coverage at 320x240. Pixel fonts exist for CJK at 10 to 16 pixels, such as Ark Pixel, and Unifont covers the Basic Multilingual Plane at 16. Licences and quality are to be checked.

  Decision for Latin (Neil, 2026-11-05): Fusion Pixel, 10 pixels, proportional, under the SIL Open Font License. It was chosen over Ark Pixel, Monogram, and m5x7 because Fusion Pixel's family also covers Greek, Cyrillic, kana, Hangul, and CJK.

  Its Latin version alone, as WOFF2, is 544 KB, so it is in Git, not LFS, like the other assets the game loads. At 10 pixels, its ascent is 11 and its descent is 3, which makes a line of 14 pixels, and a capital is 5 by 7, with an advance of 6.

  Fonts for other locales are still open.
- [~] 4.2 The text box lays out lines from the font's metrics, never in fixed pixels (Claude, agreed by Neil), so that a locale's font sets its line height. How many lines a box contains in each locale is open.
- [~] 4.3 Where a locale's font comes from (Claude, 2026-11-05, for Neil's review). The font (with the tofu font as its fallback) and its size are a theme's default. A locale with a font of its own remaps that default with Godot's resource remaps. This is not yet tried with a second locale.

## 5. Dialogue files

- [x] 5.1 Dialogue files are organized by story beat, not by level (Neil, Claude), because a beat outlives the levels it spans. A beat also maps to a slice, which gives translators a file's context. Lines shared everywhere, such as the "Sleep" option, go in a common file that other files import. A long-running character may get a file of its own.
- [x] 5.2 A `Dialogue` entity in LDtk names its file and title as strings. The reader checks, when the world loads, that the file exists and contains the title. A test loads every world, which makes a wrong name a failure in CI. Enums in LDtk were not chosen, since they would have to be kept in step with the files by hand.

  Built (2026-11-06): the reader knows nothing of the dialogue backend. So the check is the world's: it happens when the world is built, through the dialogue presenter that the world is given to build the `Dialogue` runners. The alternative was the reader accepting a check of its own, as it accepts a way to read files. Neil chose the world.
- [ ] 5.3 Translation keys (§1.4).
  - Option (a): static IDs as keys, which is Dialogue Manager's default, with an English translation file made from the dialogue files so that English shows text. Editing an English line preserves its key, so translations stay attached, but nothing flags those translations as out of date.
  - Option (b): English text as keys, with the ID as context, by turning off Dialogue Manager's setting `use_static_ids_as_translation_keys`. English needs no file, and a missing translation shows English. Editing an English line changes its key, so its translations are lost until a translator's tool, such as gettext's merge, matches them up again, marked fuzzy for review.

  With either option, a test could check that every line has an ID and that every locale's file has every key.
- [x] 5.4 Fake choices are writing (Neil, 2026-11-06), as in the first slice, where the player agrees to the Voice's request whatever they answer. They are written as responses whose branches meet again. Dialogue Manager already does this. Nothing in the box is for them.
