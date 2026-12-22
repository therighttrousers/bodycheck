# `game/bodycheck/music/`

Relevant decision records:
- [021: Sound](../../../docs/decision-records/021-sound.md)
- [090: Music, and areas](../../../docs/decision-records/090-music-and-areas.md)
- [091: Building the music director](../../../docs/decision-records/091-music-director.md)
- [097: Tables in resources](../../../docs/decision-records/097-tables-in-resources.md)

## What it is

This directory contains the music director, which chooses the music, the player, which plays it, and what the director chooses from: the event cues, the rule for the active area, and the music of each area. The design is in [music.md](../../../docs/designs/music.md).

## What it is not for

The streams and their clips and transitions are content, so they don't belong here. Neither does an event's own sequence, such as when its music changes: that belongs to the script that runs the event. Sounds that belong to entities, the interface or the game's modes belong elsewhere.

## Its parts

- `MusicDirector` is an autoload, the only instance, which `MusicDirector.Current` returns. It chooses the newest event cue of the world that it follows, or with none, the cue of the active area, and gives it to its player. While it follows no world, it plays the cues of its own set, such as the title screen's music. It processes always, so the music plays on, muffled, while the game is paused.
- `MusicPlayer` changes to each cue that it receives, with two voices, each an `AudioStreamPlayer` on the `Music` bus. One is audible, and the silent one continues the stream that was audible last, so that the music resumes if it is cued again (`091 §5.2`). Its fades run on real time, so the slowdown for a phase doesn't slow them.
- `MusicCues` contains a set of event cues. Each world has one, and the director has one of its own for when it follows no world, so that a cue can't outlive its world (`091 §5.9`). Scripts and the title screen receive one, push a cue, change it as the event goes on, and dispose of it when the event ends. It raises `Changed` on each change, and the director applies the change at once (`091 §3.5`).
- `MusicCue` is a stream, an optional clip name, a `MusicChange`, which states whether the old stream fades out and the new one fades in, and a volume. Cues compare by reference (`091 §5.1`, `§5.5`).
- `ActiveArea` decides which area the camera is in, from the rooms' weights. It is a class of its own because area banners are to use it too (`091 §1.2`).
- `AreaMusic` is the type of the table that maps each area to its stream, `assets/music/area_music.tres` (`097 §1.1`). The director loads the table once, when the game starts.

```mermaid
graph TD
    MusicDirector --> MusicPlayer
    MusicDirector --> MusicCues
    MusicDirector --> ActiveArea
    MusicDirector --> AreaMusic
```

- `MusicDirector` uses `MusicPlayer` to play the cue that it chooses, `MusicCues` for the event cues, `ActiveArea` to find the area that the camera is in, and `AreaMusic` for that area's stream.

## What belongs to this level itself

The player follows the auto-advance of an interactive stream from the clip that it requested last, so that it doesn't switch to a clip that the stream will reach by itself (`091 §3.2`). It warns about a switch between two clips that the stream defines no transition between (`091 §3.3`).
