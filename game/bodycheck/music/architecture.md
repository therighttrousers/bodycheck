# `game/bodycheck/music/`

Relevant decision records:
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)

## What it is

This directory contains the music director, which chooses the music and plays it, and what the director chooses from: the event cues, the rule for the active area, and the music of each area. The design is in [music.md](../../../docs/designs/music.md).

## What it is not for

The streams and their clips and transitions are content, so they don't belong here. Neither does an event's own sequence, such as when its music changes: that belongs to the script that runs the event. Sounds that belong to entities, the interface or the game's modes belong elsewhere.

## Its parts

- `MusicDirector` is an autoload, the only instance, which `MusicDirector.Current` returns. It plays the newest event cue, or with none, the music of the active area, through two `AudioStreamPlayer`s on the `Music` bus, and fades between them. It processes always, so the music plays on, muffled, while the game is paused. Its fades run on real time, so the slowdown for a phase doesn't slow them.
- `MusicCues` contains the event cues. Scripts receive it, push a cue, change it as the event goes on, and dispose of it when the event ends. It raises `Changed` on each change, and the director applies the change at once (`091 §3.5`).
- `MusicCue` is a stream, an optional clip name, and a `MusicChange`, which states whether the director fades or cuts to the stream, with a serial that makes cueing the same clip again a change (`091 §3.7`).
- `ActiveArea` decides which area the camera is in, from the rooms' weights, with a margin against flicker. It is a class of its own because area banners are to use it too (`091 §1.2`).
- `AreaMusic` maps each area to its stream's path (`091 §2.2`).

The director follows the auto-advance of an interactive stream from the clip that it requested last, so that it doesn't switch to a clip that the stream will reach by itself (`091 §3.2`). It warns about a switch between two clips that the stream defines no transition between (`091 §3.3`).
