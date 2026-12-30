using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Camera;
using BodyCheck.Content;
using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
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
/// <item>Escape and Tab (gamepad Start and Back) open the menu and the map, which pause the game. Tab closes the map
/// again, and Escape goes back one screen in the menu. The game's keys stop while paused, but the camera and the debug
/// overlays keep running. The menu's Return to Title switches to the title screen, and closing the window quits.</item>
/// </list>
/// <para>
/// The worlds are those in the LDtk project, in its order. The game continues the save in the slot that the title
/// screen set in <see cref="UserState"/>, or starts a new game in the first world if there is no save. It saves each
/// time a save point is activated, once no cutscene is held, unless that save point was the last saved and it is within
/// the save cooldown. The game is drawn in a <see cref="GameView"/>, and the debug overlays over it at the window's
/// full resolution. The <see cref="LookSwitches"/> change how the view looks. A configuration sets the
/// <see cref="Features"/>, and the defaults configuration is used unless one is named. An error in the levels or a
/// configuration file is shown, and play goes on with the old worlds or features.
/// </para>
/// </remarks>
public partial class Play : Node
{
    private readonly GameInput _input = new();
    private readonly GameView _view = new();
    private readonly SceneExit _exit;
    private readonly GameModeManager _gameModeManager = new();
    private readonly AssetLibrary _assets = new();
    private readonly WorldList _worlds = new();
    private readonly ConfigurationList _configurations = new();
    private WorldNode _world = null!;
    private CameraRig _cameraRig = null!;
    private LookSwitches _look = null!;
    /// <summary>Whether the player was under continuous damage in the last frame.</summary>
    private bool _wasUnderContinuousDamage;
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
    /// <summary>The save of the game being played, in the slot that is current when the scene starts.</summary>
    private SavedGame _savedGame = null!;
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
    private InteractPrompt _interactPrompt = null!;
    /// <summary>
    /// The scene's keys, with what each does. When several are pressed on one tick, only the first in this order acts.
    /// </summary>
    private readonly (InputAction Action, Action Act)[] _keys;
#if TOOLS
    /// <summary>The probe that has taken over the scene, if any. The game is then neither loaded nor saved.</summary>
    private IProbe? _probe;
#endif

    public Play()
    {
        _exit = new SceneExit(_input, _view);
        // Each key matches only without other modifiers, so Ctrl+F5 (new_game) doesn't also count as F5 (reload).
        _keys =
        [
            (_input.Debug.Action("next_world"), () => LoadWorld(_worlds.Step(1))),
            (_input.Debug.Action("previous_world"), () => LoadWorld(_worlds.Step(-1))),
            (_input.Debug.Action("next_configuration"), () => StepConfiguration(1)),
            (_input.Debug.Action("previous_configuration"), () => StepConfiguration(-1)),
            (_input.Debug.Action("reload"), Reload),
            (_input.Debug.Action("new_game"), StartNewGame),
            (_input.Debug.Action("next_save_point"), () => CycleSavePoint(1)),
            (_input.Debug.Action("previous_save_point"), () => CycleSavePoint(-1)),
            (_input.Debug.Action("camera_debug"), ToggleCameraDebug),
            (_input.Debug.Action("map_markers"), ToggleMapMarkers),
            (_input.Debug.Action("debug_dialogue"), () => _ = ShowDebugDialogue()),
        ];
    }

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
        _savedGame = new SavedGame(new SaveStore(SaveStore.GameDirectory), UserState.Current.SaveSlot);
        // The input comes first, so that the children added below can read it.
        AddChild(_input);
        AddChild(_view);
        AddLook();
        _exit.Leaving += SavePlayTime;
        AddChild(_exit);
        _cameraRig = new CameraRig(_gameModeManager);
        _view.Viewport.AddChild(_cameraRig);
        _collisions = new CollisionDebug(_view, _input.Debug);
        AddChild(_collisions);
        _view.Viewport.AddChild(_phaseAimMarker);
        _interactPrompt = new InteractPrompt(_input);
        _view.Viewport.AddChild(_interactPrompt);
        _debugOverlay = new DebugOverlay(_input.Debug);
        AddChild(_debugOverlay);
        AddChild(_errorOverlay);
        _gameModeManager.Input = _input.Modes;
        AddChild(_gameModeManager);
        AddChild(new Muffler(_gameModeManager));
        AddChild(new ShaderClock());

