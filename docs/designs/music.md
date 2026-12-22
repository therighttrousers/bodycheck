# Music

Relevant decision records:
- [021: Sound](../decision-records/021-sound.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)
- [091: Building the music director](../decision-records/091-music-director.md)
- [097: Tables in resources](../decision-records/097-tables-in-resources.md)

This doc covers which music plays, and how it changes. The code is described in [`game/bodycheck/music/`](../../game/bodycheck/music/architecture.md).

Music gives the world character, for navigation, mood and immersion, and gives events emotional weight. Each area has music, and an event can replace it until the event is over. What an area is, is in [map.md](map.md#areas).

## Music follows the game's state

The music is a function of the game's state and of where the camera is, as the environments' blend is a function of the camera's position. Nothing records which music has played. So the music is right after a death, a reload or a loaded save, which rebuild the world from the state, with nothing special for each. (`090 §1.1`)

The state needs to record only the events that change the music afterwards, such as a flag that the last line of a dialogue sets. A flourish on the way to new music, such as an accent, plays only when the state changes during play. After a reload, the music goes straight to where it settles.

## Cues

A cue is a stream, optionally the name of a clip in it, a volume, and how to change to it from another stream. A cue with no stream is silence, which an area or an event can request. (`090 §1.5`, `091 §2.1`)

A clip's name refers to a clip that the stream, an `AudioStreamInteractive`, defines, so any number of cues can name clips of one stream. Cues that share a stream play in one playback, so the stream's transitions apply between their clips. Event music that varies the area's music belongs in the area's stream, and unrelated event music, such as a chase's, has a stream of its own.

How a stream reaches a clip is authored in the stream, in the Godot editor, such as a transition at the next bar, or a chain of clips that auto-advance. A stream defines a transition to each clip that is cued while another clip of it plays. The player warns about a switch with no transition. (`090 §1.2`, `091 §3.3`)

## The music director

The `MusicDirector` chooses what plays, and states only destinations. Its `MusicPlayer` decides how to change to each. The director chooses from two kinds of cue (`090 §1.3`, `091 §5.5`):

- **The area's cue:** the stream of the area that the camera is in, from its initial clip, at the volume of the room with the most weight. Where an area's music is to change for good after an event, C# code outside the scripts will choose it from the game's state, because a script that has ended can't apply the change again after a reload. (`090 §2.1`)
- **Event cues.** A script pushes one, and it lasts until the script disposes of the handle, such as when the script ends or is cancelled. Scripts unwind when the world is rebuilt, so an event's music ends with them, and nothing is saved. The newest event cue takes precedence over the area's cue. Each world has its own set of event cues, and the director plays only the set of the world that it follows, so a cue that a script fails to dispose of ends with its world instead of playing in a later scene. (`091 §5.9`)

While the director follows no world, as on the title screen, it plays only the cues of its own set. The title's music is one. (`091 §5.8`)

A change of cue applies at once, so a script can change its cue and end in the same tick (`091 §3.5`). Then the player changes to it:

- **Another clip of the stream that plays:** the player switches clips within the stream. If the stream already advances to the clip by auto-advance, from the clip that plays or from the clip it was last asked to play, the player lets it get there instead. So a cue for the clip that plays changes nothing. (`091 §3.2`, `§5.7`)
- **Another stream, or silence:** two streams never play together, because listeners need silence between two pieces of music. The cue's `MusicChange` states whether the old stream fades out over `MusicPlayer.FadeTime` or stops at once, and whether the new one then fades in or starts at its full volume. The default, `FadeOut`, fades the old music out and then starts the new music, which from silence is a cut in. (`090 §4.1`, `091 §5.1`)
- **The stream that played before:** the player continues to play the stream that was audible last, silently. A cue for it, at a clip that it plays or will reach, fades it in from where it is, so music that the camera leaves and soon returns to continues instead of starting again. (`091 §5.2`)
- **A stream that isn't playing** starts at the cue's clip, running no transition. (`091 §3.1`)

So a cutscene's cue, with the default change, fades the area's music out and then starts the cutscene's music.

The director is an autoload, so music lasts across changes of scene. `Play` has it follow each world that it builds, and has it stop following when the scene leaves, which fades the music out. Before it returns to the title screen, `Play` stops the world's tasks, so that the scripts release what they hold. The director chooses nothing for a new world until `WorldNode.Started` states that the world's start triggers have fired, so a script that the world's start sets off cues its music first. Until then, the music that plays continues, and if the music chosen then is the same, it continues, so a death doesn't restart it. (`090 §1.4`, `091 §3.4`, `§5.6`)

## Scripts and music

A script cues the music of an event that has an end. It receives its world's event cues and the game's state as constructor parameters, which `ScriptLibrary` supplies by type, so Core needs no music interface. It names its stream by a constant `res://` path. (`090 §2.3`, `091 §2.3`)

A scripted event spans no save point, as the [high-level design](high-level-design.md#experimentation-and-failure-have-low-cost) requires. So a script that cues music never needs to resume after a death.

The call with the Voice is `RunRightOffLedge`. It starts at `Intro` at the spawn, cues `Accent1` as each of the first two pleas starts, and `Accent2` as the third starts, where it ends. `TheCallBeat.PleasHeard` counts the pleas. `Accent2` advances to the area's music, `MainLoop`, by itself. (`090 §2.4`, `091 §4.2`)

## Areas' music

The table `game/assets/music/area_music.tres`, an `AreaMusic`, maps each area to its stream, and a composer edits it in Godot's inspector (`097 §1.1`). Areas with the same stream share one instance of it, so the music continues across their edge. An area missing from the table, and a room in no area, are silent. (`091 §2.2`)

The active area is the area with the most weight, `Wₛ = Σ wᵢ` over its rooms, where `wᵢ` is each room's weight from `World.RoomWeights`, the same weights that blend the environments. The active area changes only when another area outweighs it, so a tie leaves it unchanged. A camera that moves back and forth across an edge resumes each area's music rather than starting it again. (`091 §5.4`) This rule is one class, `ActiveArea`, which the area's banner is to use too, so that the banner fades in as the area's music starts the first time the camera enters the area. (`090 §3.9`, `§4.2`, `091 §1.1`)

Each level has a `MusicVolume`, from 0 to 1, with a default of 1. A boundary room with 0 plays no music, so the player hears only footsteps, hums and echoes, which telegraph a change. The volume applies to the area's music, not to event cues. (`090 §4.3`)

The area's music plays at the `MusicVolume` of the room with the most weight at the centre of the play view. The volume moves to each new level over the fade's time, so it changes no faster as the camera crosses a narrow blend band, and a jump of the camera, such as to a save point after a death, doesn't step it. An event cue has a volume of its own, which is 1 unless the script states another. (`091 §5.3`)

## Open questions

- An area's music may need finer control than an area and a `MusicVolume` for each room. (`091 §5.3`)
- Event music that is a variation on area music may need to hand over to a clip or a beat of the area's music on the frame that the event ends. Whether it does depends on what else the director can do. (`090 §1.7`)
