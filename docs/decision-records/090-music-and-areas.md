# 090: Music, and areas

Status: closed. The outcomes are in [music.md](../designs/music.md), [map.md](../designs/map.md), [the high-level design](../designs/high-level-design.md#experimentation-and-failure-have-low-cost), [the interface's design doc](../designs/interface.md), and the architecture docs of WorldData, Levels, `state/` and `menus/`. The unsettled items moved to music.md's open questions.

## Context

The inciting event (2026-12-18) was Neil's first interactive music. He sliced the background track `invention13-groove` into clips, and put them in an `AudioStreamInteractive`: `Intro` advances to `Loop1` at its end, `Loop1` loops until the game switches to `Accent1`, and so on, through `Loop2`, `Accent2`, `Theme` and `End`, to `MainLoop`. The clips of the call with the Voice and the clip of the area outside, `MainLoop`, are in the one stream. The game was to switch clips at events, such as the end of the dialogue `Plea1`.

Music has two purposes: to give the world character, for navigation, mood and immersion, and to give events emotional weight. An area has music. An event can replace it, and the area's music returns when the event is over. Sometimes the event's music is a variation on the area's.

The overarching questions:

- How are the music's data and playback structured?
- What is an area, and how does it relate to levels, rooms, environments and story beats?
- How does music change between areas?
- Does the game's state need to record which transitions the music has taken?

Goals:

- Music that suits where the player is and what has happened.
- Music that is right after a death, a reload and a loaded save, with nothing special for each.
- Silence, where an area or an event wants it.

Anti-goals:

- Synchronising event music with area music at the handover between them (§1.7).
- Building the music director in this change. This change adds areas, and shows them on the file select menu's buttons.

This record supersedes `089 §1.1`, which made a save's location the name of its room (§3.7).

## 1. Music and the game's state

- [x] 1.1 Is the music a record of what has played, or derived from the game's state?

  A death rebuilds the game's state from the save (`080 §3.6`), and so do F5, switching worlds and loading a save. A record of the music's transitions, stored apart from the story, would be a second source of truth, and would drift from it. Example: the player dies after `Plea1` ends and before the next save. The story goes back, and the recorded music doesn't.

  Options:

  - (a) The game's state records the transitions that the music has taken.
  - (b) The music is a function of the game's state and of where the camera is, as the environments' blend is a function of the camera's position (`061 §3.1`).

  Decision (Neil): (b). Neil compared it to React. The target that the music settles on comes from the state. A flourish on the way, such as `Accent1`, plays only when the state changes during play, so a reload goes straight to the target.

  The state needs to record only the events that change the music afterwards, and each of those is a story event that the state should record anyway. The clips `Loop1` and `Loop2` are the same audio, so their identity stands for the story's progress. That coupling, not music in general, is what made recording transitions seem necessary.

- [x] 1.2 What plays the music?

  Decision (Neil): one `MusicDirector`, which states only destinations: a stream, and optionally a clip in it. How to reach a clip of an `AudioStreamInteractive` is authored in the stream's transitions, in the Godot editor, such as a filler clip on the way, or a transition at the next bar.

- [x] 1.3 What does the director choose from?

  Neil compared the two kinds of input to a controller's `Apply`, a transition function that is always on, and its actions, such as `Open`, which are discrete events.

  Decision (Neil):

  - **The area's cue,** like `Apply`. The director evaluates it every frame, from the active area (§4.2), the rooms' music volumes (§4.3) and, where an area's music changes for good after an event, the game's state. Such a change is C# code outside the scripts (§2.1).
  - **Event cues,** like `Open`. A script pushes a cue, and the cue lasts until the script disposes of its handle, such as when the script ends or is cancelled. Scripts unwind when the world is rebuilt (`053`), so an event's music ends with them, and nothing is saved.

  An event cue takes precedence over the area's cue. When the cue that plays changes to a clip of the same stream, the director switches clips within the stream. When it changes to another stream, the director fades between the two (§4.1).

- [x] 1.4 Where does the director live, and how long does it last?

  Decision (Neil): in an autoload, so that it lasts across changes of scene, and music can continue or fade from the title screen into play. The director receives the world and the game's state from `Play` each time a world is built. If the music it chooses then is the music that is playing, the music continues, so a death doesn't restart it.

- [x] 1.5 Can an area or an event request silence?

  Decision (Neil): yes. Silence is a cue with no stream. Example: the area where the player first meets its kin, the maintenance robots, plays no music until after the first encounter. Fading to silence is a fade between a stream and no stream, so it is still a fade between two (§4.1).

- [ ] 1.6 The first frame. A script that the world's start sets off pushes its cue on the world's first tick. If the director starts the area's music before that tick, the area's music plays for a moment before the event's. To be settled when the director is built.

- [ ] 1.7 Event music that is a variation on area music may need to hand over to a clip or a beat of the area's music on the frame that the event ends.

  Decision (Neil): not handled yet. The need is a prediction, and whether it is a need depends on what else the director can do.

## 2. Scripts and music

- [x] 2.1 Can scripts cue all the music that belongs to events?

  Neil proposed that scripts cue all event music, so that areas need no way to change music that belongs to an event. Scripts can run for a long time, have a well-defined lifetime, and don't block each other. `RunRightOffLedge` could grow to cover the call with the Voice, waiting with `While` for flags that `TheCall.dialogue` sets, and cueing music as each changes.

  Claude found two problems:

  - **A script that spans a save point can't resume.** `OnceRunner` turns its switch off at the end of its step, so the step runs again if the world is rebuilt while it runs (`047 §1.2`). But a world built at a save point starts the player there, so nothing sets off the trigger at the `PlayerStart`. After a death, the script wouldn't run at all, its cue would be lost, and its `Once` would stay armed.
  - **A script that has ended can't change an area's music for good.** Once its `Once` is off, nothing applies the change again after a reload. Example: an area's music turns tense after its robots turn hostile.

  Decision (Neil): scripts cue the music of events that have an end. A lasting change to an area's music comes from C# code outside the scripts, which the director evaluates (§1.3). The first problem is avoided by a rule for level design (§2.2).

- [x] 2.2 Can a scripted event span a save point?

  Decision (Neil): no. A scripted event that leaves the game's state half changed when the player reaches a save point is a bad idea in general, not only for music, because it can put a save into a state from which the game can't be won.

  For the same reason, scripts and routes activate save points directly only with care, and avoid it where they can. An accepted example is the `Sequence` that closes the outer door behind the player, whose last action activates a save point. Neil chose not to prescribe when activating a save point is acceptable.

- [x] 2.3 How does a script reach the director and the game's state?

  Scripts need both for cutscenes in the game. `IScriptWorld` is Core's, and Core knows nothing of music or of the game's state.

  Options:

  - (a) `IScriptWorld` has type parameters for the game's types.
  - (b) Core defines a music interface, as it already defines entities' cues.
  - (c) A script declares what it needs as constructor parameters. `ScriptLibrary`, which is the game's, receives the game's services, and supplies a parameter of a service's type. `ScriptArguments` binds entities, as now, and requests other parameters from a resolver that the game supplies.

  Decision (Neil): (c). Neil prefers type parameters in general, but they spread: `IScript.Run`, `ScriptRunner` and the world that runs scripts are all Core's. With (c), Core needs no music interface, because nothing in Core cues music. `056 §2.2` left room for kinds of argument other than entities.

- [x] 2.4 Can the call with the Voice be one script?

  Decision (Neil): yes. `RunRightOffLedge` grows to wait for flags that `TheCall.dialogue` sets, and cues music as each changes. The dialogues keep their own triggers, and each flag is like a `yield`. The script ends when the flag that `Plea3` sets changes. No save point lies between the spawn and `Plea3`, because Neil moved it for other reasons, so the script spans no save point (§2.2).

## 3. Areas

- [x] 3.1 What is an area?

  map.md defined an area as a group of rooms with the same environment.

  Decision (Neil): an area is a named place, a group of rooms. Areas and environments are independent. Two areas can share a look, such as two maintenance ways, and one area can contain a room with a look of its own. An area names where the player is, for the music, the save's location and the area's banner.

- [x] 3.2 How do areas relate to rooms and story beats?

  Decision (Neil): an area contains one or more rooms, and each room is in one area (`089 §1.1` foresaw mapping rooms to areas). Areas have no relationship with beats in the data, for the same reason as levels: a beat can cross areas, and an area can have several beats.

- [x] 3.3 How is a room's area specified?

  Decision (Neil): by an LDtk enum field on each level, `Area`, whose values match a C# enum, `Area`, in WorldData, by name. The reader rejects a missing field or an unknown name, as it does for `Environment` (`061 §2.2`). The field's default is `None`, which means that the room is in no area yet, so that a playtester who makes levels assigns no areas, and hears no music.

- [x] 3.4 Which areas does this change add?

  Decision (Neil): `Outside`, for the levels `Outside` and `OutsideToEntrance`, and `Entrance`, for `Entrance` and `MainElevators`. Every other level is in `None`.

- [x] 3.5 How does an area find its music?

  Decision (Neil): by convention, from the area's name in snake case, such as `maintenance_bay` for `MaintenanceBay`, as scenes are named in snake case. An area with no music file is silent, which also helps while composing.

- [x] 3.6 Does a save store its area, or is the area derived from the save's room?

  Options:

  - (a) The save stores the area's name.
  - (b) The file select menu derives the area from the room's name.

  Decision (Neil, as Claude suggested): (a). The play time is already a snapshot that only the menu shows. Deriving the area requires reading the levels before the file select menu is shown, which costs time at startup for a label. A renamed level or area makes an old save's location stale under either option.

- [x] 3.7 What does a file button show as the location, and does a save still store its room's name?

  `089 §1.1` made the location the name of the save's room, until areas existed. With areas, the room's name would only be shown for a save in no area, or from before areas.

  Decision (Neil): the file button shows the area's name, translated, and nothing for a save in no area. The save no longer stores the room's name, to make the save smaller. Nobody has saves worth keeping yet, and reading a save skips a property that the game no longer has, so old saves still load.

- [x] 3.8 How is an area's name shown to the player?

  An LDtk enum's value is an identifier, and the C# enum's names are in Pascal case, such as `MainElevators`, so neither is text to show.

  Decision (Claude, during implementation): the game maps each `Area` to its English name, marked with `Translatable.Mark` in the context `area`, as the kinds' names are. The name is translated where it is shown. Area names are interface text, like the interact prompts, so they are translated into Simplified Chinese.

- [x] 3.9 Area banners.

  Decision (Neil): a banner fades in at the time that an area's music starts, the first time the camera enters the area. So the rule for when an area becomes active (§4.2) is one function, documented, that both the director and banners use. The area is entered for the first time if none of its rooms was visited before, so the game's state needs nothing new.

## 4. Changing music between areas

- [x] 4.1 How does music change from one area's stream to another's?

  Options:

  - (a) One `AudioStreamInteractive` that contains every area's clips, with a transition between each pair of areas that meet.
  - (b) Two `AudioStreamPlayer`s, with timed fades between them.

  Decision (Neil): (b). Fading between two streams is a tween of two players' volumes. The director fades between at most two streams, never more.

  The environments' blend rejected timed fades (`061 §3.1` B), because they need state. Music has state anyway, in its playback position.

- [x] 4.2 When does an area become active?

  Blending two streams' music by position would play both, out of sync, while the player stands in the band between two areas.

  Decision (Neil, as Claude suggested): the active area is the area with the most weight, `Wₛ = Σ wᵢ` over its rooms, where `wᵢ` is each room's weight in the environments' blend (`061 §3.3`, `§3.4`). The active area changes only when another area's weight exceeds it by a margin, so that bouncing on an edge can't make the music flicker. Volume (§4.3) plays no part, so a silent room is still in its area.

- [x] 4.3 Can a room play its area's music quieter, or not at all?

  Neil wanted silence on some boundaries between areas, where the player hears only footsteps, hums and echoes, which telegraph that a change is coming. Rooms in `None` would do that, but the file select menu would then show a room's name.

  Decision (Neil): a level field, `MusicVolume`, from 0 to 1, with a default of 1. A boundary room in an area has 0, and the file select menu still shows its area. Neil can also imagine uses for 0.5. The volume applies to the area's music, not to cued music, because a script that cues music in a quiet room means it.

- [x] 4.4 How do a room's volume and the fade combine?

  Neil found that blending the volume apart from the streams fails. If the camera moves from a silent room of a tense area into a loud room of a peaceful one, the blended volume rises while the tense music still plays, so the tense music swells before it fades out. Neil compared it to the white rings around black pixels in a PNG whose transparent pixels are white.

  Decision (Neil, as Claude suggested): the volume is premultiplied into each stream's gain, as colour is premultiplied by alpha. Each stream's gain from position is `Pₛ = Σ wᵢ·vᵢ` over the rooms whose area plays that stream, where `vᵢ` is each room's `MusicVolume`. Each stream also has a timed envelope `eₛ`: the active area's rises to 1 over the fade's time, and the previous area's falls to 0. The stream's gain is `gₛ = eₛ·Pₛ`.

  A silent room adds nothing to its stream, however much weight it has, so the tense music never swells. Between two loud areas, the old music fades out by position as the camera crosses the band, and the new music fades in by time when the active area changes. Where `EnvironmentBlend` is 0, the old music stops at the edge, and the new music fades in.

- [~] 4.5 The margin of §4.2 and the fade's time. To be tuned by ear when the director is built.
