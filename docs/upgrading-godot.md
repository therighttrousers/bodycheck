# Upgrading Godot

How to upgrade the project to a new *minor* version of Godot. The next major upgrade, to version 5, is out of scope. The examples upgrade to 4.9.

## 1. Prepare

1. Create a branch.
2. Read Godot's migration guide, such as [Upgrading from Godot 4.8 to Godot 4.9](https://docs.godotengine.org/en/stable/tutorials/migrating/upgrading_to_godot_4.9.html), and note what affects us. For another version, change the number in the URL.

## 2. Read the changelog

Look for changes that require work, changes to test by hand, and new features that we could use. Use a mid-size model such as Sonnet for this to reduce costs.

The [interactive changelog](https://godotengine.github.io/godot-interactive-changelog/#4.9) lists every pull request in a version. It gets its data from one JSON file for each version, at `https://godotengine.github.io/godot-interactive-changelog/data/godotengine.godot.4.9.json`.

The `.json` changelog file is several megabytes, so the agent must filter it before reading it. Each entry of `pulls` has a `public_id` (the pull request's number), a `title`, a `group_name` (its area, such as `Physics`) and `labels`. For reference, the titles for 4.8 are about 35,000 tokens in total. Read them all, and pay close attention to pull requests labelled `breaks compat`. Read `architecture.md` docs to identify relevant changes, and search the code if necessary.

## 3. Install the new version

1. Close the Godot editor.
2. Change the version in all three places. NuGet package versions have three parts, so 4.9 is `4.9.0` in the project files.

   | File | What to change | Example |
   |---|---|---|
   | `scripts/dev-setup.ps1` | `$godotVersion` | `"4.9"` |
   | `game/BodyCheck.csproj` | the version of `Godot.NET.Sdk` | `4.9.0` |
   | `src/BodyCheck.Core/BodyCheck.Core.csproj` | the version of `Godot.SourceGenerators` | `4.9.0` |

3. Run `.\scripts\dev-setup.ps1`.
4. Run `dotnet build`, and fix any errors. Leave warnings for later.

## 4. Upgrade the project's files

1. Open the editor with `godot-editor.cmd`.
2. Run `Project > Tools > Upgrade Project Files...`.
3. Close the editor.
4. Discard the changes to the addons' scenes and resources:

   ```powershell
   git restore 'game/addons/*.tscn' 'game/addons/*.tres'
   ```

   The addons' editor scripts run while the editor saves their scenes, so the saved files contain state from your editor, such as the project's name and placeholder icons. This command leaves the changes to the addons' `.import` files, which we commit.
5. Review the other changes, including `project.godot` and the `.import` files. Commit them if they are benign.

## 5. Test by hand

Run `play.cmd`, and do some spot checks, such as

- Start a game from the title screen.
- Run, jump and phase, with the keyboard and with a gamepad.
- Talk to a character.
- Open the map and the pause menu.

Make sure to test whatever the migration guide and the changelog suggest might now behave differently, especially new engine features that overlap with something the game already does. For example, 4.8 added Alt+Enter as a fullscreen shortcut, but pressing it also pressed the focused button.

## 6. Finish

1. Run `dotnet build -p:CI=true` and `dotnet test`, and fix the warnings and the test failures.
2. Do the tasks that the migration guide and the changelog turned up.
3. Check whether the new version fixes anything that we work around, such as the [finalizer race](../game/bodycheck/tests/architecture.md).
4. Check whether our addons have releases for the new version.
5. Write a decision record, and update the version in the docs. Search for the old version number to find where.
6. Open a PR.