        _pauseMenu.Visible = false;
        _pauseMenu.GameStateSource = () => _gameState;
        _pauseMenu.Input = _input;
        _pauseMenu.ResumePressed += _gameModeManager.CloseMenu; // Not juiced: don't want to disorient
        _pauseMenu.ReturnToTitlePressed += ReturnToTitle;
        _pauseMenu.SubmenuOpening += () => _view.MonitorSignal.Play(MenuStyle.SubmenuOpeningFault);
        _pauseMenu.SubmenuClosing += () => _view.MonitorSignal.Play(MenuStyle.SubmenuClosingFault);
        _view.Viewport.AddChild(_pauseMenu);
        _view.Viewport.AddChild(_letterbox);
        _view.Viewport.AddChild(_hud);
        _dialogueBox.Input = _input;
        _view.Viewport.AddChild(_dialogueBox);
        EnableInput(_gameModeManager.GameMode);
        // The modes decide which input is read, and which overlays show. The letterbox shows bars only for a cutscene that
        // asks for them, and is hidden while the map is open or closing. The cutscene and the map count under the menu
        // too. The paused tree stops the bars sliding.
        _gameModeManager.GameModeChanged += () =>
        {
            GameMode mode = _gameModeManager.GameMode;
            IReadOnlyList<GameModeState> states = _gameModeManager.ModeStates;
            RunPlayClock();
            EnableInput(mode);
            _pauseMenu.Visible = mode == GameMode.Menu;
            _interactPrompt.Visible = mode == GameMode.Playing;
            _dialogueBox.Visible = mode == GameMode.Cutscene;
            _letterbox.Shown = states[0] is GameModeState.Cutscene { Options.Letterbox: true };
            _letterbox.Visible = !states.Any(state => state.Mode is GameMode.Map or GameMode.EndingMap);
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
        ReadContent(configurationName);

        // A probe takes over the scene and loads its own worlds, with the game's own input unused. Its input comes from
        // this node's physics tick, which stops while the game is paused. So the mode manager gets no world, and starts
        // no phase or cutscene that would pause the game.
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

        _gameState = _savedGame.Load();
        RunPlayClock();
        // A world named on the command line wins over the one in the save.
        LoadWorld(_worlds.Select(worldName ?? _gameState.WorldName));
        // The player's input is set after the world loads, because LoadWorld copies the source from the world it
        // replaces.
        _world.PlayerController.UserInputSource = () => _input.PlayerInput;
    }

    /// <summary>
    /// Saves a pending save when no cutscene is held, and handles the scene's key actions. It runs before the world's
    /// own physics tick, because a parent is processed before its children. While a probe runs, this method only ticks
    /// the probe, and quits the game when the probe is done.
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

