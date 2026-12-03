# 021: Sound

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

The inciting event (2026-10-21) was issue #75, "Add event sound infrastructure and sound for the phase ability", on branch `phase-sounds`. The game has no sound yet. Neil is gathering placeholder sounds; the real ones will be our own, inspired by mid-1990s games. Closed on 2026-10-22, with outcomes in the design docs [architecture.md](../designs/architecture.md) and [models.md](../designs/models.md).

Goals are a sound for starting a phase and one for the throw, in a shape that later sounds can follow, and background music, because it is the best way to test muffling (section 2) by hand. Anti-goals, for now, are sounds for NPCs and other abilities, and choosing music by world or room.

The overarching questions: logic knows when something happens, so how does it get a sound played without knowing the game's assets? And how is every sound in the game muffled while a phase is aimed?

The engine's pieces, for reference:

- An `AudioStreamPlayer` plays one sound, and `AudioStreamPlayer3D` plays one at a place in the world.
- The `AudioServer` mixes players into **buses**. Every player sends to a bus, `Master` by default, and a bus may send to another. Their layout is saved in `default_bus_layout.tres`.
- A bus has a chain of effects, such as `AudioEffectLowPassFilter`, whose `cutoff_hz` can be changed while it plays.
- An `AnimationPlayer` clip can have audio tracks, which play sounds at times on its timeline, and method tracks, which call methods.

Tensions:

- Aiming a phase slows the game down over half a second and then pauses the tree (`015 §5.12`), and while the tree is paused, an entity's `AnimationTree` stops. In Godot 4, so does an `AudioStreamPlayer` that doesn't process while paused (to be checked).
- A phase's throw happens on one tick, while animation trees read state, not events, and run on frames, not ticks.

## 1. Where sounds come from

- [x] 1.1 Who decides that a sound plays? Decision (Neil, 2026-10-21): logic raises events, such as a phase starting and a phase's throw, and something in the game listens and plays the sound. Controllers and entities stay logic, and only the game knows the sounds.
- [x] 1.2 What about sounds that follow a body's animation, such as footsteps? They are audio tracks in the animation's clips, in the character's scene. The artist times them and they need no code, because the scene is the interface between code and art, as for animation (`006 §4.1`). None are planned yet.

  Neil tried this (2026-10-22) with a jump sound on Bob's `bob_rig|jump`. It required a dozen steps across two dialogs, because an imported animation must first be saved to a file of its own to receive a track (now in [models.md](../designs/models.md#adding-an-audio-track-to-an-imported-animation)). The sound goes on the track's key, not on the player, and the editor clears the player's stream on saving. The sound played late, sometimes very late, and sometimes not at all, because a track plays only when the state machine reaches its clip, after the transition's blend. Jumping became a cue, `Jumped`, which was easy and plays on the tick.

  So a cue is for a sound that marks when something happens, and a track is for a sound that follows a motion, such as:

  - footsteps, which keep time with the run cycle's speed;
  - points along a long animation, such as a door's creak or the stages of a death;
  - an idle's fidgets.

  A cue can start such an animation, and the animation's tracks time the sounds within it. Tracks can't carry phase's sounds: the aim begins as the tree pauses, phase is not something the body animates, and an animation tree can easily miss a throw that lasts one tick.
