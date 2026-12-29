# The interface

Relevant decision records:
- [044: Dialogue](../decision-records/044-dialogue.md)
- [073: The pause menu](../decision-records/073-pause-menu.md)
- [074: The interface's text, and translating it](../decision-records/074-interface-text-and-translation.md)
- [075: The title screen](../decision-records/075-title-screen.md)
- [079: The HUD](../decision-records/079-hud.md)
- [087: Save slots, user state, and menus for an artist](../decision-records/087-save-slots-user-state-and-menus.md)
- [088: The interact prompt's button and text](../decision-records/088-interact-prompt.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)
- [094: Saving the user's state](../decision-records/094-saving-user-state.md)
- [095: Drop-down lists in low resolution](../decision-records/095-low-resolution-drop-downs.md)
- [096: Icons for keys and buttons](../decision-records/096-input-icons.md)
- [110: Showing and remapping the controls](../decision-records/110-showing-and-remapping-controls.md)
- [112: Looking with the other stick](../decision-records/112-looking-with-the-other-stick.md)

This doc covers the HUD, the interact prompt, the text of the game's interface, such as its menus, and how that text is translated. Dialogue has its own rules, in [dialogue.md](dialogue.md). How the interface is drawn into the game's viewport is in [rendering.md](rendering.md#pipeline). The menus' code is described in [`game/bodycheck/menus/`](../../game/bodycheck/menus/architecture.md).

## The HUD

The HUD shows fixed elements over the world while the game is played. It is one scene, `game/assets/hud/hud.tscn`, in which an artist lays out its elements in the editor, at 320x240. An animation in the scene decides how each element appears, moves and disappears, so the artist can change these without changing code. (`079 §1.1`, `§2.1`) The colour pass recolours its 3D elements but not its 2D ones, as [rendering.md](rendering.md#pipeline) describes.

The health bar is in the upper-left corner, and is always shown in play. It looks like a vacuum fluorescent display of the 1980s, in a chrome frame of the 1990s: slanted cyan segments behind black glass, in a bevelled grey frame with its upper-right corner cut. It has one segment per unit of the player's maximum health, so an upgrade makes it longer. A lit segment is a unit that the player has. An unlit segment, a unit that the player has lost, stays faintly visible, as on a real display. While the player is under continuous damage, such as a laser's beam, the rightmost lit segments flicker, one for each source of the damage, such as each beam, to show the units that the damage will take next (`083 §3.6`). It is drawn from images, in its own scene, where an artist lays it out in the editor. It is a placeholder, for playtesting and as a first step toward the final look, which is still open (`083 §3.5`).

The save indicator is a spinning cassette tape in the lower-right corner. It is 24x24 pixels. When the game has been saved, the cassette turns about its vertical axis once per second for two seconds. It fades in over the first quarter of a second and fades out over the last three quarters. The game saves at save points ([`Play`](../../game/bodycheck/scenes/architecture.md#saving)), and a save is written all at once, so the indicator shows that a save has happened, not that one is in progress. (`079 §2.2`)

## The interact prompt

The interact prompt shows over a trigger that the player can fire by interacting, the trigger that pressing interact would fire ([dialogue.md](dialogue.md#talking-to-things)). It shows the icon of the input that interacts and the trigger's prompt, such as "Talk", in white with a black outline of one pixel. Its text is the interface's, Fusion Pixel at 12 pixels. (`088 §2.4`) An artist lays it out in its scene, `game/assets/prompts/interact_prompt.tscn`. Its code is described in [`game/bodycheck/overlays/`](../../game/bodycheck/overlays/architecture.md#interact-prompt).

Each trigger names its prompt with its field `Prompt`, a value of the LDtk enum `Prompt`, such as `Interact` or `Talk`. The field's default is `Interact`, and only a trigger fired by interacting shows it. (`088 §2.2`, `§2.3`) To add a prompt, add a value to the enum in LDtk. A value is an identifier, so it has an underscore wherever the text has a space: `Insert_battery` shows as "Insert battery". The text is translated in the context `interact prompt`.

The icon is that of the input bound to interact, for the keyboard or the gamepad, whichever the player used last. By default, it is Space or the gamepad's top face button. (`110 §3.1`) A gamepad that the game doesn't recognise has an Xbox controller's icons. (`110 §2.4`)

## Remapping the controls

The player can remap the controls in the Controls tab of the options screen. (`110 §4`) Each action has one key and one gamepad button or trigger, and the tab shows the icon of each. The player presses one, and then presses the new input. Escape or a gamepad's Start cancels.

- **The actions** are the four directions, jump, phase, spawn, cross, interact and the map. The inputs that open the menu can't be remapped, so the player can always reach the options. (`110 §4.7`)
- **On a gamepad,** the player moves with the left or the right stick, as they choose, and looks up and down with the other. (`110 §4.1`, `112 §1.1`) The four directions also have a button each, which is the D-pad's by default. A left-handed player can therefore put the abilities on the D-pad, and still move with the stick. (`110 §4.11`)
- **The list's order** is roughly how likely a player is to change each action: the abilities in the order in which the player gets them, then interact, the directions, the stick and the map. (`110 §4.14`)
- **Each device has its own button that restores its defaults,** under its column. The gamepad's also restores the stick. (`110 §4.13`)
- **Bindings are unique.** If the player chooses an input that another action has, the two actions swap inputs. (`110 §4.4`)
- **Only an input that has an icon can be chosen,** so every prompt has one to show. The keys for debugging can't be chosen either. (`110 §4.5`, `§4.8`)
- **The menus and the dialogue have bindings of their own,** which remapping doesn't change. (`110 §4.2`) Space and Enter accept, and the arrow keys, the D-pad and both sticks move the selection. (`110 §3.7`, `§3.8`)

The bindings are saved with the other settings, in the [user's state](../../game/bodycheck/state/architecture.md#user-state).

## Icons of keys and buttons

The icons of keys and buttons are in one table, `game/assets/prompts/input_icons.tres`, which an artist edits in Godot's inspector. The table maps each key, and each button and stick direction of an Xbox, Switch or PlayStation controller or a Steam Deck, to a texture, so a different icon, or an artist's own, needs no code. (`096 §1.1`) The table's type is described in [`game/bodycheck/input/`](../../game/bodycheck/input/architecture.md#icons).

The icons are Kenney's pixel-art input prompts, in `game/assets/prompts/`. There is a coloured pack and a 1-bit pack, and the table uses the coloured one. (`088 §1.1`) Each pack is a tilemap, and an icon is an `AtlasTexture` cut from it. The packs have the same layout.

Most icons are 16x16 pixels. Keys with long names, such as Shift, are up to 32 pixels wide. All of them are 16 pixels high, so they fit in a line of text. (`096 §2.1`)

Kenney's icon of Enter is two lines high. The table uses one of our own instead, from `tilemap_alternates_packed.png`, beside the coloured pack's tilemap. That tilemap is for our own versions of the pack's icons. (`096 §2.1`)

Kenney draws each symbol of a PlayStation controller's face buttons as two halves in two tiles, one to be drawn over the other. `playstation_face_buttons.png` contains the coloured pack's four symbols put together. (`096 §2.2`)

## Text

The interface's text is Fusion Pixel at 12 pixels, proportional, in every language. (`074 §1.2`)

- **Few words.** The game has few options, for simplicity, and doesn't communicate with the player in paragraphs. Text at 12 pixels in a 320x240 viewport is large, which makes new text and new options difficult to add. That difficulty is intended.
- **One size for every language.** The CJK versions of the font look acceptable at 10 pixels, but are much more readable at 12. One size for every language means that one layout works for all of them.
- **Dialogue is the exception,** at 10 pixels, because dense prose in 12-pixel Latin script would look too sparse. It is meant to be the only exception.

The title on the title screen is text only as a placeholder, in `game/assets/title/title_box.tscn`, which the main menu's main page contains. It is the font Bold Type, at 50 pixels, with an outline and a shadow, until a pixel artist draws a title image for each language. (`075 §2.1`)

At 12 pixels, a line of text is 16 pixels high.

## No tooltips

The interface uses no tooltips. (`074 §1.1`, `095 §2.1`) A tooltip appears only when the player hovers over a control with a mouse, so the game can't rely on it to tell the player anything.

What a tooltip would explain is part of the control's own text instead. For example, the fullscreen toggle's label reads "Fullscreen (disabled by editor)" while the game runs in the editor.

## Pop-ups

Godot opens a drop-down's list in a window of its own. `GameView` embeds such windows in the game's viewport, so a list is drawn at the game's resolution and scaled up with the other controls. (`095 §1.1`)

Godot doesn't close a list in the game's viewport when the player clicks outside it, so each drop-down is a `DropDown`, which hides its list when the list loses the focus. (`095 §1.2`)

## Languages

The player chooses a language with the Language option in the options screen. Its first entry follows the operating system's language, and names the language that the game then uses, such as "System (English)". (`087 §2.7`) Then it lists English, which is the language of the game's text, and each language that has a translation. It lists each language by its own name, such as 简体中文, so that a player who can't read the current language can still find theirs. (`074 §2.3`) The choice is saved with the other settings, in the [user's state](../../game/bodycheck/state/architecture.md#user-state). The game saves a language only once the player chooses one, and choosing the first entry removes it again. (`087 §2.6`)

At startup, Godot picks the locale from the operating system's language, and the saved language, if there is one, replaces it. A language without a translation shows English.

The languages are:

| Language | Locale | Translation | Font version |
| --- | --- | --- | --- |
| English | `en` | none, since the game's text is English | Latin |
| Simplified Chinese | `zh_Hans` | `game/assets/translations/zh_Hans.po` | `zh_hans` |
| Spanish | `es` | `game/assets/translations/es.po` | Latin |

The Spanish translation translates only the title, *Núcleo Botota*, and the main menu's buttons. The title tests the title font with another language written in Latin script. (`075 §2.2`)

## Translations

The interface's translations are gettext PO files in `game/assets/translations/`, one for each locale, and the project's settings list them. A message's ID is its English text. (`074 §2.1`) Godot's controls translate their text by default, using the text as the key, so a scene contains the English text and English needs no file. The same is true of text that code sets on a control, such as the fullscreen toggle's label.

Godot's POT generation extracts the text of the menus' scenes, as it does the dialogue files. It doesn't read C# or the levels, so text that code sets, and text from the levels, such as the interact prompts, is added to the PO files by hand, with a reference to its source file.

The developer menu isn't translated, because players aren't meant to see it. Its scene and the pause menu's Developer button turn off automatic translation.

The names of areas, which the file select menu shows, are marked in `AreaNames` and translated in the context `area` (`090 §3.8`).

A translation must translate `English`, in the context `language name`, into the name of its own language. The Language option lists the language by that name.

A comment that starts with `TRANSLATORS:` tells a translator what a message is for, where its English text is ambiguous, as with the names of the game's actions.

## Fonts for each language

Each language has a version of Fusion Pixel that draws its characters in its own forms. All the versions cover the same characters. They differ in the shapes of the characters that languages share, such as the Han characters and the full-width punctuation. (`074 §2.2`)

The themes name the Latin version. The project's settings remap a font file to another version for each locale that needs one, with Godot's resource remaps. For example, they remap both the 10-pixel and the 12-pixel Latin versions to the `zh_hans` versions for `zh_Hans`. Setting the locale reloads the loaded fonts from their remaps, in place, so the interface changes font as soon as the player chooses a language. Remapping the font files, not the themes, leaves the themes unchanged, so their other settings, such as the dialogue theme's tofu fallback, apply in every language.

The reload frees each font's old handles in Godot's text server. A `Label` whose text is empty isn't reshaped when the locale changes, because its text doesn't change. So the label still refers to the freed handles, and the next layout pass that measures it reports four errors, such as `Parameter "fd" is null` in `_font_get_ascent`. So a scene has no empty labels. An empty cell of a grid, for example, is a plain `Control`.

Every version is imported without antialiasing, hinting, subpixel positioning or system fallback, like the dialogue's font. (`074 §2.4`) Without system fallback, a character that the font lacks draws nothing, so a test checks that each locale's menu font has every character of that locale's translations.

The title's font, Bold Type, is imported the same way. It has the characters of ISO 8859-1, which cover most Western European languages, but not `¡`, `¿` or the hyphen. No test checks it, because it is a placeholder, and it is likely to be used only to make images, such as the title image. (`075 §2.2`)

To add a language:

1. Add its PO file to `game/assets/translations/`, and add the file to the project's translations.
2. If Fusion Pixel has a version for the language, add a remap from each size's Latin version to it.

## Open questions

- How the title images suggest 1980s propaganda in each language is undecided, and is the artist's to decide. In English, bold angles and shades of orange suggest Soviet posters. (`075 §2.1`)
- A native speaker should check the Simplified Chinese translation, especially the names of the game's actions, such as Phase (相移) and Spawn (生成方块). (`074 §3.1`)
- How the levels' text, the interact prompts and the names given in LDtk, reaches the translation template is undecided. (`088 §4.1`)
- Which icon a prompt for moving shows on a controller, such as "Move" in a tutorial, is undecided. It needs a stick as a whole, or its left and right directions together, and the table has only one icon for each direction. (`110 §2.5`)
- A port to a console would need to start with its controller's icons, not the keyboard's, and to set the controller's family without relying on its name. (`110 §2.7`)
- Whether the game's icons are the coloured ones or the 1-bit ones is undecided. (`088 §4.3`)
- If a release disables the keys for debugging, the player could be allowed to bind them. (`110 §4.8`)
- A native speaker should check the Simplified Chinese prompts, 互动 for "Interact", 交谈 for "Talk", 继续 for "Next" and 选择 for "Choose", and the text of the controls tab. (`088 §2.5`)
- Which version of the font Traditional Chinese, Japanese and Korean get is undecided. Each has a version of Fusion Pixel, but no translation yet. (`074 §3.2`)
