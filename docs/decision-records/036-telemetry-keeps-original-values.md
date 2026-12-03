# 036: Telemetry keeps the values reported to it

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

This record arose on 2026-10-30 from issue #109. Telemetry turned every value into a pair of floats with a kind (`008 §1.2`). That has already caused a bug: a `ulong` was cast to a `float` where an `int` was meant, so `GetInt` always returned null, and nothing said so.

Goals:

- A value comes back as what was reported.
- A read that can't work fails loudly.
- Code that reads telemetry is easy to write.

The record was closed on 2026-10-30. Outcomes are in [architecture.md](../designs/architecture.md).

## 1. What telemetry stores

- [x] 1.1 Each metric stores the value reported for it, as an `object?`, instead of a kind and a pair of floats. One generic `Report<T>`, for any value type, replaces the overload per type. Decision (Neil, #109).
- [x] 1.2 Cost.

  Reporting now boxes each value, which is a few small allocations a tick. Before, it stored the value in place (`008 §1.2`).

  Decision (Claude): accept the cost. Rationale: it is negligible, and avoiding it would require a generic slot for each metric, which is more code than the kinds it replaces.

## 2. Reading

- [x] 2.1 What does a read do when it can't return a value?

  `008 §1.2` returned null for a metric that hadn't been reported, and for one reported as another type. Returning null is what hid the bug, and it made every reader deal with null.

  Decision (Neil): the read throws. "I'm not a big fan of silent failures", and code that uses telemetry is easier to write. So `Get<T>(metric)` returns a `T`, not a `T?`.
- [x] 2.2 Metrics that may not have been reported yet.

  The debug overlay reads them from the first frame, so throwing there would crash it.

  Decision (Claude): `Get(metric, fallback)` returns the fallback if nothing has been reported. It still throws on the wrong type, so `Get(Metric.GroundSpeed, 0)`, an `int` for a `float` metric, fails loudly.
- [x] 2.3 The non-generic `Get(metric)` returns the `object?`. It is for code that accepts any type: the overlay's list of the remaining metrics, which shows `?` for a value it has no format for or that hasn't been reported.

## 3. Corner correction time

- [x] 3.1 `CornerCorrectionTime` is in seconds, not milliseconds, because telemetry prefers the game's equivalents of SI units (`008 §1.2`) (Neil).