- [x] 1.3 Where do phase's events live? Decision (Neil, 2026-10-22): D, named cues, because the sounds then belong to the art, as animation does. Options:

  - A. C# events on `PlayerController`, raised by `ApplyPhase` when an aim begins and when it throws, each with the `PhaseAction`. A node in the game subscribes through `WorldNode.PlayerController`, as `PhaseAimMarker` reads the controller's `Phase`. Core already raises events this way (`Features.Changed`). Leaning (Claude).
  - B. Events on `PhaseAction`. There is a new `PhaseAction` for each aim, so a listener would need to hear of each new one first, and that is A's start event anyway.
  - C. Events on the entity, which the controller tells, as it publishes its intent for animation (`006 §4.3`). Sounds could then live in the character's scene beside its animation. Against it: entities would learn of phase, which is behaviour (Entities' `intent.md`), or else would need a general way to raise cues, which is deferred (see the end of this item).
  - D. Named cues (chosen), explored at Neil's asking (2026-10-22).

  Under D, an enum of cues, `EntityCue` as first built, with values such as `PhaseBegan` and `PhaseThrown`, is in Core's root, beside the features that already name phase's values. Entities can't hold the enum, since it names behaviour. `Entity` has a method that controllers call with a cue, and an event that it raises. In the character's scene, beside its `AnimationTree`, a node under one generic script from the game contains one player per cue, each named after its cue. The script subscribes to the entity it is under and plays the player named after each cue, or nothing if there is none.

  Sounds are then chosen and placed in the character's scene, as animation is (`006 §4.1`), and a new sound for a new cue needs no new code in the game. As with the tree's parameters, a misspelt name is silent. The sounds would be under the entity, which pauses with the tree, so phase's start sound stops when the pause begins, half a second after it starts. Neil said this is fine if the sound is shorter than that or has faded enough by then (2.6). Sounds with no entity need something else. Doors are to be entities, and will talk, so that leaves music (section 5) as the sound with no entity.

  Later change (Neil, 2026-10-22), on reconsidering the root: the enum was moved into Entities, beside `Entity` and its event. Naming what happened to an entity isn't behaviour, which is the logic that makes it happen. Entities already names such things for animation, as `WalkerEntity.IsJumping` does, and everything that uses cues already depends on Entities.

  Naming (Neil, 2026-10-22): `EntityCue`, not `SoundCue`, because a cue names what happened to the entity, not what the game does about it. Particles, one-shot animations, camera shake or rumble can therefore react to the same cues later. It is not plain `Cue`, since the game will have other kinds of cue.

  As for option A, events are not state, so A is no second source for it. The throw's event is raised on release, while the game is still paused. The move happens on the next tick, which is too soon to hear the difference.

  Deferred: a general way for any entity to raise named sound cues that the game routes to sounds. It is worth doing once several abilities and NPCs make sounds and one listening node for each becomes repetitive.
- [x] 1.4 Does the start sound come from the controller's start event, or from the game's mode changing to `SlowingForPhase`? The two happen on the same tick or one apart. Decision, following from 1.3: from the controller, which cues it on the player.

  Rationale: the mode is the slowdown, which is any controller's request for a pause, and phase is only the first such request. The start sound belongs to phase, and the muffle to the slowdown (2.2). Opening the menu during the slowdown and closing it returns to playing, and then to slowing for the phase again, so the mode's start sound would play twice for one aim. The controller's event happens once for each aim.

## 2. Muffling while a phase is aimed

- [x] 2.1 How is the muffling done? Decision (Neil, 2026-10-22), as built and tuned (2.3): a low-pass filter on the `Master` bus. Its cutoff falls as the game slows down for a phase, over the same half second of real time, and rises when the phase is released or cancelled. Everything goes through `Master`, so the filter muffles the music, sounds still playing, and the start sound itself.
- [x] 2.2 What drives the cutoff? Decision (Neil, 2026-10-22): C. Options:

  - A. `GameModeManager`'s slowdown tween sets the cutoff beside the time scale. It is in step by construction, but the mode manager learns about audio.
  - B. A node in the game listens to `GameModeChanged` and runs its own tween over the same time. Two timers would have to agree, and `SlowdownTime` would be shared between them.
  - C (chosen). A node in the game that processes always sets the cutoff each frame, from the game's mode and the engine's time scale: open while playing, falling with the time scale while slowing for a phase, and closed while phasing. The mode is needed as well because the time scale is 1 again while phasing. The node has no timer or state of its own, so it can't drift from the slowdown, and a change to `SlowdownTime` carries over.

  Rationale: with C, the cutoff is a function of the engine's state, not a second copy of it. The curve of 2.3 becomes the cutoff as a function of the time scale, which is the same as a curve over time while the slowdown is linear. 2.4 and 2.5 are answered by what the function gives for each mode: playing is open at once on release, and the menu and map are whatever we choose for them.
