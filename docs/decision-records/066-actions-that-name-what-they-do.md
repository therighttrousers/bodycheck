# 066: Actions that name what they do

Status: closed.

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-23, while planning `065 §1.6`, Neil decided that a `Once` responds to `TurnOn`, `TurnOff` and `ToggleOnOff`, as a trigger does, so that a route can arm it again. Routes reach a `Once` by `Default`. `043 §1.4` lets `Default` be accepted only by a kind that responds to nothing else, so that `Default` never stands for one of several actions. With that decision, a `Once` would break the rule.

## 1. Actions

- [x] 1.1 What does a `Once` respond to?

  Options (Claude):

  - (a) an exception to `043 §1.4` for a `Once`;
  - (b) a new action to run it, such as `SetOff`, in place of `Default` for a `Once` alone;
  - (c) no switching for a `Once`.

  Neil said to get rid of `Default`, and give each kind that responds to it an action that names what it does.

  Decision (Neil): do so, in a PR of its own, before `065`'s game state that outlives worlds. It supersedes `043 §1.4`, which has nothing left to protect once no action stands for whatever its target does.
- [x] 1.2 The actions.

  Decision (Neil, as Claude laid out):

  - `Run` is the action for a `Script`, a `Sequence`, a `Fanout` and a `Once`.
  - `Present` is the action for a `Dialogue`.
  - A `Respawn` responds to no action until something needs one.

  A `Respawn` had responded to `Default` and did nothing, since it becomes current when the player comes near it.

  Every action names what it requests, so a route reads as what it does, such as a sequence that presents a dialogue and then closes a door. The cost is more words for level designers. A wrong word is an error that the reader reports, with where it is, as before.
- [x] 1.3 The levels.

  Neil changed LDtk's `TriggerAction` enum, replacing `Default` with `Run` and `Present`, and changed every route that used it, all by hand. No `Action` field has a default value any more.
- [x] 1.4 What was built (Claude).

  `IActionTarget.Default` became `Run` and `Present`, and each runner implements the one it responds to. The test of `043 §1.4`'s rule was removed with the rule. A test whose triggers ran a `Respawn`, as a target that did nothing, runs a script that does nothing instead.
