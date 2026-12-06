using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Camera;
using BodyCheck.Core;
using BodyCheck.Core.Levels;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Debugging;
using BodyCheck.Dialogue;
using BodyCheck.Environments;
using BodyCheck.Library;
using BodyCheck.Look;
using BodyCheck.Modes;
using BodyCheck.Overlays;
using BodyCheck.Scripts;
using BodyCheck.Shroud;
using BodyCheck.State;
#if TOOLS
using BodyCheck.Probes;
#endif

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The top-level scene of the game. It reads the levels and configurations, loads and switches between worlds, handles
/// the world, configuration, reload, new game, respawn, F1, F2 and debug dialogue keys, and saves the game.
/// </summary>
/// <remarks>
/// <para>The command-line user arguments (after <c>--</c>) are:</para>
/// <list type="bullet">
/// <item>A bare argument names the world to play, instead of the one in the save.</item>
/// <item><c>--configuration=&lt;name&gt;</c> picks a configuration.</item>
/// <item><c>--probe=&lt;name&gt;</c> runs that probe and quits. Only the editor's (<c>TOOLS</c>) build supports
/// it.</item>
/// <item><c>--overlay</c>, <c>--collisions</c>, <c>--camera</c> and <c>--markers</c> show the debug overlay, the
/// collisions, the camera debug, and the map markers of the <see cref="WorldNode"/>.</item>
/// </list>
/// <para>The keys are:</para>
/// <list type="bullet">
/// <item><c>,</c> and <c>.</c> load the previous and next world.</item>
/// <item><c>[</c> and <c>]</c> switch to the previous and next configuration, without restarting the world.</item>
/// <item>F5 rereads the LDtk project and the configuration list, and restarts the world with the game's state as it
/// is, at the world's current respawn.</item>
/// <item>Ctrl+F5 starts a new game and saves it.</item>
/// <item><c>;</c> and <c>'</c> restart the world at the previous and next respawn, in the order of the world's
/// levels.</item>
/// <item>F1 toggles the camera's debug drawing, and F2 the map markers, for the current world and each world loaded
/// after.</item>
/// <item>F3 and F4 toggle the debug overlay and the collisions. Their own classes handle these keys.</item>
/// <item>2 shows the debug dialogue.</item>
/// <item>Escape and Tab (gamepad Start and Back) open and close the menu and the map, which pause the game. The
/// game's keys stop while paused, but the camera and the debug overlays keep running.</item>
/// </list>
/// <para>
/// The worlds are those in the LDtk project, in its order. The game continues the save in its slot, or starts a new
/// game in the first world if there is no save. It saves when the current respawn changes (a save point), once no
/// cutscene is held. The game is drawn in a <see cref="WorldViewportContainer"/> at low resolution, and the overlays
/// over it at the window's full resolution. The <see cref="LookSwitches"/> change how the view looks. A configuration
/// sets the <see cref="Features"/>, and the defaults configuration is used unless one is named. An error in the levels
/// or a configuration file is shown, and play goes on with the old worlds or features.
/// </para>
/// </remarks>
public partial class Play : Node
{
    /// <summary>The LDtk file that contains every world.</summary>
    private const string LevelsPath = "res://levels/main.ldtk";
    /// <summary>The directory that contains the configuration files.</summary>
    private const string ConfigurationsDirectory = "res://configurations";
    private const string ConfigurationExtension = ".jsonc";
    /// <summary>
    /// The configuration that is always present, and that uses the built-in features. It is listed first.
    /// </summary>
    private const string DefaultConfiguration = "defaults";

    /// <summary>
    /// The name of the world for judging the rendering. <see cref="LookProps"/>, which adds turning shapes, is added to
    /// it.
    /// </summary>
    private const string LookWorldName = "Look";

