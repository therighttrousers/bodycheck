# Body Check

Design docs and decision records are in [`docs/`](docs/AGENTS.md). Read that before implementing anything.

## AI agents

This repository doesn't favour any AI vendor, and `.gitignore` ignores every vendor's own configuration files and directories, such as `.claude/`, `CLAUDE.md`, `.cursor/` and `GEMINI.md`.

- **Put instructions for agents in `AGENTS.md` files**, the nearest one to what they're about, never in a vendor's file.
- **Put skills in `.agents/`.**

## Setup and running

- Run `.\scripts\dev-setup.ps1` before the first build. It installs Godot into `Godot/`, and `BodyCheck.Core` doesn't compile without the GodotSharp assembly it brings.
- Godot is `.\Godot\Godot.exe`, not on the PATH.
- Running the game from the command line doesn't build the C# code. Run `dotnet build` first.
- `dotnet test` runs all the tests, including the ones that run headless inside Godot.

## Acknowledgements

- **Keep [`ACKNOWLEDGEMENTS.md`](ACKNOWLEDGEMENTS.md) current.** In the same change that adopts a tool, adds a library, addon or package, or adds an asset made by someone else, add it there: its name, its author, a link to where it came from, its licence, and how we changed it if the licence asks. Remove its entry when we stop using it.

## Writing comments and docs

- **A doc comment is a contract.** Write it for someone who will use the type or member without reading its implementation: what they must do or supply, what they get in return and, for a reusable type, when to use it. Leave out what the signature states and how the code works.
- **An inline comment explains what the code can't:** why, or what must stay true. Most code needs none.
- **A doc states what is true now**, in the present tense, with each reason in the sentence that states its rule.
- **Write plain, standard English:**
  - One idea per sentence, in the active voice.
  - One name for each thing: the code's name, where it has one.
  - Don't drop words to shorten a sentence: "while no hold is open", not "while none is".
  - Use the standard technical term: "shortest path", not "best way".
  - Prefer a precise verb to a general one. These are overused here:
    - "hold": contain, store, own; or "is true", "is pressed"
    - "keep": store, retain, preserve, leave unchanged, continue
    - "go": belong in, move, run, be passed to
    - "ask": request, call, query, require
    - "say": state, specify, return, report
    - "take": receive, accept, require, last

    They are fine in their literal sense, such as a player who holds a button, or what a line of dialogue says.
- **Don't cite decision records in code.** A record is permanent, but a later one can supersede it, and a comment that cites it then goes stale. Where a comment needs the design behind the code, link the design doc that states it, which is kept current; otherwise explain in the comment itself.

For more on each of these, with examples, see the [prose guideline](.agents/skills/rewrite-prose/guideline.md).

## Architecture docs

The architecture is described by a tree of `architecture.md` files, one in each directory with parts of its own, starting at [`docs/designs/architecture.md`](docs/designs/architecture.md). Before changing code, read the docs from the root down to the directory you're changing.

Each is a design doc, in the format [`docs/designs/AGENTS.md`](docs/designs/AGENTS.md) gives, with these sections first:

- **What it is:** what the directory holds and what it is for, at a high level.
- **What it is not for:** what someone might be tempted to put here that belongs elsewhere, described by role, without naming where.

Then:

- **Its parts and how they relate:** a very short summary of each part, a sentence at most, linking the part's own doc; a Mermaid graph of which parts use which; and a line for each arrow saying what the use is for.
- **What belongs to this level itself:** the code at this level that isn't in a part, and anything that spans its parts, such as how they work together.

A doc doesn't describe how its directory relates to its siblings: that is its parent's job. Say each thing once, at the level it belongs to. Repeat it only as a more abstract summary at a higher level. Change a doc in the same change as the code it describes, and add one when a directory gains parts of its own.

## Subsystems in `BodyCheck.Core`

Core is split into subsystems, one per subdirectory of `src/BodyCheck.Core/`, each in a namespace that matches its directory (decision record 012). Read [Core's architecture doc](src/BodyCheck.Core/architecture.md) and the relevant subsystems' before adding code to Core.

- **No cycles.** If subsystem A uses B, B must not use A, directly or through others. The root uses no subsystem; every subsystem may use the root.
- **Keep references light.** A subsystem uses another through a few types, not throughout. Every reference is a `using` directive, so a new `using BodyCheck.Core.X;` in a subsystem is a new dependency: check it against the rules above and Core's dependency graph, and update the graph. Doc comments count too: a `<see cref>` into another subsystem is a reference.
- **The root is for shared things only:** utilities and constants that more than one subsystem, or the game, needs. Constants go in `Constants`.
- **Put code where its subsystem's `architecture.md` says it belongs.** If nowhere fits, or the code would need a dependency the rules forbid, stop and raise it with the user: the answer may be to change a boundary, move a type, or add a subsystem.
- **No empty subsystems.** Add a subsystem when there is code for it, with its `architecture.md`, and add it to Core's.

## Parts of the game's code

All of the game's code is in `game/bodycheck/`, split into parts in the same way, one per subdirectory, each in the namespace `BodyCheck.` and the directory's name in Pascal case, such as `BodyCheck.Look` for `game/bodycheck/look/`. Read [the game's code's architecture doc](game/bodycheck/architecture.md) and the relevant parts' before adding code to the game.

- **The rules for Core's subsystems hold for the game's parts**, with `BodyCheck` as the root: no cycles, light references, shared things only in the root, code where its part's doc says, and no empty parts.
- **Directories are lowercase**, as Godot's are, and the namespaces are their Pascal case.
- **No scenes in `game/bodycheck/`.** A top-level scene, one that Godot switches between, goes in `game/scenes/`, named for its script in `game/bodycheck/scenes/` in snake case. Every other scene goes in `game/assets/`, beside what it is made of.

## Git

- `main` is protected: nothing can be pushed to it directly. Changes go through a PR, and CI must pass on the PR's branch.
- PRs are squash-merged, so a branch's commits can be messy if they need to be. The PR's title and description become the commit message on `main`.
- A pre-commit hook runs `dotnet format` on the staged `.cs` files.

## CI

CI runs on every PR branch, on Windows, in three parallel jobs:

- **Build and test:** runs `scripts\dev-setup.ps1`, then `dotnet build` and `dotnet test`, in Debug.
- **Export release:** runs `scripts\dev-setup.ps1`, then `scripts\build-release.ps1`.
- **Check formatting:** runs `dotnet format --verify-no-changes` over every file, not only those the pre-commit hook saw.

The first two jobs also fail if they change any file in the repository. Commit what Godot generates, such as the `.uid` file for a new script, and keep the order in which the Godot editor writes `project.godot`.

CI uses the .NET SDK that is already on GitHub's runner, because downloading one is slow. `global.json` states which SDKs are accepted. An update of the runner can therefore change what the analyzers and `dotnet format` report.
