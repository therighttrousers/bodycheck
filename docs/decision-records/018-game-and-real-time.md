# 018: Game time and real time

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-20, two issues were taken up together in one PR: #59, "Convert tick-length cooldowns and tick counters to use time", and #68, "Phase leniency: if releasing direction was a few frames before releasing phase button, phase anyway".

Godot runs physics ticks at the same real rate whatever the engine's time scale is, and scales the delta it gives each tick. Since the slowdown before a phase's pause (`015 §5.12`), the time scale falls to 0.05 over half a real second, so the timers that count ticks, coyote time and jump thrust, run up to 20 times too fast in game time. While the game is paused for a phase, `GameModeManager` steps the controllers at a time scale of 1, so they get a delta of 1/60 then, although no game time passes.

The direction is read on the release tick only, and with none held, the phase is cancelled (`015 §5.7`). So releasing phase within a tick of letting go of the direction cancels the phase. Players release both together, or the direction slightly first, and see phase fail.

## 1. Clocks

- [x] 1.1 Which clock does each timer run on?

  Decision (proposed by Claude, agreed by Neil): a timer that governs the world runs on game time, and a timer about the player's fingers runs on real time.

  So coyote time, jump thrust and every cooldown, including phase's, run on game time. The leniency for releasing a phase runs on real time, because it measures the player's hands and runs through both the slowdown and the pause. No counterexample among cooldowns was found, because a thing that guards against the player's fingers, such as ignoring a second press just after a release, is a leniency, not a cooldown.
- [x] 1.2 How does a controller get real time?

  Options: (a) both deltas as arguments, or (b) a shared source of real time.

  Decision (Neil): (a). `Apply` takes the game and the real delta. `ApplyPaused` takes the real delta only, since no game time passes then. `WorldNode` gives every tick a real length of one physics tick, which the time scale doesn't change.
- [x] 1.3 Telemetry that counts ticks becomes time, in game seconds, because telemetry prefers SI units. `AirTicks`, `CoyoteTicks` and `ThrustTicks` become `AirTime`, `CoyoteTime` and `ThrustTime`.

## 2. Tuning in ticks

- [x] 2.1 Are durations tuned in seconds or ticks?

  Decision (Neil): ticks at 60 per second, as now.

  At a time scale of 1, coyote time and thrust must always last the same number of ticks, but adding up deltas can drift. Each duration is converted to a time half a tick away from a whole number of ticks, which gives the most margin there can be. Timers count down and run while above zero, so a duration of n ticks is n - 1/2 ticks long, and outlasts n ticks and not n + 1.

  That is easy to get wrong, as the first try showed, so the conversion and the tuning tick rate are shared (Neil). They are `Features.TicksToTime` and `Features.TuningTicksPerSecond`, placed beside the features they convert.

  The literal tick counts in tests and probes stay, because they are lengths to wait, not rates. The one rate among them is the engine's tick length, not the tuning rate.

## 3. Phase release leniency

- [x] 3.1 What does leniency do?

  While a phase is aimed, the last direction held still counts for a few ticks after it is let go of, and releasing phase within those ticks phases in that direction. The count includes the tick on which the direction is let go, so at 1, releasing both on the same tick phases. The feature is `PlayerPhaseReleaseTicks`, 4 by default. The value is to be checked by playing.
- [ ] 3.2 Letting go of a diagonal rarely lifts both keys on the same tick, and a stick passes neighbouring directions on its way back to the middle. So the phase may go in a direction next to the one meant, and leniency doesn't help there. This is open.