    private readonly GameModeManager _gameModeManager = new();
    private readonly AssetLibrary _assets = new();
    /// <summary>
    /// The worlds in the levels file, in the order they are cycled through. If the file has never been read without
    /// error, this is one empty room. After a failed reread, it keeps the worlds from the last good read.
    /// </summary>
    private IReadOnlyList<World> _worlds = null!;
    /// <summary>The index in <see cref="_worlds"/> of the current world.</summary>
    private int _worldIndex;
    /// <summary>The configuration names, with <see cref="DefaultConfiguration"/> first and the rest sorted.</summary>
    private IReadOnlyList<string> _configurations = [DefaultConfiguration];
    /// <summary>The index in <see cref="_configurations"/> of the current configuration.</summary>
    private int _configurationIndex;
    /// <summary>The error from reading the levels file, or null if it read without error.</summary>
    private string? _levelsError;
    /// <summary>
    /// The error from the last attempt to switch configurations, or null if that attempt read without error. A failed
    /// switch leaves the current configuration in effect.
    /// </summary>
    private string? _configurationError;
    private WorldNode _world = null!;
    private CameraRig _cameraRig = null!;
    private LookSwitches _look = null!;
    private readonly WorldViewportContainer _worldView = new();
    private readonly DebugOverlay _debugOverlay = new();
    private readonly ErrorOverlay _errorOverlay = new();
    private readonly PauseMenuOverlay _pauseMenuOverlay = new();
    private readonly DialogueBox _dialogueBox = new();
    private readonly Letterbox _letterbox = new();
    private CollisionDebug _collisions = null!;
    private bool _showMapMarkers;
    private bool _showCameraDebug;
    private CameraDebug _cameraDebug = null!;
    /// <summary>
    /// The game's state, which every built world is given. Only a new game (Ctrl+F5) or loading the save at the start
    /// replaces it. Switching worlds, reloading and cycling respawns keep it.
    /// </summary>
    private GameState _gameState = new();
    private readonly SaveStore _saves = new(SaveStore.GameDirectory);
    private const string Slot = SaveStore.DefaultSlot;
    /// <summary>
    /// Whether the game saves its state. It is false when a probe runs: a probe neither loads nor saves the game, so
    /// that it measures the same each time it runs.
    /// </summary>
    private bool _saving;
    /// <summary>
    /// Whether a save point was reached and the game should be saved. Only a change of the current respawn sets it, and
    /// only while saving is on. The save happens at the first physics tick with no cutscene held
    /// (<c>WorldNode.CutsceneOptions</c> is null).
    /// </summary>
    private bool _savePending;
    private readonly PhaseAimMarker _phaseAimMarker = new();
    private readonly InteractPrompt _interactPrompt = new();
#if TOOLS
    private IProbe? _probe;
#endif

    /// <summary>
    /// Builds the scene's children, reads the command-line arguments, and loads the configuration and the world. With
    /// the <c>--probe</c> argument, it starts the probe in the editor's (<c>TOOLS</c>) build. Other builds print an
    /// error and quit with exit code -1.
    /// </summary>
    public override void _Ready()
    {
        // The input actions come first, because the children added below read them, such as GameModeManager (menu and
        // map) and DialogueBox (jump, move_up and move_down).
        AddInputActions();
        AddChild(_worldView);
        AddLook();
        _cameraRig = new CameraRig(_gameModeManager);
        _worldView.World.AddChild(_cameraRig);
        _collisions = new CollisionDebug(_worldView);
        AddChild(_collisions);
        _worldView.World.AddChild(_phaseAimMarker);
        _worldView.World.AddChild(_interactPrompt);
        AddChild(_debugOverlay);
        AddChild(_errorOverlay);
        AddChild(_gameModeManager);
        AddChild(new Muffler(_gameModeManager));

        _pauseMenuOverlay.Visible = false;
        _worldView.World.AddChild(_pauseMenuOverlay);
        _worldView.World.AddChild(_letterbox);
        _worldView.World.AddChild(_dialogueBox);
        // Each mode decides which overlays show. The letterbox shows bars only for a cutscene that asks for them. Under
        // the menu it is not shown, but its bars stay where they are, since the paused tree stops the letterbox
        // sliding. It is hidden in the map and ending map modes.
        _gameModeManager.GameModeChanged += modeState =>
        {
            _pauseMenuOverlay.Visible = modeState.Mode == GameMode.Menu;
            _interactPrompt.Visible = modeState.Mode == GameMode.Playing;
            _dialogueBox.Visible = modeState.Mode == GameMode.Cutscene;
            _letterbox.Shown = modeState is GameModeState.Cutscene state && state.Options.Letterbox;
            _letterbox.Visible = modeState.Mode is not (GameMode.Map or GameMode.EndingMap);
        };

        string? worldName = null;
        string? configurationName = null;
        string? probeName = null;
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--overlay")
            {
                _debugOverlay.Visible = true;
            }
            else if (arg == "--collisions")
            {
                _collisions.Visible = true;
            }
            else if (arg == "--camera")
            {
                _showCameraDebug = true;
            }
            else if (arg == "--markers")
            {
                _showMapMarkers = true;
            }
            else if (arg.StartsWith("--configuration="))
            {
                configurationName = arg["--configuration=".Length..];
            }
            else if (arg.StartsWith("--probe="))
            {
                probeName = arg["--probe=".Length..];
            }
            else
            {
                worldName = arg;
            }
        }

