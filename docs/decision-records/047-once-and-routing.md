# 047: `Once`, and routing actions

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-05, issue #161, routing actions between control entities. Under `043 §1.1` and `§1.8`, a `Trigger`, a `Sequence` and a `Fanout` each have a field `Once`, and a `Trigger` runs on being touched or on `Default`.

Neil was asked what a `Once` that has started should do when asked again. He found that a `Once` trigger behaved differently depending on how it was reached, by touch or by `Default`, and proposed taking `Once` out of all three, as `043 §1.5` took steps out of `Trigger`.

Goals:

- Each kind of control entity does one thing (`043`'s goals).
- One rule for what an entity does when asked again, whatever asks.
- Persisted state in as few kinds as possible (`043 §1.9`).

Closed on 2026-11-05. Outcomes are in the architecture docs of `Entities`, `WorldData`, `Tasks`, `Scripts` and `Simulation`.

## 1. `Once`

- [x] 1.1 A `Trigger` responds to no action: only a touch sets it off (Neil). Nothing needed it to respond to `Default`. With no second way in, the only question is what it does when touched again while running: it runs nothing, as `043 §1.7` says. This supersedes the `Trigger`'s `Default` in `043 §1.1` and `§1.7`.
- [x] 1.2 `Once` is a kind of its own, not a field (Neil). On `Default`, it runs its `Action` on its `Target` the first time. Every `Default` gets that first run: one asked while it runs finishes when it does, and one asked after finishes at once. The `Once` field goes from `Trigger`, `Sequence` and `Fanout`, superseding `043 §1.8`. A trigger that should fire once targets a `Once`.

  Rationale: `Once` was about what asks, not what runs. Only a `Trigger` is asked again by itself, by touches; a `Sequence` or `Fanout` runs only when something asks it. As a kind, `Once` works in any route, such as a step of a `Sequence`, which the field couldn't. It is the only kind with state that saving must keep.

  Cost: there are two entities for every trigger that fires once, which in the first slice is every trigger. Neil expects `Once` to be used less than that suggests. He likes it visible on the map, so it may be placed out of its level's bounds, as the other control entities can.
- [x] 1.3 Proposed (Neil): a policy field on `Once` in LDtk, choosing between joining a run in progress and finishing at once. Dropped (Claude, agreed by Neil): the choice makes a difference only when something waits on the `Once` while another route has it running. Joining fits "finishes when that does", while finishing at once while running would disagree with finishing at once after. It is a field to add if something needs it.
- [ ] 1.4 When does a `Once` count as having run, for saving?

  Options: at the start, or at the end. A save in the middle of its run restarts from the game state (`043 §5.4`). If it counts at the start, such a save never finishes the run after a load, so the door of `Entrance` would never shut. If it counts at the end, the same save runs it again from the start, and a `Once` then has a third state, running, apart from having run.

  In memory it counts at the start, which item 1.2's rule gives. This is for the game state (issue #2).

## 2. Routing

- [x] 2.1 Re-entry policies (`043 §1.10`) are in `Tasks`, since nothing in them is about actions (Neil). The policies:

  - Join: for a touched `Trigger`. Nothing awaits a touched `Trigger`, so joining and ignoring are the same.
  - Once: for `Once`. It is join for ever.
  - Queue: nothing uses it yet, but something will. It is small (Neil).
  - Alongside: for `Sequence` and `Fanout`. It is not a policy, being the same as starting a run, and nothing chooses a policy at run time now that `Once` has no policy field (item 1.3) (Neil).
  - Ignore: waits for something that needs it.

  So that one `ReentrantTask` can serve several actions, it is given what starts a run with each request, not once (Neil). Actions that share a `ReentrantTask` count as runs of the same work, so with join, a door's `Close` asked while its `Open` runs would get the `Open`'s run (Claude).
- [x] 2.2 The interface for running an action is in `Entities`, beside `IController`, which extends it (`043 §3.2`). `Entities` then uses `Tasks`, a new dependency, with no cycle (Claude).

  The interface has a method for each action, each a default member that throws, instead of one method that takes the action. A target thus implements an action as a method of its own, such as `async TickTask Close(ITick tick)`, with no dispatch of its own (Neil). The one dispatch from `TriggerAction` to method is in `Scripts`, where a step runs (Neil). Since the actions are now method names, `On` and `Off` are renamed `TurnOn` and `TurnOff`, as verbs (Neil).
- [x] 2.3 `Scripts` uses `Entities` and `Tasks`, not `WorldData`. `Simulation` builds each runner from its configuration, with its steps resolved to what runs them, so that a runner holds no ids (Claude, agreed by Neil). Since there are no cycles, it builds each runner after its targets.
- [x] 2.4 So that the levels load and play, targets that can't run their action yet finish at once (Claude, agreed by Neil):

  - A `Dialogue`, until its runner (issue #166).
  - A `VerticalDoor`, until its controller (issue #163).
  - A `Respawn`, which becomes current by reach until respawns are made current by triggers (`043 §4.4`).
- [ ] 2.5 Cancelling a run in progress, such as a door's `Close` when asked to `Open` (Neil asked).

  .NET's pattern is a `CancellationToken` the method checks. Ours needs designing first (Claude). Questions for that design:

  - Does the run stop by checking a flag after each `await`, or by its `await` throwing, so that `finally` can clean up?
  - What does whatever awaits it see? This matters since a failed task fails the tick (`046 §1.6`), and .NET's cancelled tasks cancel what awaits them, which would stop a `Sequence` waiting on the door.
  - What puts right what the run left half done?

  To be designed with the first action that needs it.
