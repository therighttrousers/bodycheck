# Music

Relevant decision records:
- [021: Sound](../decision-records/021-sound.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)
- [091: Building the music director](../decision-records/091-music-director.md)

This doc covers which music plays, and how it changes. The code is described in [`game/bodycheck/music/`](../../game/bodycheck/music/architecture.md).

Music gives the world character, for navigation, mood and immersion, and gives events emotional weight. Each area has music, and an event can replace it until the event is over. What an area is, is in [map.md](map.md#areas).

## Music follows the game's state

The music is a function of the game's state and of where the camera is, as the environments' blend is a function of the camera's position. Nothing records which music has played. So the music is right after a death, a reload or a loaded save, which rebuild the world from the state, with nothing special for each. (`090 §1.1`)

The state needs to record only the events that change the music afterwards, such as a flag that the last line of a dialogue sets. A flourish on the way to new music, such as an accent, plays only when the state changes during play. After a reload, the music goes straight to where it settles.

## Cues

A cue is a stream and, optionally, the name of a clip in it. A cue with no stream is silence, which an area or an event can request. (`090 §1.5`, `091 §2.1`)

A clip's name refers to a clip that the stream, an `AudioStreamInteractive`, defines, so any number of cues can name clips of one stream. Cues that share a stream play in one playback, so the stream's transitions apply between their clips. Event music that varies the area's music belongs in the area's stream, and unrelated event music, such as a chase's, has a stream of its own.

How a stream reaches a clip is authored in the stream, in the Godot editor, such as a transition at the next bar, or a chain of clips that auto-advance. A stream defines a transition to each clip that is cued while another clip of it plays. The director warns about a switch with no transition. (`090 §1.2`, `091 §3.3`)

## The music director

The `MusicDirector` chooses what plays, and states only destinations. It chooses from two kinds of cue (`090 §1.3`):

- **The area's cue:** the stream of the area that the camera is in, from its initial clip. Where an area's music is to change for good after an event, C# code outside the scripts will choose it from the game's state, because a script that has ended can't apply the change again after a reload. (`090 §2.1`)
- **Event cues.** A script pushes one, and it lasts until the script disposes of the handle, such as when the script ends or is cancelled. Scripts unwind when the world is rebuilt, so an event's music ends with them, and nothing is saved. The newest event cue takes precedence over the area's cue.

A change of cue applies at once, so a script can change its cue and end in the same tick (`091 §3.5`). Then:

- **Another clip of the stream that plays:** the director switches clips within the stream. If the stream already advances to the clip by auto-advance, from the clip that plays or from the clip it was last asked to play, the director lets it get there instead. (`091 §3.2`)
- **Another stream, or silence:** the director fades or cuts, as the cue's `MusicChange` states. `Fade`, the default, fades in the new stream and fades out the old one over `MusicDirector.FadeTime`, which is a fade in or a fade out from or to silence, and a crossfade between streams. `Cut` stops the old stream and starts the new one at full volume, which is a cut in or a cut off. The area's music fades, except as the first music of the play scene's first world, which cuts in. At most two streams play at once. (`090 §4.1`, `091 §3.7`, `§3.8`)
- **A stream that isn't playing** starts at the cue's clip, running no transition. (`091 §3.1`)

A cutscene that changes the music fades the area's music out by cueing silence, waits for the fade, then cuts in its own music.

The director is an autoload, so music lasts across changes of scene. `Play` has it follow each world that it builds, and has it stop following when the scene leaves, which fades the music out. The director chooses nothing for a new world until `WorldNode.Started` states that the world's start triggers have fired, so a script that the world's start sets off cues its music first. Until then, the music that plays continues, and if the music chosen then is the same, it continues, so a death doesn't restart it. The first world of the play scene cuts in its area's music, and later worlds fade it. (`090 §1.4`, `091 §3.4`, `§3.8`)

## Scripts and music

A script cues the music of an event that has an end. It receives the event cues and the game's state as constructor parameters, which `ScriptLibrary` supplies by type, so Core needs no music interface. It names its stream by a constant `res://` path. (`090 §2.3`, `091 §2.3`)

A scripted event spans no save point, as the [high-level design](high-level-design.md#experimentation-and-failure-have-low-cost) requires. So a script that cues music never needs to resume after a death.

The call with the Voice is `RunRightOffLedge`. It cuts in at `Intro` at the spawn, cues `Accent1` as each of the first two pleas starts, and `Accent2` as the third starts, where it ends. `TheCallBeat.PleasHeard` counts the pleas. `Accent2` advances to the area's music, `MainLoop`, by itself. (`090 §2.4`, `091 §4.2`)

## Areas' music

`AreaMusic` maps each area to its stream's path. Areas with the same path share one instance of the stream, so the music continues across their edge. An area with no path, and a room in no area, are silent. (`091 §2.2`)

The active area is the area with the most weight, `Wₛ = Σ wᵢ` over its rooms, where `wᵢ` is each room's weight from `World.RoomWeights`, the same weights that blend the environments. The active area changes only when another area's weight exceeds it by a margin, so that bouncing on an edge can't make the music flicker. This rule is one class, `ActiveArea`, which the area's banner is to use too, so that the banner fades in as the area's music starts the first time the camera enters the area. (`090 §3.9`, `§4.2`, `091 §1.1`)

Each level has a `MusicVolume`, from 0 to 1, with a default of 1. A boundary room with 0 plays no music, so the player hears only footsteps, hums and echoes, which telegraph a change. The volume applies to the area's music, not to event cues. (`090 §4.3`)

The volume is premultiplied into each stream's gain, so that a silent room never makes its area's music louder (`090 §4.4`):

- Each stream's gain from position is `Pₛ = Σ wᵢ·vᵢ` over the rooms whose area plays that stream, where `vᵢ` is each room's `MusicVolume`.
- Each stream has a timed envelope, `eₛ`. The active stream's envelope rises to 1 over the fade's time, and the previous stream's envelope falls to 0.
- The stream's gain is `gₛ = eₛ·Pₛ`. While an event cue plays a stream, its gain moves from `eₛ·Pₛ` to `eₛ` over the fade's time. (`091 §3.6`)

Between two loud areas, the old music fades out by position as the camera crosses the band, and the new music fades in by time when the active area changes. Volume changes within an area follow the camera's position, over the rooms' blend bands. After each world is built, such as at a save point after a death, the volume moves to the new camera position's over the fade's time, so that the camera's jump doesn't step it. (`091 §3.9`)

## Open questions

- Event music that is a variation on area music may need to hand over to a clip or a beat of the area's music on the frame that the event ends. Whether it does depends on what else the director can do. (`090 §1.7`)