- [x] 2.3 What is the cutoff's curve: from 20 kHz down to what, and falling evenly in frequency or in octaves? Even in octaves likely sounds even to the ear. It is to be tuned by ear.

  - First built: the cutoff fell in octaves, evenly with the time scale, down to 400 Hz, at the filter's gentlest slope, 6 dB per octave. Neil (2026-10-22) said it should muffle more, and sooner, and the menu and the map should muffle a little more too.
  - Second try: down to 250 Hz at 12 dB per octave, falling as the square root of the slowdown's progress, so that it is half muffled, in octaves, a quarter of the way through. The menu and the map share the closed cutoff, so they muffle more too. Neil said the curve is good, but it is now too quiet.
  - Third try: the same curve and slope as the second, with the closed cutoff up to 500 Hz, so that more of the sound's body comes through. Decision (Neil, 2026-10-22): perfect.
- [x] 2.4 Does sound come back at once on release, as the time scale does, or over a few ticks? At once, as follows from 2.2: the mode is playing again, so the filter is open and the throw's sound plays unmuffled.
- [x] 2.5 Opening the menu or the map during an aim puts the time scale back to 1; does the muffle go too? Decision (Neil, 2026-10-22): no. Sound is muffled while the menu or the map is open, whether or not a phase was being aimed. The filter itself, and whether it is the same as the phase's, is to be found by experiment (2.3).
- [x] 2.6 Which sounds keep playing during the pause? If players that don't process while paused are paused with the tree (to be checked), then an entity's sounds stop with the world, and the music, which processes always, plays on, muffled. Decision (Neil, 2026-10-22): that is what we want. Phase's start sound was 0.75 seconds long and would be cut off by the pause, so it was clipped to 0.5 seconds. The clipped sound ends in a lull in it, so it needs no fade.

## 3. Cancelling a phase

- [x] 3.1 Does cancelling need a sound? Decision (Neil, 2026-10-22), after trying one: yes, a "critical error" sound from Freesound, CC0. Earlier, Neil (2026-10-21) said perhaps not: the sound coming back without the throw's sound may be cue enough, and that it was to be decided by playing. As built, the controller raises a `PhaseCancelled` cue. It costs nothing and is silent until the player's scene gives it a sound, so a cancel sound can be tried without code.

## 4. Buses and assets

- [x] 4.1 Should there be separate buses for sound effects and music, sending to `Master`? Separate buses are for setting their volumes apart, which nothing does yet, and the muffle is on `Master` either way. Decision (Neil, 2026-10-22): yes, `Sfx` and `Music`, now, since they are cheap.
- [x] 4.2 The start sound lasts 0.5 seconds to match the slowdown, a constant in `GameModeManager`, so if the slowdown is tuned, the sound won't follow. Decision (Neil, 2026-10-22): this is not an open question but a constraint on the sound, documented for whoever makes it: the start sound lasts 0.5 seconds or less.
- [x] 4.3 Placeholders. Neil downloads only CC0 sounds for them, from Freesound, which has plenty. They need no attribution. The first are in `game/assets/player_sounds/`.

## 5. Background music

- [x] 5.1 How is music played? Decision (Neil, 2026-10-22): one `AudioStreamPlayer` in `Main.tscn` that processes always, plays on start and loops, so it plays through the pause, muffled. The loop is set in the track's import settings.
- [x] 5.2 A placeholder track. Neil found a CC0 one on Freesound, now in `game/assets/music/`. Which music plays where is for later.
- [x] 5.3 Does music play on while the menu or the map is open? Decision (Neil, 2026-10-22): yes, muffled (2.5).
- [x] 5.4 Run headless with `--quit-after`, the game now reports the music's playback and stream as leaked at exit. Stopping the player in `Main._ExitTree` didn't help. The cause is likely Godot's shutdown with the dummy audio driver, which is unchecked with a real one. Probes, which quit the same way, will show it. Neil (2026-10-22) found no such messages when the game runs from `play.cmd`, with a real audio driver, so it is headless only, and harmless.
