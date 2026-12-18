# Music

Relevant decision records:
- [021: Sound](../decision-records/021-sound.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)

This doc covers which music plays, and how it changes. Most of it is designed but not built yet. Now, `Play` plays one track that loops, through the `Music` bus (`021 §5.1`).

Music gives the world character, for navigation, mood and immersion, and gives events emotional weight. Each area has music, and an event can replace it until the event is over. What an area is, is in [map.md](map.md#areas).

## Music follows the game's state

The music is a function of the game's state and of where the camera is, as the environments' blend is a function of the camera's position. Nothing records which music has played. So the music is right after a death, a reload or a loaded save, which rebuild the world from the state, with nothing special for each. (`090 §1.1`)

The state needs to record only the events that change the music afterwards, such as a flag that the last line of a dialogue sets. A flourish on the way to new music, such as an accent, plays only when the state changes during play. After a reload, the music goes straight to where it settles.

## The music director

The `MusicDirector` chooses what plays. It states only destinations: a stream, and optionally a clip in it. How a stream reaches a clip is authored in the stream, an `AudioStreamInteractive`, in the Godot editor, such as a filler clip on the way, or a transition at the next bar. (`090 §1.2`)

The director chooses from two kinds of cue (`090 §1.3`):

- **The area's cue.** The director evaluates it every frame, from the active area, the rooms' music volumes and, where an area's music changes for good after an event, the game's state. Such a change is C# code outside the scripts, because a script that has ended can't apply it again after a reload. (`090 §2.1`)
- **Event cues.** A script pushes one, and it lasts until the script disposes of the handle, such as when the script ends or is cancelled. Scripts unwind when the world is rebuilt, so an event's music ends with them, and nothing is saved.

An event cue takes precedence over the area's cue. Silence is a cue with no stream, which an area or an event can request (`090 §1.5`).

When the cue that plays changes to a clip of the same stream, the director switches clips within the stream. When it changes to another stream, the director fades between the two. The director fades between at most two streams. (`090 §4.1`)

The director is in an autoload, so that music lasts across changes of scene. `Play` gives it the world and the game's state each time a world is built. If the music it chooses then is what is playing, the music continues, so a death doesn't restart it. (`090 §1.4`)

## Scripts and music

A script cues the music of an event that has an end. It receives the director and the game's state as constructor parameters, which `ScriptLibrary` supplies by type, so Core needs no music interface. (`090 §2.3`)

A scripted event spans no save point, as the [high-level design](high-level-design.md#experimentation-and-failure-have-low-cost) requires. So a script that cues music never needs to resume after a death.

## Areas' music

An area's music is found by convention, from the area's name in snake case, such as `maintenance_bay` for `MaintenanceBay`. An area with no music, and a room in no area, are silent. (`090 §3.5`)

The active area is the area with the most weight, `Wₛ = Σ wᵢ` over its rooms, where `wᵢ` is each room's weight in the environments' blend. The active area changes only when another area's weight exceeds it by a margin, so that bouncing on an edge can't make the music flicker. This rule is one function, which the area's banner also uses, so that the banner fades in as the area's music starts the first time the camera enters the area. (`090 §3.9`, `§4.2`)

Each level has a `MusicVolume`, from 0 to 1, with a default of 1. A boundary room with 0 plays no music, so the player hears only footsteps, hums and echoes, which telegraph a change. The volume applies to the area's music, not to cued music. (`090 §4.3`)

The volume is premultiplied into each stream's gain, so that a silent room never makes its area's music louder (`090 §4.4`):

- Each stream's gain from position is `Pₛ = Σ wᵢ·vᵢ` over the rooms whose area plays that stream, where `vᵢ` is each room's `MusicVolume`.
- Each stream has a timed envelope, `eₛ`. The active area's envelope rises to 1 over the fade's time, and the previous area's envelope falls to 0.
- The stream's gain is `gₛ = eₛ·Pₛ`.

Between two loud areas, the old music fades out by position as the camera crosses the band, and the new music fades in by time when the active area changes.

## Open questions

- A script that the world's start sets off pushes its cue on the world's first tick. How does the director avoid playing the area's music for a moment before it? (`090 §1.6`)
- Event music that is a variation on area music may need to hand over to a clip or a beat of the area's music on the frame that the event ends. Whether it does depends on what else the director can do. (`090 §1.7`)
- The margin for changing the active area, and the fade's time, are to be tuned by ear. (`090 §4.5`)
