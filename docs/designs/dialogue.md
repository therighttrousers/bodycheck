# Dialogue

Relevant decision records:
- [043: Triggers, actions and scripts](../decision-records/043-triggers-and-scripts.md)
- [044: Dialogue](../decision-records/044-dialogue.md)
- [050: The cutscene mode](../decision-records/050-cutscene-mode.md)
- [051: The scripted run at the spawn](../decision-records/051-scripted-run-at-the-spawn.md)
- [052: The talking door](../decision-records/052-talking-door.md)
- [063: World state, and talking to entities](../decision-records/063-world-state-and-talking-to-entities.md)
- [065: Persisted game state](../decision-records/065-persisted-game-state.md)
- [074: The interface's text, and translating it](../decision-records/074-interface-text-and-translation.md)
- [081: Faces on doors](../decision-records/081-door-faces.md)
- [088: The interact prompt's button and text](../decision-records/088-interact-prompt.md)
- [099: The first repair](../decision-records/099-first-repair.md)
- [106: Dialogue loops, and responses beside the line](../decision-records/106-dialogue-loops.md)
- [107: Remembering chosen responses](../decision-records/107-chosen-responses.md)
- [110: Showing and remapping the controls](../decision-records/110-showing-and-remapping-controls.md)
- [108: Entities that take part in a cutscene](../decision-records/108-cutscene-participants.md)

This doc covers how dialogue is written, shown and translated. What the characters say is covered in [story.md](story.md#dialogue). How the code is organized is covered in [`game/bodycheck/dialogue/`](../../game/bodycheck/dialogue/architecture.md).

## The backend

Dialogue is written as Dialogue Manager files in `game/assets/dialogue/`. Lines are fetched one at a time through Dialogue Manager's C# API. The presentation is our own, and none of Dialogue Manager's balloons are used. (`044 §1.3`, `§1.4`)

Files are organized by story beat, not by level. Dialogue file names should be the same as game state beat names, such as `TheCall`. Lines shared everywhere go in a common file that other files import, such as the line "Sleep". (`044 §5.1`)

Additional ways to organize dialogue might make sense in the future. For example, if some entity kinds have the same short dialogue everywhere in the game world and throughout the story, all of their dialogue could go in `grunts.dialogue`.

A level presents dialogue with a `Dialogue` control entity. (`044 §5.2`) The `Dialogue` names a file and a title in that file, both as strings. The file is named without its directory or extension. Each time the `Dialogue` is asked, it presents that title, after any dialogue that is already waiting. It finishes when the dialogue ends.

When a world is built, it checks that each of its dialogues' files exists and contains the title. The world fails to build if the check fails, and a test builds every world. The reason: a wrong name then fails in CI and not during play. (`044 §5.2`)

A `Dialogue` has `Entities`, the entities it is about. Each of those entities has a body, as a `Script`'s entities do. (`063 §3.1`)

While the `Dialogue` is presented, the dialogue file can see the following through Dialogue Manager's extra game state:

- **`Entities`**: the entities, in order. (`063 §1.5`, `§3.2`)
- **`Speaker`**: the first of them. (`063 §1.5`, `§3.2`)
- **`GetEntityNamed(name)`**: any entity's state, by the name its level gives it, untranslated, in any world entered so far. A control entity counts too, so `GetEntityNamed("Bridge trigger").IsOn` says whether that trigger is on. (`065 §1.8`)
- **`Act(entity, action)`**: asks an entity to perform an action. A control entity counts too, so `Act(GetEntityNamed("Bridge trigger"), "TurnOn")` turns that trigger on. (`063 §3.3`)
- **The game's state**, which includes **`Player`**, whose `Name` is `B-CON`, and **`Voice`**. Examples: `{{Player.Name}}: I'm here to help.` and `{{Voice.Name}}: Please.` (`063 §3.2`, `§3.6`)
- **`IsResponseChosen(file, title, response)`**: whether the player has chosen a response in any dialogue, given its text as the dialogue file has it, or its static ID if it has one. For example, `if IsResponseChosen("TheCall", "DoorRefusal", "Why did you close?")` says whether the player has asked the door that. Nothing checks these names, so if you edit a response, search the dialogue files for its old text.

Each entity in `Entities` and `Speaker` is that entity's state, as the game's state contains it. That state has a `Name`, such as `Gate`. If the level gives the entity no name, `Name` is the kind's name, such as `Door`. It has a `KindName`, such as `Door`, and the kind's own state. For example, a door's `LastAction` is `"Open"` or `"Close"`, or `"None"` if nothing has asked the door to open or close since the game started, and its `IsOn` states whether it is on. (`063 §1.5`, `§3.2`)

A line can be spoken by an entity by name, such as `{{Speaker.Name}}: Hello.` A line can also branch on the entity's state, such as `if Speaker.LastAction == "None"` (`063 §1.5`, `§3.2`)

A door that is off doesn't speak, but the game doesn't enforce that. A door's dialogue is set off by a trigger, and the trigger may be on and in reach while the door is off. There are two ways to prevent that. If a route turns the door on, the same route also turns on the dialogue's trigger, which starts off. If the door turns on when the player comes within `DoorAutoTurnOnDistance` of it, and the trigger extends beyond that distance, the dialogue guards itself with `if Speaker.IsOn`. (`081 §3.1`, `099 §3.1`)

The dialogue names the action to `Act` by the name of a `TriggerAction`. For example: `$> Act(Speaker, "Open")`. `$>` waits until the action has finished, so in the example the next line comes once the door is open. `$>>` does not wait. (`063 §3.3`) Use `$>>` for an action that shows another dialogue, because that dialogue waits for this one to end.

Dialogue Manager runs mutations off the world's tick, so an action starts on the tick after it is asked for, because every action runs on the tick. The dialogue fails if the action name isn't an action, or if the entity isn't in the world or responds to no actions. If the action itself fails, the failure is reported and the dialogue continues. (`063 §3.3`)

## Writing dialogue

These guidelines are about how a dialogue works. What the characters say is covered in [story.md](story.md#dialogue). (`106 §1`)

Loops:

- **Loop when the responses are questions**, so that the player can choose more than one. Don't loop when the responses are a decision, such as "Let's do it." and "Let's wait.", or a [fake choice](#the-text-box).
- **Give every loop a response that clearly leaves**, and put it last. It leads to `END`, and is tagged `[#untracked]`. Most loops should use the same text for it, "Never mind."
- **A response that results in an important action leads to `END`**, such as one that opens a door.
- **Don't repeat a greeting in a loop.** Put the greeting before the loop's title.

Responses:

- **The meaning of a response should be clear from what is visible on the screen when the player chooses it.** That includes nearby entities, the greeting, and every reply that loops back to the response. For example, a response can mention a door that the player is standing next to, even if no line mentions it.
- **Avoid having more than three responses**, including the one that leaves. A list of responses that is much taller than the line looks awkward.
- **Try to avoid a response that wraps.** About 15 characters of English fit on one line.
- **Reuse the text of an existing response that means the same thing.** For example, use "Where am I?" everywhere, not "What is this place?" in some places. Search the dialogue files before you write a new response.
- **Tag a response with `[#untracked]` if the player may have a reason to choose it again**, so that it is never dimmed. Examples are a response that leaves, a question whose answer changes each time, and a decision that is offered again, such as "Let's wait."

Lines:

- **Try to keep a line short if it has responses**, since the responses make it narrower. The box grows upward to fit a line of more than three rows of text. A long reply can be split into several lines, of which only the last has the responses.
- **Put a mutation before the last line of a reply, not after it.** Dialogue Manager gives responses only to the line directly before them. With a mutation in between, the responses belong to an empty line.
- **Don't change the game's state in a line's text**, as `[do ...]` does. A line's text is translated, and a translation that lacks the mutation would break the game. To vary a line by a state that the reply also sets, use `if` and `else`, and set the state in a branch:

```
- Can you open?
    if Story.FirstRepair.DoorRefusedToOpen
        {{Speaker.Name}}: NO.
    else
        $> Story.FirstRepair.DoorRefusedToOpen = true
        {{Speaker.Name}}: ... NO.
```

At least one response to a line must be allowed. Otherwise the dialogue fails, because the player could never go on.

## Talking to things

The player talks to something by pressing interact in a trigger that is fired by interacting. The player must be standing on the ground, while playing (`GameMode.Playing`). The trigger runs a `Dialogue`. (`052 §2.4`) Interact has an input of its own, Space or the top face button of a gamepad, so that an attempt to move can't start a dialogue. (`110 §1.2`, `§1.3`) While the player could fire such a trigger, the interact prompt shows over the top of the trigger's box: the icon of the input that interacts, and the trigger's `Prompt`, such as "Talk". (`052 §3.1`, `088 §2.2`) [interface.md](interface.md#the-interact-prompt) describes the prompt.

A trigger can move with an entity, through the trigger's `MovesWith`. The trigger's box in LDtk is where the trigger is while the entity is at its starting place, so the box's size, and its position relative to the entity, are drawn in the editor. An entity can have several such triggers, such as one for talking to it and one for coming near it. (`063 §2.1`)

A door that hides in the ceiling carries a trigger that moves with it out of reach, so such a door talks only while closed. A door that should talk once open has a trigger that stays in place. (`063 §2.6`)

Where several triggers could be fired, the player fires only one. The order of preference is: a trigger that moves with an entity before one that doesn't; then the nearest entity first, measured box to box; otherwise the first in the order of the world's controls. The interact prompt over the trigger shows which one is chosen. (`063 §2.3`)

Routes turn the trigger on and off, according to whether there is something to say. The door of `Vestibule` starts off, so its talk trigger is off at the start. The `Sequence` that shuts that door ends by turning the trigger on, so the door says nothing while it is open. (`052 §1.3`)

The speaker is a name in the dialogue file, such as `Door`, and the speaker has an avatar if one exists under that name. (`052 §2.5`)

Lines that vary from one time to the next use Dialogue Manager's random lines. From a group of lines starting with `%`, one is chosen each time the title is presented.

## The game while dialogue plays

Dialogue plays in a cutscene, which is a mode of its own. A cutscene doesn't pause the game. The world keeps running, so the camera, animations and shaders continue. The player's controller gets no input except a script's, so the player lands, comes to rest and stands, unless a script drives the player. (`051 §3.3`) The world continues independently of the player's story, so a dialogue should be placed where nothing in the world can harm the player.

The entities that a `Dialogue` is about take part in its cutscene, and each kind of entity decides what it does then. A robot stands still, faces the player and doesn't attack, and afterwards goes on the way it was going. (`108 §1.1`, `§1.2`) Only the entities that the `Dialogue` lists take part, so give a robot's dialogue the robot. Other robots go on patrolling, and can bump into the player. (`108 §1.3`)

Sound isn't muffled, because music could then cue a dialogue. The menu and the map can be opened from a cutscene. (`044 §2.1`, `050 §1.2`, `§1.3`, `§3.3`) A dialogue is presented immediately, so the player may land while under the box. (`050 §1.4`)

Dialogue that plays without a cutscene, a "callout", is a separate feature, for when one is needed. (`044 §2.2`)

## The text box

The box is along the bottom of the game's viewport, which is 320x240, and is above the colour pass. It shows the speaker's avatar, the speaker, the line, and the line's responses. The responses are in a panel of their own, to the right of the line, so that they don't push the line upward. (`106 §2.1`) An artist lays it out in its scene, `game/assets/dialogue/dialogue_box.tscn`, and sets the look of a response in `response.tscn`, beside it.

Avatars are 48 by 48 pixels. An avatar sits in a faint border on a dark background, beside the line and below the speaker's name, which is above the panel. Each avatar is a PNG in `game/assets/avatars/`, named for the speaker's kind, untranslated: for example `Voice.png`, `B-CON.png`, or `Door.png` for a door named `Gate`. Every background prop has the same kind, so `BackgroundProp.png`, which shows a console, is the avatar of them all (#382). The box finds the speaker's state by the speaker's name, as the line gives it. (`063 §3.4`, `§3.6`) A speaker without an avatar has none shown, and the line uses its space. The Voice's avatar is a big question mark, which is a placeholder. (`044 §2.3`)

Each line types out, pausing at punctuation. Typing uses Dialogue Manager's `DialogueLabel`, which handles the line's inline tags, such as waits and speed changes, and runs the line's inline mutations as it reaches them. The input that advances is Space or Enter, or the gamepad's button that accepts. (`110 §3.7`) While the line types, it skips the typing and runs the remaining inline mutations. Once the line has typed out, it advances. The responses show a quarter of a second after the line has typed out, and the player can then choose one. The delay stops a press that was meant to skip the typing from choosing a response. (`044 §1.5`, `106 §2.2`) The space for the responses is reserved while the line types out, so that the line doesn't wrap again when they show.

A prompt in the lower-right corner of the screen, below the box, shows the icon of the input that advances, for the device that the player used last. It shows only while that input goes on: "Next" beside the icon once a line has typed out, and "Choose" once the responses show. (`110 §3.2`, `§3.6`) The box is raised to leave space for it. No prompt says that the input also skips the typing.

The selected response, which is the one that the player would choose now, is underlined. A response that isn't allowed is nearly transparent, and moving through the responses skips it. (`106 §2.3`)

A response that the player has chosen before is dimmed, but can be chosen again. (`106 §4.1`) The first response that hasn't been chosen before starts out selected, so a player who only presses the input that advances asks each question once and then leaves. (`106 §4.4`) The exception is an untracked question, which stays selected until the player moves on.

The game's state records which responses have been chosen, and saves them. (`106 §4.2`) A response is identified by its dialogue's file and title, and by its translation key, which is its text in the dialogue file unless it has a static ID. So:

- Speakers that share a dialogue share what has been chosen, such as two lampflies with the same title.
- Responses with the same text in one dialogue count as one response.
- A response whose text is edited counts as new. The player's language, and the outcome of an `[if ...]` in the text, make no difference.

A response tagged `[#untracked]` isn't recorded. (`106 §4.3`, `107 §1.1`) An `untracked` tag with a value, or a second one on the same response, fails the dialogue when the response is shown.

The font is Fusion Pixel at 10 pixels, proportional, Latin version. It is imported without antialiasing, hinting, subpixel positioning or system fallback. The Fusion Pixel family covers Latin, Greek, Cyrillic, kana, Hangul and CJK. (`044 §4.1`) The font's licence is the SIL Open Font License, and the licence file is beside the font in `game/assets/fonts/fusion_pixel/`.

Fake choices are done in writing, not code: they are responses whose branches meet again, as in the debug dialogue. (`044 §5.4`)

The font and its size are the default of a theme, `game/assets/dialogue/dialogue_theme.tres`, which also contains the styles of the panel, the avatar's border and the speaker's name. Every line's height comes from the font, never from fixed pixel values, so that a locale's font sets the line height. (`044 §4.2`) A locale with its own version of the font remaps the font file, not the theme, so the theme's tofu fallback applies in every locale. (`074 §2.2`) How languages get their fonts is in [interface.md](interface.md#fonts-for-each-language).

## The garble

The Voice's broken lines are garbled when shown, not in the written text. Writers and translators write the clean line. (`044 §3.1`) A line is garbled only if it says so, with a tag in the dialogue file. The tag gives the fraction of the line's letters and digits that are replaced, rounded to the nearest glyph. For example: `Voice: ...can you hear me? [#garble=0.75]` So the player's lines, and any unmarked line, are never garbled. The trigger that presents a dialogue says nothing about garbling. (`044 §3.7`)

Dialogue Manager removes tags from the line's text, so translators don't see them. A `garble` tag whose value isn't a number from 0 to 1 fails the dialogue when the line is shown. A second `garble` tag on a line does the same. (`044 §3.7`)

Spaces and punctuation are never garbled, so that lines wrap and pause as written. (`044 §3.4`)

Which glyphs are replaced is decided by a seed from the line's ID, and a step. The line's ID is its static ID, which is its translation key, or Dialogue Manager's own ID if the line has no static ID. A line garbles the same way every time. A more heavily garbled line garbles the same glyphs as a less garbled one, plus more.

The garble shifts, to draw attention to it. Every half second that the line is shown, the step goes up. Each new step garbles other glyphs, but the same number of them, so a patient player can piece together the whole line. The line shifts the same way each time it is shown. (`044 §3.2`)

A garbled glyph is shown as a solid box, a tofu glyph. There is a tofu for each width from 1 to 12 pixels, and each garbled glyph is replaced by the tofu of its own width, so that garbling a line never changes where it wraps. No letter or digit in Fusion Pixel at 10 pixels is wider than 12. (`106 §3.1`) The tofu are in the Private Use Area, where the tofu of width *w* is at U+EB00 + *w*. They come from a fallback font that has only those glyphs, so that they look the same whatever the locale's font is. (`044 §3.3`) The locale's font must have no glyphs at those code points, and a test checks this. Fusion Pixel's own glyphs in the Private Use Area go up to U+E24F, which is below U+EB00. The code points are in the Basic Multilingual Plane, because Dialogue Manager's C# label counts its text in UTF-16 code units. (`044 §3.5`)

The tofu font is a PNG, `game/assets/fonts/tofu/tofu.png`, which Godot imports as an image font, so it can be redrawn in any pixel editor. (`044 §3.6`) The image is a row of 12 cells, one for each width in order, each 12 pixels wide and 14 tall. 14 pixels is the font's line height. Godot places an image font's glyph with the middle of the cell on the baseline, so each box is drawn in the top half of its cell. A box is 7 pixels tall, like a capital letter, and at the left of its cell. It is one pixel narrower than its tofu's width, which leaves a gap before the next letter. The font's import settings give each glyph's advance, as the number of pixels to add to the cell's width.

## Translation

Dialogue Manager extracts each line for translation, with its placeholders in it, and translates the line when the line is fetched. (`044 §5.3`)

Names are handled by the game, not by Dialogue Manager. Every speaker is a character in the game's state. Each character has a `Name`, which is translated when read, and a `KindName`, which is untranslated and which its avatar is named for. A speaker is either an entity or a character without a body, such as the Voice. A dialogue file names every speaker through its state, never as literal text, for example `{{Voice.Name}}:`. For that reason, Dialogue Manager's extraction of character names is turned off. `B-CON` is translated too, because in English it sounds like "beacon". (`063 §3.6`)

An entity's name is given in its level, in LDtk. That name is translated as a whole, in the context `entity name`. An entity with no name of its own is known by its kind's name, translated in the context `kind`. Writing a name as the kind plus the start of the entity's `iid`, such as `Door a6d1`, is a convention, not a rule. (`065 §1.5`) A string's context distinguishes the same English word used in different roles.

Writers put a name where it doesn't inflect, for example as the speaker, as a subject, or as an address. The reason: a filled-in name can't change its case or gender. Translators rephrase whole lines around the name.

Text in C# is marked where it is written. It is either marked with `Translatable.Mark`, which returns it untranslated, as gettext's `N_()` does, or translated at that spot with `Translatable.Translate`. A comment starting `TRANSLATORS:` tells a translator what they need to know. Godot's POT generation doesn't read C#.

## Open questions

- What ends a dialogue early, such as the player moving too far or taking damage, and which cutscenes can be ended early (#408).
- The way of choosing among interact triggers is a starter idea that may be improved. (`063 §2.3`)
- The interact prompt shows while an interact trigger's step is running outside a cutscene, although a press then starts nothing. (`052 §3.3`)
- No interact trigger yet runs a step that isn't a cutscene. (`052 §3.3`)
- The Voice's real avatar, if it gets one.
- Whether dialogue in CJK languages is readable at 10 pixels. Fusion Pixel's CJK versions look acceptable at 10 pixels, but are much more readable at 12. (`074 §1.2`)
- How many lines a box holds in each locale.
- Whether translated responses fit on one line.
- Whether a dialogue can depend on whether another dialogue has been shown, for example so that one lampfly mentions another only if the player has met it. For now, it can depend on a response that the player chose there.
- Translation keys: either static IDs as keys, with an English translation file, or the English text as keys. (`044 §5.3`)
- Parts of translating names are not built. (`063 §3.6`)
  - A translation parser plugin that finds marked strings in C# files.
  - Getting LDtk's names into the POT isn't built, though LDtk now has some.
- Whether the game, rather than each dialogue, keeps a door that is off from speaking. It is to be decided when being off means more than hiding the face. The options:
  - The dialogue's `Show` finishes at once while its speaker is off, as a trigger that is off isn't set off. A `Once` that leads to the dialogue would be used up with nothing said.
  - The dialogue waits until its speaker is on, as opening is to wait. It must wait before it requests the cutscene, or the player would be held out of range for ever.
  - Building the world fails when a dialogue's trigger isn't entirely within `DoorAutoTurnOnDistance` of its speaker. That ties checking the levels to a feature that can change while the game runs.
- Tags are checked only when their line or response is shown, and a misspelled tag is ignored. A test could check the tags of every dialogue file, as a test could also check translation keys.
