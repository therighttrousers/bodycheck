# 091: Building the music director

Status: closed. The outcomes are in [music.md](../designs/music.md), [map.md](../designs/map.md#areas), and the architecture docs of WorldData, Levels, Scripts, `music/`, `scripts/`, `scenes/` and `environments/`. Finer control of an area's music, from §5.3, and `090 §1.7` are in music.md's open questions. Neil settled `090 §4.5` by ear: the fade's time of 1 second stays. He first kept the margin of 0.2 too, then removed it in §5.4.

## Context

The inciting event (2026-12-18) was building the `MusicDirector` that `090` designed, and scripting the music of the call with the Voice. Planning the code raised questions that `090` didn't answer, and one answer replaces `090 §3.5`.

Goals:

- Area music and event cues, as `090` designed them.
- The call's music, from the spawn to the third plea.
- Little to author per area, and nothing to author per clip that a stream already names.

Anti-goals:

- Tuning the fade's time and the margin of the active area by ear (`090 §4.5`). Neil is finding music for the `Entrance` area that is as different as possible from Invention 13, for tuning.

## 1. Where the parts belong

- [x] 1.1 Where does the rule for rooms' weights belong?

  `EnvironmentMixer` computed each room's weight at the centre of the play view. The music needs the same weights (`090 §4.2`), and so will area banners (`090 §3.9`).

  Decision (Neil, as Claude suggested): `World.RoomWeights`, in WorldData, beside `RoomsNear`. It contains the reach, the weight of each room and the fallback to the nearest room, so environments, music and banners share one rule. `EnvironmentMixer` adds the weights up by environment. `EnvironmentBlend` 0 is supported, though no level uses it in play, because its hard edge shows any mistake in the weights. It has caught a bug in the past, and it does the same for the music's volume.

- [x] 1.2 Where does the rule for the active area belong?

  Decision (Claude): in `ActiveArea`, a class of its own in `music/`, with its contract documented, so that it is easy to move to the game's root when banners need it.

- [x] 1.3 What do scripts receive to cue music?

  Decision (Claude): `MusicCues`, a plain object that contains the event cues, which the director owns. Tests make their own, so they need neither the autoload nor a fake.

## 2. Cues

- [x] 2.1 How does a cue name its music?

  Options:

  - (a) `MusicCue`, a resource with a stream and an optional clip name, edited in the inspector.
  - (b) An `AudioStream`, and an optional clip name.

  Neil pointed out that, under (a), an area's file would exist only to contain a clip name, and that an area whose stream has no clips would have a clip to leave empty. Setting `invention13_interactive.tres`'s initial clip to `MainLoop` makes the stream itself the area's music.

  Decision (Neil): (b). An area's music is a stream, which plays from its own initial clip. A script cues a stream and, optionally, the name of a clip in it. A clip's name refers to a clip that the stream defines, so any number of cues can name clips of one stream. Cues that share a stream play in one playback, so the stream's transitions apply between their clips, which is why event music that varies the area's music belongs in the area's stream.

- [x] 2.2 How does an area find its stream?

  `090 §3.5` found an area's music by convention, from the area's name in snake case. Under §2.1, each area's file would be a separate stream, and two areas could only share music as two instances of it, so the director would fade between identical music at their edge.

  Decision (Neil, as Claude suggested): a table in `AreaMusic`, from each `Area` to a stream's path. Areas with the same path share one instance, so the music continues across their edge. Adding an area already requires C#, the enum's value and its name in `AreaNames`, so the table adds no step. This supersedes `090 §3.5`.

- [x] 2.3 How do scripts refer to streams?

  Scripts aren't nodes, so they have no exported fields, and the world's check when it is built doesn't see what a script loads.

  Options:

  - (a) A path to a resource for each cue.
  - (b) A constant path to the stream in the script, and clip names in the code.
  - (c) A convention for events' music, like `090 §3.5`'s for areas.

  Decision (Neil, as Claude suggested): (b), with a `res://` path, as `AssetLibrary` uses. A wrong path fails when the script runs, with the path in the error. Checking paths when a world is built can wait until a typo costs something.

## 3. Playing cues

- [x] 3.1 How does a stream start at a clip?

  Switching to a clip after starting a stream would run a transition from the initial clip.

  Decision (Claude): the director plays a copy of the stream, with its initial clip set to the cue's clip, so that starting runs no transition.

- [x] 3.2 What if the stream already advances to the cued clip?

  Decision (Neil, as Claude suggested): the director lets auto-advance reach the clip instead of switching. Example: the call's script cues `Accent2` and ends. The area's cue, `MainLoop`, then plays, but `Accent2` advances to `Theme`, `End` and `MainLoop` by itself, so nothing interrupts it.

  During implementation, Claude found that a switch can wait, such as for the end of a loop. Until it happens, the clip that plays isn't the clip that was cued. So the director follows the auto-advance from the clip it requested last: the stream will play all of that path if it hasn't reached it yet, or the rest of the path from where it is.

- [x] 3.3 What if a stream defines no transition to a cued clip?

  The call's script cues `Intro` again after a death before the first save point, while the old music, such as `Loop2`, still plays. The stream had no transition to `Intro`, and Godot's docs don't say what a switch without one does.

  Decision (Neil, as Claude suggested): the stream defines a transition from any clip to `Intro`. The director warns when it switches between two clips with no transition between them, directly or for any clip, as a check on transitions that were never authored. Neil laid down spikes in the tutorial area to hear the transition.

  Claude first made the warning editor-only. Neil asked for it in every build, because it costs four lookups per switch, and the fewer differences between Debug and Release, the fewer surprises and the easier a release is to debug. Decision (Neil): every build.

- [x] 3.4 How does the director avoid playing the area's music before a script's cue at the world's start? This settles `090 §1.6`.

  A world fires its triggers, which start its scripts, on its second tick, before its scheduler's time first rises above 0.

  Claude first had `Follow` receive the world's tick, and the director choose nothing for the world until the tick's time was above 0. Neil asked whether that relied on an order, such as of `Play._PhysicsProcess` and `MusicDirector._Process`. It didn't, but it relied on an order inside `WorldNode`, inferred and not stated: that the triggers fire before the scheduler's time first rises.

  Neil also considered starting the area's music from a trigger, so that there would be no race between the area's music and an event's. Claude advised against it: the area's cue must follow the camera across areas for the rest of the session, so a script that pushed it would need the director's logic anyway, would have to run forever, and would have to be placed in every world, and the order of the two cues would move into the order of the world's controls.

  Decision (Neil, as Claude suggested): `WorldNode.Started` states that the world's first trigger check, which fires its world-start triggers, has run. `Follow` receives the world, and the director chooses nothing for it until it has started. Until then, the music that plays continues, so after a death it carries on.

- [x] 3.5 When does a change to a cue apply?

  Under §3.2, the call's script changes its cue to `Accent2` and ends in the same tick. If the director chose only once per frame, it would never see `Accent2`.

  Decision (Claude, during implementation): `MusicCues` raises `Changed` on each push, change and disposal, and the director applies the change at once.

- [x] 3.6 How loud is an event cue that plays the area's own stream? Superseded by §5.3.

  Decision (Claude, during implementation): the stream's volume moves from its rooms' level to full volume over the fade's time, and back when the event's cue is gone.

- [x] 3.7 How does music start from silence? Superseded by §5.1.

  Claude first started music at full volume whenever nothing was audible, because there was nothing to fade over. That gave a cut in after a fade out had finished, but no fade in from silence, no cut off, and a crossfade instead of a cut in when a fade out hadn't quite finished. It also made music step to its rooms' level when the camera walked from a room in `None` into a loud area.

  Neil asked for changes without a fade, for cutscenes that fade out the area's music and then start new music without fading it in.

  Decision (Neil, as Claude suggested): a cue states how the director changes to it, as a `MusicChange`: `Fade`, the default, or `Cut`. A fade fades in the new stream and fades out the old one, so from or to silence it is a fade in or a fade out, and between streams a crossfade. A cut stops the old stream and starts the new one at full volume, so it is a cut in or a cut off. A change of clip within one stream ignores it, because the stream's transitions apply. The area's music always fades. `FadeTime` stays one constant. The rule about starting at full volume is gone, and the call's script cuts in at `Intro`.

- [x] 3.8 Does the first world's music fade in? Superseded by §5.1.

  Under §3.7, a new game, or a return from the title screen, faded in.

  Decision (Neil, as Claude suggested): `Follow` receives the `MusicChange` for the area's music if it is the first music chosen for the world. `Play` passes `Cut` for the first world that it builds, and `Fade` for the others. After most deaths, the stream that plays is the one chosen, so nothing changes.

- [x] 3.9 What happens to the volume when the camera jumps? Superseded by §5.3.

  Neil asked what happens if the player dies and starts again at a save point in a silent room of the same area. The stream continued, but its volume came straight from the rooms at the new camera position, so it stepped to 0. A jump into a loud room stepped up in the same way, and so did F5 and the keys that move between save points.

  Decision (Neil, as Claude suggested): for `FadeTime` after each `Follow`, once the world has started, the volume of each stream that played when the world was followed moves from its old level to the level at the new camera position. In play, the volume follows position exactly, so `EnvironmentBlend` 0 still shows mistakes in the weights.

## 4. The call

- [x] 4.1 How does the script know which plea the player has heard?

  Decision (Claude, following `090 §2.4`): `TheCallBeat.PleasHeard`, which a line of each plea in `TheCall.dialogue` sets to 1, 2 or 3. Claude put the line last. Neil moved it first, because the accents work better as a plea starts.

- [x] 4.2 What does the script cue?

  Decision (Claude, then Neil): `Intro` at the start, `Accent1` as each of the first two pleas starts, and `Accent2` as the third starts, which is where the script ends. Neil merged the clips `Loop1` and `Loop2`, added transitions from any clip to `Accent1` and `Accent2`, for a player who hurries through the dialogue and the platforming, and gave each clip's import a BPM.

- [x] 4.3 How does the run's timeout end the run without ending the script?

  `RunRightOffLedge` cancelled its waits when its time was up, by waiting on a scoped tick, so the script finished cancelled. Its music now continues after the run, so a cancellation would end the music too.

  Decision (Claude, during implementation): the run's waits end when the player lands or the time is up, as conditions of `While`, so the run ends without a cancellation.

## 5. Playtesting

Neil played with the director, backed out of his changes to the levels' areas and volumes, played Hollow Knight for ideas, and reworked the director. Claude then reviewed the rework and fixed what the review and a trace found.

- [x] 5.1 How does one stream change to another?

  The crossfades of §3.7 sounded wrong: listeners need silence between two pieces of music.

  Decision (Neil): two streams never play together. `MusicChange` is a set of flags: whether the old stream fades out or stops at once, and whether the new one fades in or starts at its full volume. The new stream starts only once the old one is silent. A cue's default is `FadeOut`, so the old music fades out and the new music then starts at full volume. From silence, that is a cut in, so the first world's music no longer needs a change of its own, and `Follow` receives none.

- [x] 5.2 What happens when the camera leaves an area and comes back soon after?

  The area's music started again from its initial clip, which broke the sense of continuity.

  Decision (Neil): `MusicPlayer` has two voices. The silent voice continues to play the stream that was audible last, at volume 0. A cue for that stream, at a clip that the silent voice plays or will reach by auto-advance, fades it in from where it is, whatever the cue's `MusicChange`.

- [x] 5.3 How does the area's volume follow the camera?

  Under §3.6 and §3.9, the volume came from the rooms' weights at the camera's position. It changed too fast, and slowing it would have meant widening the blend bands, which would also change how the environments blend.

  Decision (Neil): the area's music plays at the `MusicVolume` of the room with the most weight. The player moves the volume to each new level over the fade's time, which also covers the camera's jumps of §3.9. Event cues have a volume of their own, which defaults to 1, so §3.6's move from the rooms' level to full volume is gone.

  Neil expects to want finer control of an area's music than an area and a volume for each room. That is left for later.

- [x] 5.4 Does the active area need a margin?

  Decision (Neil): no. Another area must only outweigh the active one, so a tie leaves the active area unchanged. With §5.2, a camera that moves back and forth across an edge resumes each area's music instead of starting it again.

- [x] 5.5 How is the code split?

  The director mixed choosing music with playing it, and kept many pieces of state for special cases. `MusicCue`'s serial made event cues compare as distinct and area cues compare by value, which only the way the director used them made true.

  Decision (Neil): `MusicDirector` chooses a `MusicCue`, and `MusicPlayer` decides how to change to it. `MusicCue` is a class, so cues compare by reference. The director replaces the area's cue only when its stream or volume changes, so the comparison by value is explicit there.

  Claude's review found that `WillReach` reported a clip that was playing as reached, even when a switch to another clip that never returns to it was pending. The closure from the requested clip already decides that case, so the early return is gone. The director also chose silence after each `Follow` until the world had started, because `Follow` clears the area's cue. It now chooses nothing until then, as §3.4 states.

- [x] 5.6 Why did the call's music play on the title screen?

  Neil heard Invention 13 on the title screen, and heard `Accent1` and `Intro` played when `Accent2` was cued. A trace showed that returning to the title screen freed the world without stopping its tasks, so a script's `using` never disposed of its cue. The cue stayed in the autoload's `MusicCues`, below the cues pushed later, and played whenever the cues above it were disposed of.

  Decision (Claude, during implementation): `Play` stops following the world and then stops the world's tasks, with `WorldNode.StopAndQueueFree`, before it changes to the title screen. Stopping following first means that a script's cue gives way to silence, not to the area's music. The same leak had left entities in `ResetEntities`' static set, though no harm came of it, since each new world has new entities.

- [x] 5.7 Is `Accent1` played again when a plea starts while it plays?

  Decision (Neil): no. A cue for the clip that plays changes nothing, so a plea that starts while `Accent1` plays lets it continue.

- [x] 5.8 What plays on the title screen?

  Decision (Neil): a CC0 placeholder drum loop, which the title pushes as an event cue, because the director plays only event cues while it follows no world. The title disposes of the cue as it leaves, and waits for the fade.

- [x] 5.9 How can a cue never outlive its world?

  Neil wanted to rely on a return to the title screen resetting all the state that matters to a test. `MusicDirector` is the only state of the game's own that outlives scenes and can contain stale game state. §5.6 fixed one way for a cue to leak, but any other path that frees a world without stopping it would leak again. A warning when cues are left over at `Unfollow` or `Follow` can't work, because a rebuild follows the new world before it stops the old one.

  Decision (Neil, as Claude suggested): each world has its own `MusicCues`, which `Play` creates for it and gives to its `ScriptLibrary` and to `Follow`. The director plays only the cues of the world that it follows, and listens only to their changes. While it follows no world, it plays the cues of its own `MusicDirector.Cues`, which the title screen uses.
