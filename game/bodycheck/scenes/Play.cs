using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Camera;
using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Levels;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Debugging;
using BodyCheck.Dialogue;
using BodyCheck.Environments;
using BodyCheck.Hud;
using BodyCheck.Input;
using BodyCheck.Visuals;
using BodyCheck.Look;
using BodyCheck.Menus;
using BodyCheck.Modes;
using BodyCheck.Music;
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
/// the world, configuration, reload, new game, save point, F1, F2 and debug dialogue keys, and saves the game.
/// </summary>
/// <remarks>
/// <para>
/// The main scene is the title screen, so these arguments need Godot's <c>--scene res://scenes/play.tscn</c>, which
/// starts this scene instead. The command-line user arguments (after <c>--</c>) are:
/// </para>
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
/// is, at the world's current save point.</item>
/// <item>Ctrl+F5 starts a new game and saves it.</item>
/// <item><c>;</c> and <c>'</c> restart the world at the previous and next save point, in the order of the world's
/// levels.</item>
/// <item>F1 toggles the camera's debug drawing, and F2 the map markers, for the current world and each world loaded
/// after.</item>
/// <item>F3 and F4 toggle the debug overlay and the collisions. Their own classes handle these keys.</item>
/// <item>2 shows the debug dialogue.</item>
/// <item>Escape and Tab (gamepad Start and Back) open and close the menu and the map, which pause the game. The
/// game's keys stop while paused, but the camera and the debug overlays keep running. The menu's Return to Title switches to
/// the title screen, and closing the window quits.</item>
/// </list>
/// <para>
/// The worlds are those in the LDtk project, in its order. The game continues the save in the slot that the title
/// screen set in <see cref="UserState"/>, or starts a new game in the first world if there is no save. It saves each time a save point is activated, once no cutscene is
/// held, unless that save point was the last saved and it is within the save cooldown. The game is drawn in a <see cref="LowResViewportContainer"/> at low resolution, and the overlays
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

    private readonly RealTimeScheduler _realTimeScheduler = new();
    private readonly GameInput _input = new();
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
    /// <summary>The signal to the monitor, which shows faults when the player is damaged or respawned.</summary>
    private MonitorSignal _monitorSignal = null!;

    /// <summary>Whether the player was under continuous damage in the last frame.</summary>
    private bool _wasUnderContinuousDamage;
    private readonly LowResViewportContainer _worldView = new();
    private DebugOverlay _debugOverlay = null!;
    private readonly ErrorOverlay _errorOverlay = new();
    /// <summary>The pause menu, which is shown only in the menu mode.</summary>
    private readonly PauseMenu _pauseMenu = GD.Load<PackedScene>(PauseMenuPath).Instantiate<PauseMenu>();
    private const string PauseMenuPath = "res://assets/menus/pause_menu.tscn";
    private const string TitlePath = "res://scenes/title.tscn";
    private readonly DialogueBox _dialogueBox = new();
    private readonly Letterbox _letterbox = new();
    /// <summary>The heads-up display, which shows the fixed elements over the world, such as the save indicator.</summary>
    private readonly HeadsUpDisplay _hud = GD.Load<PackedScene>(HudPath).Instantiate<HeadsUpDisplay>();
    private const string HudPath = "res://assets/hud/hud.tscn";
    private CollisionDebug _collisions = null!;
    private bool _showMapMarkers;
    private bool _showCameraDebug;
    private CameraDebug _cameraDebug = null!;
    /// <summary>
    /// The game's state, which every built world is given. Only a new game (Ctrl+F5) or loading the save at the start
    /// replaces it. Switching worlds, reloading and cycling save points keep it.
    /// </summary>
    private GameState _gameState = new();
    private readonly SaveStore _saves = new(SaveStore.GameDirectory);
    /// <summary>
    /// Whether the game saves its state. It is false when a probe runs: a probe neither loads nor saves the game, so
    /// that it measures the same each time it runs.
    /// </summary>
    private bool _canSave;
    /// <summary>Whether the game is quitting, which wins over returning to the title screen.</summary>
    private bool _quitting;
    /// <summary>
    /// Whether the game is quitting or returning to the title screen. The play clock stays stopped, and losing focus
    /// opens no menu, from then on.
    /// </summary>
    private bool _leaving;
    /// <summary>
    /// How long, in seconds of game time, activating the save point of the last save saves nothing. A save point
    /// activated again soon after is likely just the player stepping in and out of its reach, so this stops the save
    /// indicator from spinning again and again. Activating another save point always saves.
    /// </summary>
    private const double SaveCooldown = 5;
    /// <summary>
    /// The save point of the last save, or null if there is none, and the world's game time at that save. Building a
    /// world sets it to the save point the world is built at and the world's start, so the activation that a player
    /// starting at a save point makes doesn't save the game that was just loaded.
    /// </summary>
    private (string? SavePointId, double Time) _lastSave;
    /// <summary>The event that waits for a physics tick on which it can happen, if any.</summary>
    private PrioritizedEvent _pendingEvent;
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
        // The scene that this one replaced, such as the title screen, leaves garbage whose finalizers could race the
        // loading of the world.
        Finalizers.RunPending();
        AddChild(_realTimeScheduler);
        // The input comes first, so that the children added below can read it.
        AddChild(_input);
        AddChild(_worldView);
        AddLook();
        _cameraRig = new CameraRig(_gameModeManager);
        _worldView.Viewport.AddChild(_cameraRig);
        _collisions = new CollisionDebug(_worldView, _input.Debug);
        AddChild(_collisions);
        _worldView.Viewport.AddChild(_phaseAimMarker);
        _worldView.Viewport.AddChild(_interactPrompt);
        _debugOverlay = new DebugOverlay(_input.Debug);
        AddChild(_debugOverlay);
        AddChild(_errorOverlay);
        _gameModeManager.Input = _input.Modes;
        AddChild(_gameModeManager);
        AddChild(new Muffler(_gameModeManager));

        _pauseMenu.Visible = false;
        _pauseMenu.ResumePressed += _gameModeManager.RequestMenu; // Not juiced: don't want to disorient
        _pauseMenu.ReturnToTitlePressed += () => _ = ReturnToTitle();
        _pauseMenu.SubmenuOpening += () => _monitorSignal.Play(MenuStyle.SubmenuOpeningFault);
        _pauseMenu.SubmenuClosing += () => _monitorSignal.Play(MenuStyle.SubmenuClosingFault);
        _worldView.Viewport.AddChild(_pauseMenu);
        // Closing the window quits through Quit.
        GetTree().AutoAcceptQuit = false;
        _worldView.Viewport.AddChild(_letterbox);
        _worldView.Viewport.AddChild(_hud);
        _dialogueBox.Input = _input.Dialogue;
        _worldView.Viewport.AddChild(_dialogueBox);
        EnableInput(_gameModeManager.GameMode, reading: true);
        // Each mode decides which input is read, and which overlays show. The letterbox shows bars only for a cutscene
        // that asks for them. Under the menu it is not shown, but its bars stay where they are, since the paused tree
        // stops the letterbox sliding. It is hidden in the map and ending map modes.
        _gameModeManager.GameModeChanged += modeState =>
        {
            RunPlayClock();
            EnableInput(modeState.Mode, reading: true);
            _pauseMenu.Visible = modeState.Mode == GameMode.Menu;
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

        // Saving is turned on here. A player that starts within reach of a save point activates it in the world's first
        // tick of triggers, but the save cooldown, which building the world sets, stops that from saving.
        _canSave = true;
        _gameState = LoadGame();
        RunPlayClock();
        // A world named on the command line wins over the one in the save.
        LoadWorld(Math.Max(IndexOf(_worlds.Select(world => world.Name), worldName ?? _gameState.WorldName), 0));
        // The player's input is set after the world loads, because LoadWorld copies the source from the world it
        // replaces.
        _world.PlayerController.UserInputSource = () => _input.PlayerInput;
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

        // Try to process the current pending event, if any.
        TryDie();
        TrySaveGame();

        // The key actions are checked in this order, and only the first one pressed runs. Each key matches only without
        // other modifiers, so Ctrl+F5 (new_game) doesn't also count as F5 (reload).

        if (Pressed("next_world"))
        {
            LoadWorld(_worldIndex + 1);
        }
        else if (Pressed("previous_world"))
        {
            LoadWorld(_worldIndex - 1);
        }
        else if (Pressed("next_configuration"))
        {
            SwitchConfiguration(_configurationIndex + 1);
        }
        else if (Pressed("previous_configuration"))
        {
            SwitchConfiguration(_configurationIndex - 1);
        }
        else if (Pressed("reload"))
        {
            Reload();
        }
        else if (Pressed("new_game"))
        {
            _gameState = new GameState();
            RunPlayClock();
            Reload();
            // A new game is saved at once, so that quitting straight after doesn't bring back the old game.
            if (_canSave)
            {
                SaveGameNoWait();
            }
        }
        else if (Pressed("next_save_point"))
        {
            CycleSavePoint(1);
        }
        else if (Pressed("previous_save_point"))
        {
            CycleSavePoint(-1);
        }
        else if (Pressed("camera_debug"))
        {
            _showCameraDebug = !_showCameraDebug;
            _cameraDebug.Visible = _showCameraDebug;
        }
        else if (Pressed("map_markers"))
        {
            _showMapMarkers = !_showMapMarkers;
            _world.MapMarkers.Visible = _showMapMarkers;
        }
        else if (Pressed("debug_dialogue"))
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
    /// The game's state is kept, and the player restarts at the world's current save point. The world and the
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

    /// <summary>Stops the music from following the world, so that it fades out as the scene leaves.</summary>
    public override void _ExitTree() => MusicDirector.Current.Unfollow();

    /// <summary>
    /// Shows the player's health on the HUD and continuous damage on the monitor's signal, and reports the tile under
    /// the mouse, each frame.
    /// </summary>
    public override void _Process(double delta)
    {
        Health health = _world.PlayerController.Health;
        bool underContinuousDamage = health.ContinuousDamageSources > 0;
        _hud.ShowHealth(health.Value, _gameState.Player.MaxHealth, health.ContinuousDamageSources);
        // The strength is set only under damage and when the damage stops, so that the look switches can show the
        // sustained fault at other times.
        if (underContinuousDamage || _wasUnderContinuousDamage)
        {
            _monitorSignal.SustainedStrength =
                underContinuousDamage ? SignalFault.SustainedStrengthAfter(health.ContinuousDamageTime) : 0;
        }
        _wasUnderContinuousDamage = underContinuousDamage;
        ReportMouseTile();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            _ = Quit();
        }
        // A probe runs with nothing that pauses for it, and the movie writer records at a fixed frame rate with no player
        // at the keys, so losing focus pauses neither.
        else if (what == NotificationApplicationFocusOut && !_leaving && !IsProbing() && !OS.HasFeature("movie"))
        {
            _gameModeManager.OpenMenu();
        }
    }

    /// <summary>Returns whether a probe has taken over the scene.</summary>
    private bool IsProbing()
    {
#if TOOLS
        return _probe is not null;
#else
        return false;
#endif
    }

    /// <summary>
    /// Plays the death's fault, and quits the game once the fault has latched, when the window is closed. The game reads
    /// no input meanwhile. Only the play time and the time of leaving are saved, because the save already stores the
    /// last save point.
    /// </summary>
    private async TickTask Quit()
    {
        _quitting = true;
        Leave();
        EnableInput(GameMode.Playing, reading: false);
        await _monitorSignal.Play(_realTimeScheduler.Tick, SignalFault.Death);
        Finalizers.RunPending();
        GetTree().Quit();
    }

    /// <summary>
    /// Plays the death's fault, and switches to the title screen once the fault has latched. The game reads no input
    /// meanwhile. Only the play time and the time of leaving are saved, because the save already stores the last save
    /// point.
    /// </summary>
    /// <remarks>
    /// Godot removes the current scene from the tree at once, so a change while the game's viewport is still passing on
    /// the press would leave the viewport handling input outside the tree. The task resumes on a later frame, after the
    /// press has been handled.
    /// </remarks>
    private async TickTask ReturnToTitle()
    {
        // Only the pause menu calls this, so the tree stays paused until the scene changes. With no input, the mode
        // can't change either, so nothing enables input again.
        EnableInput(_gameModeManager.GameMode, reading: false);
        Leave();
        await _monitorSignal.Play(_realTimeScheduler.Tick, SignalFault.Death);
        // Closing the window starts Quit even while input is off. Its fault replaces this one, which ends the wait.
        if (_quitting)
        {
            return;
        }
        // Stopping the world unwinds its scripts, so that what they hold, such as an entity that a reset has frozen, is
        // released. The director stops following first, so that a script's music cue gives way to silence and not to
        // the area's music.
        MusicDirector.Current.Unfollow();
        _world.StopAndQueueFree();
        GetTree().ChangeSceneToFile(TitlePath);
    }

    /// <summary>Reports the tile under the mouse, by casting the mouse's ray onto the plane at depth zero.</summary>
    private void ReportMouseTile()
    {
        // The ray is cut at the point where its depth is zero. The tile is the cell that contains that point.
        Vector2 mouse = _worldView.Viewport.GetMousePosition();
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
    /// state is populated from the world first, and the world is built at its current save point from that state. The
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
        // Each world has its own music cues, so that a script's cue can't outlive its world.
        var musicCues = new MusicCues();
        _world = WorldNode.Build(
            world,
            _gameState,
            _assets,
            savePointId: _gameState.GetSavePointId(world.Name),
            dialogue: _dialogueBox,
            scripts: new ScriptLibrary(_gameState, musicCues));
        _world.PlayerController.UserInputSource = old?.PlayerController.UserInputSource;
        // At a save point, the freeze gives the player time to see where they are. At the PlayerStart, the player runs
        // in from where the world starts it, so it isn't frozen.
        if (_world.CurrentSavePoint is not null)
        {
            _world.PlayerController.Freeze(Features.Current.PlayerLoadFreeze, Features.Current.PlayerLoadFreeze);
        }
        // The recovery hides the first frames of a world built at a save point, which are janky, such as robots in
        // T-poses. After a death, it continues the death's fault, wherever the world is built.
        if (_world.CurrentSavePoint is not null || _monitorSignal.IsLatched)
        {
            _monitorSignal.Play(SignalFault.Recovery);
        }
        _world.GameModeSource = () => _gameModeManager.GameMode;
        _world.MapMarkers.Visible = _showMapMarkers;
        _lastSave = (_world.CurrentSavePoint?.Id, _world.Tick.Time);
        // An activated save point is recorded in the game state, unless it is the save point of the last save and the
        // cooldown hasn't passed. It is saved at the first physics tick with no cutscene held, when saving is on.
        WorldNode built = _world;
        built.SavePointActivated += savePoint =>
        {
            // Don't preempt a higher-priority event.
            if (_pendingEvent > PrioritizedEvent.SaveGame)
            {
                return;
            }
            double now = built.Tick.Time;
            if (savePoint.Id == _lastSave.SavePointId && now - _lastSave.Time < SaveCooldown)
            {
                return;
            }
            _lastSave = (savePoint.Id, now);
            _gameState.SetSavePointId(world.Name, savePoint.Id);
            if (_canSave)
            {
                _pendingEvent = PrioritizedEvent.SaveGame;
            }
            ShowTitle();
        };
        built.PlayerDied += () =>
        {
            // Don't preempt a higher-priority event; join an ongoing Die.
            if (_pendingEvent > PrioritizedEvent.Die)
            {
                return;
            }
            _pendingEvent = PrioritizedEvent.Die;
            _monitorSignal.Play(SignalFault.Death);
        };
        built.PlayerDamaged += () => _monitorSignal.Play(SignalFault.Damage);
        // Spikes raise PlayerDamaged first, so this fault replaces the damage's.
        built.PlayerHazardRespawned += () => _monitorSignal.Play(SignalFault.HazardRespawn);
        // The look props belong only to the Look world.
        if (world.Name == LookWorldName)
        {
            _world.AddChild(new LookProps(_world.World.Size));
        }
        _world.AddChild(new EnvironmentMixer(world, () => _cameraRig.ViewCentre, () => _cameraRig.MapAmount));
        MusicDirector.Current.Follow(_world, musicCues, () => _cameraRig.ViewCentre);
        _world.AddChild(new MapShroud(_world, _gameState, () => _cameraRig.PlayView, () => _cameraRig.MapAmount));
        _worldView.Viewport.AddChild(_world);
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
    /// Moves to the save point <paramref name="step"/> places along from the current one, in the order of the world's
    /// levels, wrapping around. With no current save point, a step forward goes to the first and a step back to the
    /// last. A world without save points is left unchanged. Otherwise the current world is rebuilt with the
    /// game's state as it is. This doesn't reread the files, unlike <c>Reload</c>.
    /// </summary>
    /// <param name="step">The number of save points to move. It may be negative.</param>
    private void CycleSavePoint(int step)
    {
        EntityConfig.SavePoint[] savePoints = [.. _world.World.Controls.OfType<EntityConfig.SavePoint>()];
        if (savePoints.Length == 0)
        {
            return;
        }
        int current = IndexOf(savePoints.Select(savePoint => savePoint.Id), _world.CurrentSavePoint?.Id ?? "");
        if (current < 0 && step < 0)
        {
            current = 0;
        }
        _gameState.SetSavePointId(_world.World.Name, savePoints[Mathf.PosMod(current + step, savePoints.Length)].Id);
        LoadWorld(_worldIndex);
    }

    /// <summary>
    /// Starts again from the last save once a death is pending and its fault has stopped playing, so that what the
    /// player did since that save is undone. It reads the save slot again, as continuing a game does, and builds the save's world at its save point. A save not
    /// yet written is dropped. Without saving, as in a probe, it builds the current world again with the game's state
    /// as it is.
    /// </summary>
    private void TryDie()
    {
        if (_pendingEvent != PrioritizedEvent.Die || _monitorSignal.IsPlaying)
        {
            return;
        }
        _pendingEvent = PrioritizedEvent.None;
        if (!_canSave)
        {
            LoadWorld(_worldIndex);
            return;
        }
        // The play time carries over, because the player spent it, even though what they did is undone.
        PlayClock playClock = _gameState.PlayClock;
        _gameState = LoadGame();
        _gameState.PlayClock = playClock;
        LoadWorld(Math.Max(IndexOf(_worlds.Select(world => world.Name), _gameState.WorldName), 0));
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
            return _saves.Load(UserState.Current.SaveSlot) is SaveData save ? new GameState(save) : new GameState();
        }
        catch (System.IO.InvalidDataException e)
        {
            GD.PushError(e.Message);
            return new GameState();
        }
    }

    /// <summary>Saves the game if a save is pending and no cutscene is held.</summary>
    private void TrySaveGame()
    {
        // Wait until no cutscene is held - regard cutscene game state changes as atomic.
        if (_pendingEvent != PrioritizedEvent.SaveGame || _world.CutsceneOptions is not null)
        {
            return;
        }
        _pendingEvent = PrioritizedEvent.None;
        SaveGameNoWait();
    }

    /// <summary>
    /// Writes the game state to the save slot, and shows that it did in the HUD. If the write fails, it shows an error
    /// and the game goes on.
    /// </summary>
    private void SaveGameNoWait()
    {
        try
        {
            string? areaName = SaveRoom() is Room room ? AreaNames.ToSaved(room.Area) : null;
            _saves.Save(UserState.Current.SaveSlot, _gameState.ToSave(DateTimeOffset.Now, areaName));
            _hud.ShowSaved();
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The game can't be saved: {e.Message}");
        }
    }

    /// <summary>
    /// Returns the room that contains the world's current save point, or with none, the room that contains the player.
    /// A point on the edge between two rooms is in the first of them. Returns null if no room contains the point.
    /// </summary>
    private Room? SaveRoom()
    {
        Vector2 point = _world.CurrentSavePoint?.MapCenter ?? _world.Player.Position.ToVector2();
        return _world.World.RoomsNear(point, 0)
            .OrderBy(near => near.Distance)
            .Select(near => near.Room)
            .FirstOrDefault();
    }

    /// <summary>
    /// Runs the play clock in every mode but the menu, and stops it in the menu, so that play time doesn't count the
    /// time the menu is open. It stays stopped once the game is leaving.
    /// </summary>
    private void RunPlayClock() =>
        _gameState.PlayClock.IsRunning = !_leaving && _gameModeManager.GameMode != GameMode.Menu;

    /// <summary>
    /// Stops the play clock, and writes its play time and the current time into the slot's save, so that the time
    /// played since the last save point isn't lost. The rest of the save is unchanged, so the game still continues at
    /// the save point. A slot with no save, as before the first save point of a new game, gets none. If the save can't
    /// be read or written, it shows an error and writes nothing.
    /// </summary>
    private void Leave()
    {
        _leaving = true;
        RunPlayClock();
        if (!_canSave)
        {
            return;
        }
        try
        {
            if (_saves.Load(UserState.Current.SaveSlot) is SaveData save)
            {
                _saves.Save(
                    UserState.Current.SaveSlot,
                    save with { Saved = DateTimeOffset.Now, PlayTime = _gameState.PlayClock.PlayTime });
            }
        }
        catch (System.IO.InvalidDataException e)
        {
            GD.PushError(e.Message);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The play time can't be saved: {e.Message}");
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

    /// <summary>Shows the world, save point, configuration and look in the window's title.</summary>
    private void ShowTitle() => GetWindow().Title =
        $"Body Check: {_world.World.Name}{SavePointTitle()}, with {_configurations[_configurationIndex]} ({_look.Summary})";

    /// <summary>Describes the current save point for the title.</summary>
    /// <returns>
    /// The save point's position in the world, or an empty string if no save point is current, such as before the
    /// player starts at or activates one, or when the world has none.
    /// </returns>
    private string SavePointTitle()
    {
        EntityConfig.SavePoint[] savePoints = [.. _world.World.Controls.OfType<EntityConfig.SavePoint>()];
        int current = IndexOf(savePoints.Select(savePoint => savePoint.Id), _world.CurrentSavePoint?.Id ?? "");
        return current < 0 ? "" : $" at save point {current + 1} of {savePoints.Length}";
    }

    /// <summary>
    /// Adds the colour pass, the animation stepper, the monitor's signal, and the look switches, which change how the
    /// view looks.
    /// </summary>
    private void AddLook()
    {
        // The clear colour shows as the bars around the view when its aspect ratio doesn't match the window's.
        RenderingServer.SetDefaultClearColor(Colors.Black); // The bars around the view.

        var colorPass = new ColorPass();
        _worldView.Viewport.AddChild(colorPass);

        var animationStepper = new AnimationStepper();
        AddChild(animationStepper);

        _monitorSignal = new MonitorSignal(_worldView);
        AddChild(_monitorSignal);

        _look = new LookSwitches(_worldView, colorPass, animationStepper, _monitorSignal, _input.Debug);
        AddChild(_look);

        _look.Changed += ShowTitle;
    }

    /// <summary>
    /// Enables the input contexts that <paramref name="mode"/> reads: the player's while playing or phasing, the
    /// dialogue's in a cutscene, and the menu's in the menu. The map reads none of its own. The modes and debug
    /// contexts are enabled in every mode.
    /// </summary>
    /// <param name="mode">The mode whose contexts to enable.</param>
    /// <param name="reading">
    /// Whether the game reads input at all. If false, every context is disabled and the mouse doesn't reach the
    /// controls, such as while a fault plays before a change of scene.
    /// </param>
    private void EnableInput(GameMode mode, bool reading)
    {
        _input.Modes.Enabled = reading;
        _input.Debug.Enabled = reading;
        _input.Play.Enabled = reading && mode is GameMode.Playing or GameMode.SlowingForPhase or GameMode.Phasing;
        _input.Dialogue.Enabled = reading && mode == GameMode.Cutscene;
        _input.Menu.Enabled = reading && mode == GameMode.Menu;
        // The mouse reaches the controls directly, not through a context.
        _worldView.Viewport.GuiDisableInput = !reading;
    }

    /// <summary>Whether the debug context's action named <paramref name="action"/> was pressed on this tick.</summary>
    private bool Pressed(string action) => _input.Debug.Action(action).JustPressed;

    /// <summary>
    /// An event that waits for a physics tick on which it can happen. Only one waits at a time. A later member has a
    /// higher priority: an event replaces a pending event of lower priority, joins a pending event of its own kind, and
    /// is dropped while an event of higher priority is pending.
    /// </summary>
    enum PrioritizedEvent
    {
        None,
        /// <summary>
        /// A save point was activated and the game should be saved. Only an activation sets it, and only while
        /// saving is on. The save happens at the first physics tick with no cutscene held
        /// (<c>WorldNode.CutsceneOptions</c> is null).
        /// </summary>
        SaveGame,
        /// <summary>
        /// The player has died and the game should start again from the save. The world raises the death during
        /// its tick, and the monitor's signal plays <see cref="SignalFault.Death"/>. The world is replaced at the
        /// start of the first physics tick after that fault stops playing, not during the world's own tick.
        /// </summary>
        Die,
    }
}