        // The files are read before the configuration is switched, because the configuration names come from them.
        ReadFiles();
        SwitchConfiguration(Math.Max(IndexOf(_configurations, configurationName), 0));

        // A probe takes over the scene and loads its own worlds, with saving off and the game's own input unused. Its
        // input comes from this node's physics tick, which stops while the game is paused. So the mode manager gets no
        // world, and starts no phase or cutscene that would pause the game.
        if (probeName is not null)
        {
#if TOOLS
            _probe = Probe.Start(probeName, world => LoadWorld(world));
            _gameModeManager.World = null;
            return;
#else
            GD.PrintErr("Error: --probe isn't supported in this build.");
            GetTree().Quit(-1);
            return;
#endif
        }

        // Saving is turned on here. Building a world sets its respawn without raising CurrentRespawnChanged, so loading
        // never marks a save pending.
        _saving = true;
        _gameState = LoadGame();
        // A world named on the command line wins over the one in the save.
        LoadWorld(Math.Max(IndexOf(_worlds.Select(world => world.Name), worldName ?? _gameState.WorldName), 0));
        // The player's input is set after the world loads, because LoadWorld copies the source from the world it
        // replaces.
        _world.PlayerController.UserInputSource = () => new PlayerInput(
            Input.GetAxis("move_left", "move_right"),
            Input.GetAxis("move_down", "move_up"),
            Input.IsActionPressed("jump"),
            Input.IsActionPressed("phase"),
            Input.IsActionPressed("spawn"));
    }

    /// <summary>
    /// Saves a pending save when no cutscene is held, and handles the scene's key actions. It runs before the world's
    /// own physics tick, because a parent is processed before its children. Each frame runs at most one key action:
    /// when several are pressed, the first in the order of the chain below runs and the rest are ignored. While a probe
    /// runs, this method only ticks the probe, and quits the game when the probe is done.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
#if TOOLS
        if (_probe is not null)
        {
            _probe.Tick((float)delta);
            if (_probe.Done)
            {
                GetTree().Quit();
            }
            return;
        }