        _keys.FirstOrDefault(key => key.Action.JustPressed).Act?.Invoke();
    }

    /// <summary>Starts a new game in the first world, and saves it over the slot's save.</summary>
    private void StartNewGame()
    {
        _gameState = new GameState();
        RunPlayClock();
        Reload();
        // Saved at once, so that quitting straight after doesn't bring back the old game.
        SaveGameNoWait();
    }

    /// <summary>Shows or hides the camera's debug drawing, in this world and those loaded after it.</summary>
    private void ToggleCameraDebug()
    {
        _showCameraDebug = !_showCameraDebug;
        _cameraDebug.Visible = _showCameraDebug;
    }

    /// <summary>Shows or hides the map markers, in this world and those loaded after it.</summary>
    private void ToggleMapMarkers()
    {
        _showMapMarkers = !_showMapMarkers;
        _world.MapMarkers.Visible = _showMapMarkers;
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
        ReadContent(_configurations.Current);
        LoadWorld(_worlds.Select(_gameState.WorldName));
    }

    /// <summary>
    /// Reads the worlds and the names of the configurations, puts the configuration named
    /// <paramref name="configurationName"/> into effect, or the defaults if there is none of that name, and shows any
    /// errors.
    /// </summary>
    private void ReadContent(string? configurationName)
    {
        _worlds.Read();
        _configurations.ReadNames();
        _configurations.Switch(configurationName);
        ShowErrors();
    }

    /// <summary>Switches to the configuration <paramref name="count"/> places after the current one.</summary>
    private void StepConfiguration(int count)
    {
        _configurations.Step(count);
        ShowErrors();
        ShowTitle();
    }

    /// <summary>Shows the errors of the last reads of the levels and the configuration, if any.</summary>
    private void ShowErrors() =>
        _errorOverlay.ShowErrors([.. new[] { _worlds.Error, _configurations.Error }.OfType<string>()]);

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
            _view.MonitorSignal.SustainedStrength =
                underContinuousDamage ? SignalFault.SustainedStrengthAfter(health.ContinuousDamageTime) : 0;
        }
        _wasUnderContinuousDamage = underContinuousDamage;
        ReportMouseTile();
    }

    public override void _Notification(int what)
    {
        // A probe runs with nothing that pauses for it, and the movie writer records at a fixed frame rate with no player
        // at the keys, so losing focus pauses neither.
        if (what == NotificationApplicationFocusOut && !_exit.IsLeaving && !IsProbing() && !OS.HasFeature("movie"))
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

    /// <summary>Leaves for the title screen, and stops the world just before the scene changes.</summary>
    private void ReturnToTitle() => _exit.ChangeScene(TitlePath, () =>
    {
        // Stopping the world unwinds its scripts, so that what they hold, such as an entity that a reset has frozen, is
        // released. The director stops following first, so that a script's music cue gives way to silence and not to
        // the area's music.
        MusicDirector.Current.Unfollow();
        _world.StopAndQueueFree();
    });

    /// <summary>Reports the tile under the mouse, by casting the mouse's ray onto the plane at depth zero.</summary>
    private void ReportMouseTile()
    {
        // The ray is cut at the point where its depth is zero. The tile is the cell that contains that point.
        Vector2 mouse = _view.Viewport.GetMousePosition();
        Vector3 origin = _cameraRig.Camera.ProjectRayOrigin(mouse);
        Vector3 direction = _cameraRig.Camera.ProjectRayNormal(mouse);
        Vector3 point = origin + direction * (-origin.Z / direction.Z);
        Telemetry.Report(Metric.MouseTile, new Vector2I(Mathf.FloorToInt(point.X), Mathf.FloorToInt(point.Y)));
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
        if (_world.CurrentSavePoint is not null || _view.MonitorSignal.IsLatched)
        {
            _view.MonitorSignal.Play(SignalFault.Recovery);
        }
        _world.GameModeSource = () => _gameModeManager.GameMode;
        _world.MapMarkers.Visible = _showMapMarkers;
        _lastSave = (_world.CurrentSavePoint?.Id, _world.Tick.Time);
        // An activated save point is recorded in the game state, unless it is the save point of the last save and the
        // cooldown hasn't passed. It is saved at the first physics tick with no cutscene held.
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
            _pendingEvent = PrioritizedEvent.SaveGame;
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
            _view.MonitorSignal.Play(SignalFault.Death);
        };
        built.PlayerDamaged += () => _view.MonitorSignal.Play(SignalFault.Damage);
        // Spikes raise PlayerDamaged first, so this fault replaces the damage's.
        built.PlayerHazardRespawned += () => _view.MonitorSignal.Play(SignalFault.HazardRespawn);
        var spaceWarp = new SpaceWarp();
        _world.AddChild(spaceWarp);
        built.PlayerController.PhaseThrown +=
            (player, target) => spaceWarp.Pluck(SpacePluck.PhaseThrow, player, target);
        // Both cues are raised after the move, so each pluck is where the body appeared.
        built.PlayerBlock.CueRaised += cue =>
        {
            if (cue == EntityCue.Spawned)
            {
                spaceWarp.Pluck(SpacePluck.BlockSpawn, built.PlayerBlock.Position, built.PlayerBlock.Position);
            }
        };
        built.Player.CueRaised += cue =>
        {
            if (cue == EntityCue.Crossed)
            {
                spaceWarp.Pluck(SpacePluck.Crossing, built.Player.Position, built.Player.Position);
            }
        };
        _world.AddChild(new EnvironmentMixer(world, _assets, () => _cameraRig.ViewCentre, () => _cameraRig.MapAmount));
        MusicDirector.Current.Follow(_world, musicCues, () => _cameraRig.ViewCentre);
        _world.AddChild(new MapShroud(_world, _gameState, () => _cameraRig.PlayView, () => _cameraRig.MapAmount));
        _world.AddChild(new SeeThrough(_world, _assets.FrontTileMaterials, () => _cameraRig.MapAmount));
        _world.AddChild(new StripDarkening(_world, _assets, () => _cameraRig.MapAmount));
        // The old world is stopped before the new one enters the tree, which places the new world's entities. Otherwise,
        // they would collide with the old world's. It is stopped only once the new world is built, so that a world that
        // fails to build leaves the old one running.
        old?.StopAndQueueFree();
        _view.Viewport.AddChild(_world);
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
        ControlConfig.SavePoint[] savePoints = [.. _world.World.Controls.OfType<ControlConfig.SavePoint>()];
        if (savePoints.Length == 0)
        {
            return;
        }
        int current = CurrentIndex(savePoints);
        if (current < 0 && step < 0)
        {
            current = 0;
        }
        _gameState.SetSavePointId(_world.World.Name, savePoints[Mathf.PosMod(current + step, savePoints.Length)].Id);
        LoadWorld(_world.World);
    }

    /// <summary>
    /// Starts again from the last save once a death is pending and its fault has stopped playing, so that what the
    /// player did since that save is undone. It reads the save slot again, as continuing a game does, and builds the
    /// save's world at its save point. A save not yet written is dropped.
    /// </summary>
    private void TryDie()
    {
        if (_pendingEvent != PrioritizedEvent.Die || _view.MonitorSignal.IsPlaying)
        {
            return;
        }
        _pendingEvent = PrioritizedEvent.None;
        // The play time carries over, because the player spent it, even though what they did is undone.
        PlayClock playClock = _gameState.PlayClock;
        _gameState = _savedGame.Load();
        _gameState.PlayClock = playClock;
        LoadWorld(_worlds.Select(_gameState.WorldName));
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

    /// <summary>Saves the game, and shows on the HUD that it is saved.</summary>
    private void SaveGameNoWait()
    {
        string? areaName = SaveRoom() is Room room ? AreaNames.ToSaved(room.Area) : null;
        if (_savedGame.Save(_gameState, areaName))
        {
            _hud.ShowSaved();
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
        _gameState.PlayClock.IsRunning = !_exit.IsLeaving && _gameModeManager.GameMode != GameMode.Menu;

    /// <summary>
    /// Stops the play clock, and saves its play time, so that the time played since the last save point isn't lost.
    /// Nothing else is saved, so the game still continues at that save point.
    /// </summary>
    private void SavePlayTime()
    {
        RunPlayClock();
        // A probe plays a game of its own, whose play time isn't the slot's.
        if (!IsProbing())
        {
            _savedGame.SavePlayTime(_gameState.PlayClock.PlayTime);
        }
    }

    /// <summary>
    /// Shows the world, save point, configuration and look in the window's title, and prints them to the console.
    /// </summary>
    private void ShowTitle()
    {
        var title =
            $"Body Check: {_world.World.Name}{SavePointTitle()}, with {_configurations.Current} ({_look.Summary})";
        // A game started from the editor runs embedded in a tab of the editor, which shows no title. A game started
        // from play.cmd has no console.
        GetWindow().Title = title;
        GD.Print(title);
    }

    /// <summary>Describes the current save point for the title.</summary>
    /// <returns>
    /// The save point's position in the world, or an empty string if no save point is current, such as before the
    /// player starts at or activates one, or when the world has none.
    /// </returns>
    private string SavePointTitle()
    {
        ControlConfig.SavePoint[] savePoints = [.. _world.World.Controls.OfType<ControlConfig.SavePoint>()];
        int current = CurrentIndex(savePoints);
        return current < 0 ? "" : $" at save point {current + 1} of {savePoints.Length}";
    }

    /// <summary>Returns the index of the current save point, or -1 if none is current.</summary>
    private int CurrentIndex(ControlConfig.SavePoint[] savePoints) =>
        Array.FindIndex(savePoints, savePoint => savePoint.Id == _world.CurrentSavePoint?.Id);

    /// <summary>Adds the animation stepper, and the look switches, which change how the view looks.</summary>
    private void AddLook()
    {
        var animationStepper = new AnimationStepper();
        AddChild(animationStepper);
        _look = new LookSwitches(_view, animationStepper, _input.Debug);
        AddChild(_look);
        // After the look is first applied, because there is no world to show in the title yet.
        _look.Changed += ShowTitle;
    }

    /// <summary>
    /// Enables the input contexts that <paramref name="mode"/> reads: the player's while playing or phasing, the
    /// dialogue's in a cutscene, and the menu's in the menu. The map reads none of its own. The modes and debug
    /// contexts stay enabled in every mode.
    /// </summary>
    private void EnableInput(GameMode mode)
    {
        _input.Play.Enabled = mode is GameMode.Playing or GameMode.SlowingForPhase or GameMode.Phasing;
        _input.Dialogue.Enabled = mode == GameMode.Cutscene;
        _input.Menu.Enabled = mode == GameMode.Menu;
    }

    /// <summary>
    /// An event that waits for a physics tick on which it can happen. Only one waits at a time. A later member has a
    /// higher priority: an event replaces a pending event of lower priority, joins a pending event of its own kind, and
    /// is dropped while an event of higher priority is pending.
    /// </summary>
    enum PrioritizedEvent
    {
        None,
        /// <summary>
        /// A save point was activated and the game should be saved. The save happens at the first physics tick with no
        /// cutscene held (<c>WorldNode.CutsceneOptions</c> is null).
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
