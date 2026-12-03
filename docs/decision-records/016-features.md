# 016: Features

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-10-20, work on issue #58, "Add a `Features` class to `BodyCheck.Core` to store feature toggles and values centrally". The issue names graphics settings, most of `PlayerTuning`, and other knobs scattered through the code that are worth changing at run time as things to store. A developer menu over everything in `Features` follows in another PR.

Goals:

- One place for the values that shape gameplay, so that configurations of them are easy to change and, eventually, to share.
- A way to reset them to their defaults, for tests now and for a menu option later (Neil).

Anti-goals: the developer menu, loading from or saving to JSON, and the metadata either of those needs, such as ranges and labels.

Tension: the design avoids second sources for state the engine holds. `Features` is meant to be the only source of what it holds, so it must not be copied into state that would then be out of date (Neil).

## 1. Where it lives

- [x] 1.1 Constraint: Core's root uses no subsystem, so a `Features` there can't hold a `PlayerTuning` or a `PhaseThrow`, which are in `Controllers`.

  Options:

  - (a) `Features` in the root holds plain values. `PlayerTuning`'s values move into it, and controllers read it.
  - (b) A subsystem that nothing else in Core uses, which pushes values into what uses them. It has cleaner layers, but more plumbing, and is not central.
  - (c) Change the rule.

  Decision (Neil): (a). What of `PlayerTuning` isn't a feature moves into `PlayerController`, and `PlayerTuning` is dropped, so it is no longer passed around. As it turned out, every value of `PlayerTuning` is a feature. `PhaseThrow` moves to the root with them.

## 2. Its shape

- [x] 2.1 A static global, or an instance passed down to what uses it?

  Decision (Neil): a static global, with a way to reset it to its defaults. Tests reset it in their fixtures, so a test may change features safely. A menu option will reset it later.
- [x] 2.2 How is it held and changed?

  Decision (Claude, agreed by Neil): an immutable record, `Features`, whose defaults are its properties' initializers, behind a static `Features.Current`. `Features.Set` replaces it and raises `Features.Changed`, and `Features.Reset` is `Set(new())`.

  The defaults are written once, and every change goes through one place. A test changes one value with a `with` expression. Loading from JSON will be reading a record and setting it. Properties are uniform, for reflection by the menu later.
- [x] 2.3 Do changes need telling?

  Decision (Neil): a single `Changed` event, even unused, because one line of code is shorter than a comment on how to add one. The event's doc comment says to avoid needing it by reading features where they are used, not deriving from them or caching them.

## 3. What goes in

- [x] 3.1 What may be a feature?

  Decision (Neil): simple values that are never derived from or cached elsewhere, because `Features` is the only source of truth, and reset must take effect without anything propagating it. For example, `BodyTuning.HalfSize` is not a feature: the collision shapes are built from it.

  Nuance (Claude, agreed by Neil): an action has to cache or derive from features, such as the jump's thrust ticks, counted from take-off, or the velocity given by `JumpSpeed`. That is state in flight, not a derived fact. It is fine for it to be out of date until the action ends, and a change takes effect at the next action.

  Phrasing (Neil, Claude): changes are eventually consistent, with a bound. What reads a feature sees the change at once, except an action in progress, which goes on with the values it started with. Bare eventual consistency would allow a cache that catches up later, which this rules out.
- [x] 3.2 Graphics settings?

  Decision (Neil): not now. They stay in `LookSwitches` and `ColorPass`.

  Rationale (Claude): first, every one of the graphics settings is derived into the engine or the GPU (the viewport's size, its anti-aliasing, the colour pass's uniforms), which is the propagation §3.1 rules out. Second, their lifecycle differs: they belong to a machine and a viewer. A shared gameplay configuration shouldn't change someone's anti-aliasing, and resetting gameplay to its defaults shouldn't turn the colour pass back on.
- [ ] 3.3 Open (Neil): graphics settings' lifecycle and persistence. Where do they live, how are they saved per machine, and do they get a record of their own with the same pattern?
- [x] 3.4 Other knobs?

  Decision (Neil): `Features` is for gameplay. `CameraRig`'s values, the slowdown to the phase pause, the controller's dead zone for directions and the debug toggles are not included. `BodyTuning` stays out too (Claude): its drag would qualify, but it is per kind of entity, beside values that are built into the engine's bodies.
- [x] 3.5 Robots' and platforms' tuning?

  They are simple gameplay values too, read each tick (Claude). Decision (Neil): they are features, since a playtester designing puzzles will want to change them. `RobotTuning` and `PlatformTuning` are dropped like `PlayerTuning`.
- [x] 3.6 Flat or nested?

  Decision (Claude, agreed by Neil): flat, so that a change is one `with` expression, not one nested in another. Robots' values are prefixed with `Robot` and platforms' values with `Platform`, because their names clash with the player's. Changed (Neil): the player's are prefixed with `Player` too, for uniformity.

Closed on 2026-10-20. Outcomes are in [architecture.md](../designs/architecture.md) and [progression.md](../designs/progression.md). Unresolved items are in architecture.md's open questions.