#endif

        // The save waits until no cutscene is held, so that it never catches a cutscene's beat halfway.
        if (_savePending && _world.CutsceneOptions is null)
        {
            SaveGame();
        }

        // The key actions are checked in this order, and only the first one pressed runs. Each check uses exactMatch,
        // so a modified key doesn't count as the unmodified one: Ctrl+F5 (new_game) doesn't also trigger F5 (reload).

        if (Input.IsActionJustPressed("next_world", exactMatch: true))
        {
            LoadWorld(_worldIndex + 1);
        }
        else if (Input.IsActionJustPressed("previous_world", exactMatch: true))
        {
            LoadWorld(_worldIndex - 1);
        }
        else if (Input.IsActionJustPressed("next_configuration", exactMatch: true))
        {
            SwitchConfiguration(_configurationIndex + 1);
        }
        else if (Input.IsActionJustPressed("previous_configuration", exactMatch: true))
        {
            SwitchConfiguration(_configurationIndex - 1);
        }
        else if (Input.IsActionJustPressed("reload", exactMatch: true))
        {
            Reload();
        }
        else if (Input.IsActionJustPressed("new_game", exactMatch: true))
        {
            _gameState = new GameState();
            Reload();
            // A new game is saved at once, so that quitting straight after doesn't bring back the old game.
            if (_saving)
            {
                SaveGame();
            }
        }
        else if (Input.IsActionJustPressed("next_respawn", exactMatch: true))
        {
            CycleRespawn(1);
        }
        else if (Input.IsActionJustPressed("previous_respawn", exactMatch: true))
        {
            CycleRespawn(-1);
        }
        else if (Input.IsActionJustPressed("camera_debug", exactMatch: true))
        {
            _showCameraDebug = !_showCameraDebug;
            _cameraDebug.Visible = _showCameraDebug;
        }
        else if (Input.IsActionJustPressed("map_markers", exactMatch: true))
        {
            _showMapMarkers = !_showMapMarkers;
            _world.MapMarkers.Visible = _showMapMarkers;
        }
        else if (Input.IsActionJustPressed("debug_dialogue", exactMatch: true))
        {
            _ = ShowDebugDialogue();
        }
    }

    /// <summary>
    /// Shows the debug dialogue in the current world, as a level's <c>Dialogue</c> entity does: it requests a cutscene
    /// while it runs, and is queued after any dialogue already presented or waiting (see
    /// <c>DialogueRunner.Show</c>). The message is printed when the dialogue ends, unless the world is replaced
    /// first, which cancels it.
    /// </summary>
    private async TickTask ShowDebugDialogue()
    {
        await new DialogueRunner(_dialogueBox, _world, "debug", "start", []).Show(_world.Tick);
        GD.Print("The debug dialogue has ended.");
    }

    /// <summary>
    /// Reads the files again and reloads the current configuration and world, so that edits to the files take effect.
    /// The game's state is kept, and the player restarts at the world's current respawn. The world and the
    /// configuration are found again by name, ignoring case, and the first one is used if its name is gone.
    /// </summary>
    private void Reload()
    {
        // The names are kept before the files are read, because reading them can change the lists the indices refer to.
        string? worldName = _gameState.WorldName;
        string configurationName = _configurations[_configurationIndex];
        ReadFiles();
        // Set before the switch, so that after an error it still names this configuration, whose old features stay in
        // effect.
        _configurationIndex = Math.Max(IndexOf(_configurations, configurationName), 0);
        SwitchConfiguration(_configurationIndex);
        LoadWorld(Math.Max(IndexOf(_worlds.Select(world => world.Name), worldName), 0));
    }

    /// <summary>
    /// Reads the worlds and the names of the configurations. If the levels file can't be read, the error is shown and
    /// the worlds from the last good read are kept, so that a mistake made while editing a level leaves the game
    /// playable. An empty test room stands in only when no worlds have been read before.
    /// </summary>
    private void ReadFiles()
    {
        _levelsError = null;
        try
        {
            _worlds = LdtkReader.ReadWorlds(LevelsPath, ReadFile);
        }
        catch (Exception e) when (e is System.IO.IOException or System.IO.InvalidDataException)
        {
            GD.PushError(e.Message);
            _levelsError = e.Message;
            // The game needs at least one world, so an empty room stands in for the levels when none has been read.
            _worlds ??= [new World(TestRoomLibrary.EmptyFrame(20, 15))];
        }

        // The configuration names are the file names without their extension, with the default one first.
        _configurations = [
            DefaultConfiguration,
            .. DirAccess.GetFilesAt(ConfigurationsDirectory)
                .Where(file => file.EndsWith(ConfigurationExtension, StringComparison.OrdinalIgnoreCase))
                .Select(file => file[..^ConfigurationExtension.Length])
                .Order(StringComparer.OrdinalIgnoreCase),
        ];
        ShowErrors();
    }

    /// <summary>
    /// Makes the configuration at <paramref name="index"/> the current one, wrapping the index around the list. Index 0
    /// is the defaults, which are not read from a file. If the configuration file can't be read, the error is shown,
    /// and the index and the features stay as they were.
    /// </summary>
    /// <param name="index">
    /// The index in <see cref="_configurations"/>. It may be out of range, and wraps around.
    /// </param>
    private void SwitchConfiguration(int index)
    {
        index = Mathf.PosMod(index, _configurations.Count);
        string path = $"{ConfigurationsDirectory}/{_configurations[index]}{ConfigurationExtension}";
        try
        {
            Features.Set(index == 0 ? new Features() : Features.Read(path, ReadFile(path)));
            _configurationIndex = index;
            _configurationError = null;
        }
        catch (Exception e) when (e is System.IO.IOException or System.IO.InvalidDataException)
        {
            GD.PushError(e.Message);
            _configurationError = e.Message;
        }
        ShowErrors();
        // The title shows the configuration's name, so it is updated when the configuration changes. The world is null
        // only before the first load.
        if (_world is not null)
        {
            ShowTitle();
        }
    }

    /// <summary>Shows the levels and configuration errors that are set, if any.</summary>
    private void ShowErrors() =>
        _errorOverlay.ShowErrors([.. new[] { _levelsError, _configurationError }.OfType<string>()]);

    /// <summary>Finds the index of a name, ignoring case.</summary>
    /// <returns>The index of the name, or -1 if it isn't in <paramref name="names"/>.</returns>
    private static int IndexOf(IEnumerable<string> names, string? name) =>
        names.ToList().FindIndex(other => other.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Reports the tile under the mouse each frame.</summary>
    public override void _Process(double delta) => ReportMouseTile();

    /// <summary>Reports the tile under the mouse, by casting the mouse's ray onto the plane at depth zero.</summary>
    private void ReportMouseTile()
    {
        // The ray is cut at the point where its depth is zero. The tile is the cell that contains that point.
        Vector2 mouse = _worldView.World.GetMousePosition();
        Vector3 origin = _cameraRig.Camera.ProjectRayOrigin(mouse);
        Vector3 direction = _cameraRig.Camera.ProjectRayNormal(mouse);
        Vector3 point = origin + direction * (-origin.Z / direction.Z);
        Telemetry.Report(Metric.MouseTile, new Vector2I(Mathf.FloorToInt(point.X), Mathf.FloorToInt(point.Y)));
    }

    /// <summary>Loads the world at <paramref name="index"/>, wrapping the index around the list of worlds.</summary>
    /// <param name="index">The index in <see cref="_worlds"/>. It may be out of range, and wraps around.</param>
    private void LoadWorld(int index)
    {
        _worldIndex = Mathf.PosMod(index, _worlds.Count);
        LoadWorld(_worlds[_worldIndex]);
    }

    /// <summary>
    /// Builds <paramref name="world"/> as the current world and replaces the previous one. The new world's player keeps
    /// the input source of the previous one, and the map markers and camera debug keep their visibility. The game's
    /// state is populated from the world first, and the world is built at its current respawn from that state. The
    /// camera follows the new player.
    /// </summary>
    /// <param name="world">The world to build.</param>
    /// <returns>The built world node.</returns>
    private WorldNode LoadWorld(World world)
    {
        // The old world is kept so that its input source can be copied after the new world is built.
        WorldNode? old = _world;
        Telemetry.Reset();
        // The game state is populated from the world before the world is built, so the new world reads the state.
        _gameState.Populate(world);
        _gameState.WorldName = world.Name;
        _world = WorldNode.Build(
            world,
            _gameState,
            _assets,
            respawnId: _gameState.GetRespawnId(world.Name),
            dialogue: _dialogueBox,
            scripts: new ScriptLibrary());
        _world.PlayerController.UserInputSource = old?.PlayerController.UserInputSource;
        _world.GameModeSource = () => _gameModeManager.GameMode;
        _world.MapMarkers.Visible = _showMapMarkers;
        // A new respawn point is recorded in the game state. It is saved at the first physics tick with no cutscene
        // held, when saving is on.
        _world.CurrentRespawnChanged += respawn =>
        {
            _gameState.SetRespawnId(world.Name, respawn.Id);
            _savePending = _saving;
            ShowTitle();
        };
        // The look props belong only to the Look world.
        if (world.Name == LookWorldName)
        {
            _world.AddChild(new LookProps(_world.World.Size));
        }
        _world.AddChild(new EnvironmentMixer(world, () => _cameraRig.ViewCentre, () => _cameraRig.MapAmount));
        _world.AddChild(new MapShroud(_world, _gameState, () => _cameraRig.PlayView, () => _cameraRig.MapAmount));
        _worldView.World.AddChild(_world);
        _cameraRig.Follow(_world);
        _cameraDebug = new CameraDebug(_cameraRig.Framing!.Map) { Visible = _showCameraDebug };
        _world.AddChild(_cameraDebug);
        // The overlays and the mode manager are pointed at the new world only after it is in the tree.
        _gameModeManager.World = _world;
        _phaseAimMarker.World = _world;
        _interactPrompt.World = _world;
        _dialogueBox.World = _world;
        _dialogueBox.GameState = _gameState;
        ShowTitle();
        // The old world is freed last, so that the new world is complete before the old world's tasks unwind. The game
        // stays whole even if their cleanup throws.
        old?.StopAndQueueFree();
        return _world;
    }

    /// <summary>
    /// Moves to the respawn point <paramref name="step"/> places along from the current one, in the order of the
    /// world's levels, wrapping around. With no current respawn point, a step forward goes to the first and a step back
    /// to the last. A world without respawn points is left unchanged. Otherwise the current world is rebuilt with the
    /// game's state as it is. This doesn't reread the files, unlike <c>Reload</c>.
    /// </summary>
    /// <param name="step">The number of respawn points to move. It may be negative.</param>
    private void CycleRespawn(int step)
    {
        EntityConfig.Respawn[] respawns = [.. _world.World.Controls.OfType<EntityConfig.Respawn>()];
        if (respawns.Length == 0)
        {
            return;
        }
        int current = IndexOf(respawns.Select(respawn => respawn.Id), _world.CurrentRespawn?.Id ?? "");
        if (current < 0 && step < 0)
        {
            current = 0;
        }
        _gameState.SetRespawnId(_world.World.Name, respawns[Mathf.PosMod(current + step, respawns.Length)].Id);
        LoadWorld(_worldIndex);
    }

    /// <summary>
    /// Reads the game state from the save slot. An unreadable save is shown as an error, and <c>SaveStore.Load</c>
    /// moves that file aside, so the slot is left empty.
    /// </summary>
    /// <returns>The saved state, or a new state if there is no save or the save is invalid.</returns>
    private GameState LoadGame()
    {
        try
        {
            return _saves.Load(Slot) is SaveData save ? new GameState(save) : new GameState();
        }
        catch (System.IO.InvalidDataException e)
        {
            GD.PushError(e.Message);
            return new GameState();
        }
    }

    /// <summary>
    /// Writes the game state to the save slot. If the write fails, it shows an error and the game goes on.
    /// </summary>
    private void SaveGame()
    {
        // The pending flag is cleared first, so a failed write isn't retried every frame.
        _savePending = false;
        try
        {
            _saves.Save(Slot, _gameState.ToSave(DateTimeOffset.Now));
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The game can't be saved: {e.Message}");
        }
    }

    /// <summary>Reads the text of a file in the project's resources.</summary>
    /// <exception cref="System.IO.IOException">The file can't be opened.</exception>
    private static string ReadFile(string path)
    {
        using FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new System.IO.IOException($"Can't open {path}: {FileAccess.GetOpenError()}.");
        return file.GetAsText();
    }

    /// <summary>Shows the world, respawn, configuration and look in the window's title.</summary>
    private void ShowTitle() => GetWindow().Title =
        $"Body Check: {_world.World.Name}{RespawnTitle()}, with {_configurations[_configurationIndex]} ({_look.Summary})";

    /// <summary>Describes the current respawn point for the title.</summary>
    /// <returns>
    /// The respawn's position in the world, or an empty string if no respawn point is current, such as before the
    /// player starts at or comes near one, or when the world has none.
    /// </returns>
    private string RespawnTitle()
    {
        EntityConfig.Respawn[] respawns = [.. _world.World.Controls.OfType<EntityConfig.Respawn>()];
        int current = IndexOf(respawns.Select(respawn => respawn.Id), _world.CurrentRespawn?.Id ?? "");
        return current < 0 ? "" : $" at respawn {current + 1} of {respawns.Length}";
    }

    /// <summary>
    /// Adds the colour pass, the animation stepper, and the look switches, which change how the view looks.
    /// </summary>
    private void AddLook()
    {
        // The clear colour shows as the bars around the view when its aspect ratio doesn't match the window's.
        RenderingServer.SetDefaultClearColor(Colors.Black); // The bars around the view.

        var colorPass = new ColorPass();
        _worldView.World.AddChild(colorPass);

        var animationStepper = new AnimationStepper();
        AddChild(animationStepper);

        _look = new LookSwitches(_worldView, colorPass, animationStepper);
        AddChild(_look);

        _look.Changed += ShowTitle;
    }

    /// <summary>
    /// Registers the game's input actions, each with its keyboard and gamepad events. The actions are added in code so
    /// that they exist without a project input map.
    /// </summary>
    private static void AddInputActions()
    {
        AddAction("move_left",
            new InputEventKey { PhysicalKeycode = Key.A },
            new InputEventKey { PhysicalKeycode = Key.Left },
            new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = -1 },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadLeft });
        AddAction("move_right",
            new InputEventKey { PhysicalKeycode = Key.D },
            new InputEventKey { PhysicalKeycode = Key.Right },
            new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = 1 },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadRight });
        AddAction("move_up",
            new InputEventKey { PhysicalKeycode = Key.W },
            new InputEventKey { PhysicalKeycode = Key.Up },
            new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = -1 },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp });
        AddAction("move_down",
            new InputEventKey { PhysicalKeycode = Key.S },
            new InputEventKey { PhysicalKeycode = Key.Down },
            new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = 1 },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown });
        AddAction("jump",
            new InputEventKey { PhysicalKeycode = Key.J },
            new InputEventKey { PhysicalKeycode = Key.C },
            new InputEventJoypadButton { ButtonIndex = JoyButton.A });
        AddAction("phase",
            new InputEventKey { PhysicalKeycode = Key.K },
            new InputEventKey { PhysicalKeycode = Key.X },
            new InputEventJoypadButton { ButtonIndex = JoyButton.X });
        AddAction("spawn",
            new InputEventKey { PhysicalKeycode = Key.L },
            new InputEventKey { PhysicalKeycode = Key.Z },
            new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight });
        AddAction("menu",
            new InputEventKey { PhysicalKeycode = Key.Escape },
            new InputEventJoypadButton { ButtonIndex = JoyButton.Start });
        AddAction("map",
            new InputEventKey { PhysicalKeycode = Key.Tab },
            new InputEventJoypadButton { ButtonIndex = JoyButton.Back });
        AddAction("camera_debug", new InputEventKey { PhysicalKeycode = Key.F1 });
        AddAction("map_markers", new InputEventKey { PhysicalKeycode = Key.F2 });
        AddAction("debug_dialogue", new InputEventKey { PhysicalKeycode = Key.Key2 });
        AddAction("reload", new InputEventKey { PhysicalKeycode = Key.F5 });
        AddAction("new_game", new InputEventKey { PhysicalKeycode = Key.F5, CtrlPressed = true });
        AddAction("previous_configuration", new InputEventKey { PhysicalKeycode = Key.Bracketleft });
        AddAction("next_configuration", new InputEventKey { PhysicalKeycode = Key.Bracketright });
        AddAction("previous_respawn", new InputEventKey { PhysicalKeycode = Key.Semicolon });
        AddAction("next_respawn", new InputEventKey { PhysicalKeycode = Key.Apostrophe });
        AddAction("next_world", new InputEventKey { PhysicalKeycode = Key.Period });
        AddAction("previous_world", new InputEventKey { PhysicalKeycode = Key.Comma });
    }

    /// <summary>Adds an input action, with the given events that trigger it.</summary>
    /// <param name="name">The name of the action.</param>
    /// <param name="events">The events that trigger the action.</param>
    private static void AddAction(string name, params InputEvent[] events)
    {
        // The deadzone ignores small stick movements, so a loose stick doesn't move the player.
        InputMap.AddAction(name, deadzone: 0.2f);
        foreach (InputEvent e in events)
        {
            InputMap.ActionAddEvent(name, e);
        }
    }
}
