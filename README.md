# Unnamed 2.5D Metroidvania

A metroidvania in low-resolution 3D, in the style of mid-1990s games. The player is a maintenance robot. Its job is to switch on all of a facility's defenses, and each defense switched on makes the world more dangerous. Gameplay emphasizes physics-based movement and physics puzzles.

This README is written for game developers, not players.

See
- [docs/designs/high-level-design.md](docs/designs/high-level-design.md) for more high-level details and a table of contents.
- [docs/designs/architecture.md](docs/designs/architecture.md) for tech details and directory structure, and links down to the docs of each part of the system.
- [AUTHORS.md](AUTHORS.md) for who made the game, and [ACKNOWLEDGEMENTS.md](ACKNOWLEDGEMENTS.md) for the tools, libraries and assets we use that others made, and the credits their licences ask for.

## Initial dev setup

Prerequisites:
- Windows
- Git with LFS extension to efficiently handle large binaries
  - Download Git from https://git-scm.com/, install
  - Download Git LFS from https://git-lfs.com/, install, run `git lfs install` in a command line once
- A GitHub account
- GitHub CLI
- .NET 10 SDK, version 10.0.400 or later (`global.json` rejects other major versions)
- If you want to edit the code, Visual Studio Code
- If you want to edit the map, version 1.5.3 of the [LDtk editor](https://ldtk.io/download/)
- If you want to edit models, Blender
- If you want to edit music, LMMS and ADLplug ([setup steps below](#setting-up-lmms))
- If you want to edit sounds, Audacity (`winget install Audacity.Audacity`)
- A parent directory to clone the repository into, **which must not contain spaces anywhere in its path** because Blender is dumb

Steps:
1. Open a terminal where `dotnet --list-sdks` lists a 10.0 version that is 10.0.400 or later.
2. Run `gh auth login`, and choose options to log in to GitHub.com, using HTTPS, with a web browser.
3. Change to some `<parent-directory>`.
4. Run `git clone https://github.com/therighttrousers/bodycheck.git`.
5. Run `cd bodycheck`.
6. Run `.\scripts\dev-setup.ps1`. (This will download large files into `tmp`. You can delete them.)
7. If you want to edit the code:
   - Run `code` to open a new VS Code window. (You can close the terminal after this.)
   - In VS Code, open the `<parent-directory>\bodycheck` directory.
   - Install the extensions recommended for this repository.
   - Press Ctrl+backtick to open a new terminal in VS Code.
8. Run `dotnet build && dotnet test` to build everything and run the tests.
9. Run `godot-editor.cmd` and press the `▶` button to launch the game.
10. If you want to edit the map:
    - Launch LDtk.
    - Open `<parent-directory>\bodycheck\game\levels\main.ldtk`.

## Common tasks

- Build everything: run `dotnet build`
- Run the unit tests: build, then run `dotnet test`
- Build and run the game: run `play.cmd` or double-click it in File Explorer
- Run the game from Godot's editor: double-click or run `godot-editor.cmd`, then press the `▶` button to build and run
- Get the latest `bodycheck` version: run `git pull`, then build and test

If `git pull` causes `dotnet build` to output many errors that end with `(are you missing an assembly reference?)`, that might mean this repo's Godot version has been upgraded. Try reinstalling it. (See below.)

## Less common tasks

- Reinstall Godot: close the editor and run `.\scripts\dev-setup.ps1`
- Upgrade to a new version of Godot: follow [docs/upgrading-godot.md](docs/upgrading-godot.md)
- Build for release (into the `.\build` directory): run `.\scripts\build-release.ps1`
- Fix "weird issues" with asset importing: close the editor, delete the `.\game\.godot\imported` directory, and reopen the editor
  - Example weird issue: CI fails because Godot updates `.import` files, but you can't reproduce it on your machine

## Godot editor

A pinned version of Godot is installed (by `dev-setup.ps1`) in the `Godot` directory of the repo root. Please don't use a different version of Godot to develop the game. To pass arguments to Godot itself, run `.\Godot\Godot.exe --path game <more-arguments> -- <game-arguments>`; otherwise you can just run `play.cmd` or `godot-editor.cmd`. The game starts at its title screen, unless Godot is told to start the play scene with `--scene res://scenes/play.tscn`. The game's arguments after `--` are for the play scene, so they need it.

Most day-to-day coding doesn't use Godot's editor much because the game world is programmatically generated from (tile-based) LDtk maps, and because agents are much better at writing code than using the editor. However, they can adeptly create and edit `project.godot` and `*.tscn` (scene) files. When they do, the Godot editor will prompt you to reload the project.

We primarily use the editor for
- Importing models and transforming them.
- Creating `AnimationTree` state machines.
- Starting the game with Godot's debug toolbar, which allows dynamically changing the timescale (pause, step, slow, fast).

## Controls

Game controls, by default. The options menu can remap them:
- Move/look:
  - Arrow keys
  - Gamepad left stick
  - Gamepad D-pad
- Look only: gamepad right stick
- Jump/phase/spawn/cross:
  - C/X/Z/V
  - Gamepad A/X/RT/LT (these are Xbox names; uses buttons in the same positions on other controllers)
- Interact: Space, or gamepad Y (the top face button)
- Map: Tab, or gamepad Back. Pauses the game and zooms out to show the whole world; press again to zoom back in.
- Pause: Escape, or gamepad Start. In the menu, goes back one screen, and from the first screen returns to the game or the map.

Hold the jump button to jump higher.

Phase goes through a robot, block or platform near the player. The target is the one in reach nearest the player or, when a direction is held, nearest a point offset from the player in that direction.

Holding phase with a target in reach, or coming within reach of one while holding it, slows the game to a pause, with arrows to aim with. Release phase while holding a direction to phase that way, or with no direction to cancel.

Debug controls:
- F1: toggle the camera debug overlay.
- F2: toggle display of original entity placement and control entities. Pass `--markers` after `--` to start with them on.
- F3: debug overlay on or off, with measurements for tuning and level design. Pass `--overlay` after `--` to start with it on.
- F4: collision shapes as wireframes, and contact points, on or off. Pass `--collisions` after `--` to start with them on.
- F5: read the worlds and configurations again, and restart the world, at the last save point the player activated.
- '[' and ']': previous or next configuration.
- ';' and "'": restart the world at the previous or next save point. Each world remembers its own save point.
- ',' and '.': previous or next world.

Rendering switches:
- 1: low resolution on or off
- 3: animations in steps or not
- 4: colour pass on or off
- 5: dither on or off. It starts off.
- 6: the palette, in place of the game, on or off
- 7 and 8: the dither's lightness spread, down and up
- 9 and 0: the dither's chroma spread, down and up
- '-': play the chosen signal fault again, a simulated fault in the VGA cable
- '=': choose the next signal fault, and play it
- '\\', held: the sustained signal fault of continuous damage, growing stronger the longer it is held

The window's title shows the rendering switches' state. The title is also printed to the console, since a game embedded in the editor shows no title.

## Worlds

The game's worlds are the worlds of `game/levels/main.ldtk`, made in [LDtk](https://ldtk.io/) with its multi-worlds on, so that they all share its layers and entities. By default, the game plays the world named in the saved game, or the first world if there is no save. To start in a particular one, pass its name after `--`:
`.\Godot\Godot.exe --path game --scene res://scenes/play.tscn -- Testing`. Put quotes around multi-word world names.

To make a new world for a puzzle, add a world to `main.ldtk` in LDtk. Save in LDtk, then press F5 in the game to play the change.

## Configurations

A configuration is a set of gameplay values to try, such as a stronger jump. Each is a JSONC file (JSON with comments) in `game/configurations/`, such as `slower-gameplay.jsonc`. A file names only the values it changes. The values and their defaults are the properties of `src/BodyCheck.Core/Features.cs`.

The game starts with the defaults, unless a configuration is named after `--` with `--configuration=`, for example `.\Godot\Godot.exe --path game --scene res://scenes/play.tscn -- --configuration=slower-gameplay`. '[' and ']' switch between configurations, and the window's title shows which one is playing.

To change a configuration, edit its file in any text editor, then press F5, or switch to it, to play the change. A mistake in a file is shown at the bottom of the window, and the game goes on without that file.

## Setting up LMMS

This project's original music is made using an emulated *Yamaha OPL3* chip, which in the 1990s provided FM music synthesis on the iconic *Sound Blaster Pro 2.0* sound card (and the ill-fated *AdLib Gold 1000*). To make and edit chiptunes, you'll need (download both now)
- LMMS v1.2.2, a digital audio workstation (https://github.com/LMMS/lmms/releases/download/v1.2.2/lmms-1.2.2-win64.exe)
- ADLplug v1.0.2 to emulate the OPL3 chip (https://github.com/jpcima/ADLplug/releases/download/v1.0.2/ADLplug-1.0.2-win64.7z)

Install and configure:
- Run the LMMS v1.2.2 installer, accept any defaults
- Create directory `C:\Program Files\VstPlugins`
  - LMMS's file format stores an absolute path to `ADLplug.dll`, so it has to be in the same directory on our machines (ugh)
- Double-click `ADLplug-1.0.2-win64.7z`, navigate to `ADLplug-1.0.2-win64\vst2` inside, copy `ADLplug.dll` (Ctrl+C), and paste it into `C:\Program Files\VstPlugins` (Ctrl+V)
- Configure LMMS paths for convenience
  - Open LMMS
  - Go to Edit -> Settings
  - Change "LMMS WORKING DIRECTORY" to `<parent-directory>\bodycheck\game\assets\`
  - Change other directories? (TODO: determine this)
