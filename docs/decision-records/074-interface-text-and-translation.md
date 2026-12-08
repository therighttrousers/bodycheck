# 074: The interface's text, and translating it

Status: closed. The outcomes are in [the interface's design doc](../designs/interface.md), [the menus' doc](../../game/bodycheck/menus/architecture.md) and [dialogue.md](../designs/dialogue.md). The unsettled items moved to the interface's open questions.

## Context

The inciting event (2026-12-07) was Neil's work on the pause menu, after record 073. He downloaded the full sets of Fusion Pixel's 10-pixel and 12-pixel fonts, in every language version, and changed the menus to 12 pixels. He replaced a tooltip on the fullscreen toggle with a change to its label, and stubbed out a Language option. He then asked for the pause menu to be translated into Simplified Chinese in the same PR, which needs the game's first translation of its interface.

Goals:

- Record why the interface uses 12 pixels and no tooltips.
- Translate the menus into Simplified Chinese, and let the player choose the language in the options.
- Make adding another language mostly a matter of adding files.

Anti-goals:

- Translating dialogue, which has questions of its own (`044 §5.3`).
- Saving the chosen language, since no setting is saved yet (`073 §1.4`).

## 1. The interface's text

- [x] 1.1 Are tooltips used?

  Decision (Neil): no, for two reasons. Godot draws a tooltip in a window of its own, outside the game's viewport. So a tooltip is the size of the controls but drawn at the window's resolution, which makes it look blurry, and with a pixel font it looks awful. A tooltip also appears only when the player hovers over a control with a mouse, so the game can't rely on it to tell the player anything.

  The fullscreen toggle, which can't work while the game runs in the editor, states this in its label instead.

- [x] 1.2 What size is the interface's text?

  Options: Fusion Pixel at 10 pixels, as in dialogue (`044 §4.1`), or at 12 pixels.

  Decision (Neil): 12 pixels, for all of the interface except dialogue, for two reasons. Larger text makes it difficult to add new text and new options. That is intended, because the game is to have few options, for simplicity, and isn't to communicate with the player in paragraphs. Also, the CJK versions of the font look acceptable at 10 pixels, but are much more readable at 12. Making every language's interface 12 pixels is easier than making layouts that work well at both sizes.

  Dialogue is the exception, and it is to be the only one, because dense prose in 12-pixel Latin script would look too sparse.

## 2. Translating the interface

- [x] 2.1 What format are the interface's translations, and what are their keys?

  Options:

  - (a) Gettext PO files, with the English text as each message's ID.
  - (b) A CSV file, with a key such as `MENU_RESUME` for each message, and a column for each language, English included.

  Decision (Claude, during implementation): (a). Godot's controls translate their text by default, using the text itself as the key, so the scenes contain the English text and English needs no file. PO files are the format of translators' tools, and Godot's POT generation, which already extracts the dialogue files, extracts the menus' scenes too. Godot loads a PO file directly, so it adds no import file and nothing generated.

  This doesn't settle dialogue's keys, which are a different question because Dialogue Manager gives each line an ID (`044 §5.3`).

- [x] 2.2 How does each language get its font?

  Fusion Pixel has a version for each of Latin, Simplified Chinese, Traditional Chinese (in three regional forms), Japanese and Korean. All the versions cover the same characters. They differ in the shapes of the characters that the languages share, such as the Han characters and the full-width punctuation.

  Options:

  - (a) Godot's resource remaps on the theme, as `044 §4.3` leaned towards.
  - (b) Godot's resource remaps on the font files.
  - (c) Code that sets the themes' fonts when the locale changes.

  Decision (Claude, during implementation): (b). The project's settings remap each size's Latin version to the Simplified Chinese version for the locale `zh_Hans`. Setting the locale reloads every remapped resource that is loaded, in place, so the menus change font while they are shown. This was tried, and works. Remapping the font files leaves the themes unchanged, so the dialogue theme's tofu fallback (`044 §3.3`) needs no copy for each locale. (c) would store the same mapping in code rather than in the project's settings.

- [x] 2.3 Where does the list of languages come from, and how is each named?

  Decision (Claude, during implementation): the Language option lists English, and the locale of each translation in the project's settings. It lists each language by its own name, because a player who can't read the current language must still find theirs. The name comes from the translation itself, as its translation of `English` in the context `language name`. Adding a language therefore needs no code: a PO file, and a font remap if the language needs another version of the font.

- [x] 2.4 How are the fonts imported?

  Decision (Claude, during implementation): every version of Fusion Pixel is imported as the 10-pixel Latin version already was (`044 §4.1`): without antialiasing, hinting, subpixel positioning or system fallback. The new files had Godot's default settings. Without system fallback, a missing glyph draws nothing instead of a glyph from another font, so a test checks that each locale's menu font has every character of its translations.

## 3. Left open

- [ ] 3.1 Who checks the translations? Claude wrote the Simplified Chinese one. A native speaker should check it, especially the names of the game's own actions, such as Phase (相移) and Spawn (生成方块).
- [ ] 3.2 Which version of the font do Traditional Chinese, Japanese and Korean get? Each has a version of Fusion Pixel, but no translation yet.
