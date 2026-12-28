using System;
using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Input;

using Godot;

namespace BodyCheck.Modes;

/// <summary>
/// Sets the game's <see cref="GameMode"/>, and pauses and slows the game to match it. Subscribe to
/// <see cref="GameModeChanged"/> to react to changes.
/// </summary>
/// <remarks>
/// The tree is paused in every mode except <see cref="GameMode.Playing"/>, <see cref="GameMode.SlowingForPhase"/> and
/// <see cref="GameMode.Cutscene"/>, so this node processes while the tree is paused. The manager changes the mode only
/// in its physics tick, which runs before the world's. So each tick is played or paused as a whole: the world's turn
/// and the engine's step both follow the state that the manager set at the start of the tick. Requests made at other
/// times, through <see cref="OpenMenu"/>, <see cref="CloseMenu"/>, <see cref="OpenMap"/>, <see cref="CloseMap"/> and
/// <see cref="NotLookingAtMap"/>, wait for the manager's next physics tick, which applies them in the order they were
/// made. At the start of the tick, the <see cref="Input"/> context's menu and map actions each request that their own
/// screen close if it is open, and open if it isn't. The menu and the map replace each other. Closing the map goes
/// through <see cref="GameMode.EndingMap"/> until the camera calls <see cref="NotLookingAtMap"/>. The menu and map
/// return to the mode from before the pause, so a slowdown resumes where it stopped. While either is open,
/// <see cref="SlowdownFactor"/> is 1. When the world requests a pause, the game slows in
/// <see cref="GameMode.SlowingForPhase"/>, then enters <see cref="GameMode.Phasing"/>. There the manager calls
/// <see cref="WorldNode.StepPaused"/> each physics tick, in place of the world's step. When the world stops requesting
/// a pause, play resumes at full speed on the next tick. When the world requests a cutscene, the mode becomes
/// <see cref="GameMode.Cutscene"/> at full speed, and the world keeps running. A new state is made whenever the request
/// changes, so that presentation follows it. The engine's time scale is <see cref="SlowdownFactor"/> times
/// <see cref="Features.GameplaySpeed"/>, set each physics tick, so that a lower gameplay speed slows the pause in the
/// same way, only more slowly.
/// </remarks>
public partial class GameModeManager : Node
{
    /// <summary>
    /// The state under the most recent UI pause, which ending the pause returns to. Null when none is saved.
    /// </summary>
    private GameModeState? _savedModeState;
    /// <summary>The current state. Starts as <see cref="GameModeState.Playing"/>.</summary>
    private GameModeState _modeState = GameModeState.Playing;
    /// <summary>The requests that wait for the next physics tick, oldest first.</summary>
    private readonly Queue<Request> _requests = new();

    /// <summary>The current game mode.</summary>
    public GameMode GameMode => _modeState.Mode;

    /// <summary>
    /// The fraction of <see cref="Features.GameplaySpeed"/> at which game time runs: 1 when not slowed, and smaller
    /// when slower. It falls from 1 to <see cref="GameModeState.SlowestSlowdownFactor"/> in
    /// <see cref="GameMode.SlowingForPhase"/>, stays at that in <see cref="GameMode.Phasing"/>, and is 1 in every other
    /// mode.
    /// </summary>
    public double SlowdownFactor => _modeState.SlowdownFactor;

    /// <summary>
    /// The world whose requests this manager reads on every physics tick. <see cref="WorldNode.PauseRequested"/> starts
    /// and ends phases, and <see cref="WorldNode.CutsceneOptions"/> starts and ends cutscenes. Can be set at any time.
    /// While it is null, the manager starts no phases or cutscenes, and it ends a cutscene in progress. It neither
    /// steps nor ends a phase in progress.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>
    /// The input context whose <c>menu</c> and <c>map</c> actions open and close the menu and the map, read on every
    /// physics tick. While it is null, only calls to this manager's methods do.
    /// </summary>
    public InputContext? Input { get; set; }

    /// <summary>
    /// Raised with the new state when the manager moves to a new state: a new mode, or a new
    /// <see cref="GameModeState.Cutscene"/> when the request changes. It is not raised as a slowdown progresses, since
    /// <see cref="GameModeState.SlowingForPhase"/> changes in place. The tree's paused state already matches the new
    /// state.
    /// </summary>
    public event Action<GameModeState>? GameModeChanged;

    public override void _Ready()
    {
        // Runs while the tree is paused, so that the menu and map can still be closed. Runs before the world's physics,
        // so that the world's turn and the engine's step both follow the state this sets.
        ProcessMode = ProcessModeEnum.Always;
        ProcessPhysicsPriority = WorldNode.PhysicsPriority - 1;
    }

    /// <summary>
    /// Unpauses the tree and restores the engine's time scale, so that the scene that comes next, such as the title
    /// screen, runs at normal speed.
    /// </summary>
    public override void _ExitTree()
    {
        GetTree().Paused = false;
        Engine.TimeScale = 1;
    }

    /// <summary>
    /// Opens the menu on the next physics tick, in place of the map if that is open. It does nothing if the menu is open
    /// on that tick.
    /// </summary>
    public void OpenMenu() => _requests.Enqueue(Request.OpenMenu);

    /// <summary>
    /// Closes the menu on the next physics tick, which returns to the state from before the pause. It does nothing
    /// unless the menu is open on that tick.
    /// </summary>
    public void CloseMenu() => _requests.Enqueue(Request.CloseMenu);

    /// <summary>
    /// Opens the map on the next physics tick, in place of the menu if that is open. It does nothing if the map is open
    /// on that tick. A map that is closing opens again.
    /// </summary>
    public void OpenMap() => _requests.Enqueue(Request.OpenMap);

    /// <summary>
    /// Starts closing the map on the next physics tick, which <see cref="NotLookingAtMap"/> finishes. It does nothing
    /// unless the map is open on that tick.
    /// </summary>
    public void CloseMap() => _requests.Enqueue(Request.CloseMap);

    /// <summary>
    /// Ends the map on the next physics tick, which returns to the state saved when the map was opened, and unpauses
    /// the tree if that state doesn't pause. The camera rig calls this when the camera has finished moving back from
    /// the map. It does nothing unless the mode is <see cref="GameMode.EndingMap"/> on that tick.
    /// </summary>
    public void NotLookingAtMap() => _requests.Enqueue(Request.NotLookingAtMap);

    /// <summary>Applies <paramref name="request"/> to the current state.</summary>
    private void Apply(Request request)
    {
        // A null state returns to the state saved under the UI pause.
        switch (request)
        {
            case Request.OpenMenu when GameMode != GameMode.Menu:
                SetGameModeState(GameModeState.Menu);
                break;
            case Request.CloseMenu when GameMode == GameMode.Menu:
                SetGameModeState(null);
                break;
            case Request.OpenMap when GameMode != GameMode.Map:
                SetGameModeState(GameModeState.Map);
                break;
            case Request.CloseMap when GameMode == GameMode.Map:
                SetGameModeState(GameModeState.EndingMap);
                break;
            case Request.NotLookingAtMap when GameMode == GameMode.EndingMap:
                SetGameModeState(null);
                break;
        }
    }

    /// <summary>
    /// Settles this tick's mode before the world's turn, and runs the world's paused step if the tick is paused for
    /// phasing. The sources of a change take precedence in this order:
    /// <list type="number">
    /// <item>The requests made since the last tick and on this tick's input, oldest first: the menu and map requests
    /// and <see cref="NotLookingAtMap"/>.</item>
    /// <item>The world's standing requests, as they stood at the end of the last tick: its
    /// <see cref="WorldNode.CutsceneOptions"/>, then its <see cref="WorldNode.PauseRequested"/>. They change the mode
    /// only in the modes that the world controls, which are <see cref="GameMode.Playing"/>,
    /// <see cref="GameMode.SlowingForPhase"/>, <see cref="GameMode.Phasing"/> and <see cref="GameMode.Cutscene"/>.
    /// So they never override the menu or the map, and take effect once the menu or map returns to such a mode.</item>
    /// </list>
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        RequestFromInput();
        ApplyRequests();
        // The cutscene comes before the phase, so that a cutscene requested while slowing for a phase stops the
        // slowdown.
        ReconcileCutscene();
        ReconcilePhase();
        // Set once the mode is settled, so that this tick's step uses it.
        Engine.TimeScale = SlowdownFactor * Features.Current.GameplaySpeed;
        StepPausedIfPhasing();
    }

    /// <summary>
    /// Requests that the menu or the map open or close, if its action was just pressed. Call it before
    /// <see cref="ApplyRequests"/>.
    /// </summary>
    private void RequestFromInput()
    {
        // The mode is the one the player saw when pressing the key, before any waiting request changes it. So a key and
        // a waiting request that both mean to open the menu, or both to close it, don't cancel out.
        if (Input?.Action("menu").JustPressed == true)
        {
            if (GameMode == GameMode.Menu)
            {
                CloseMenu();
            }
            else
            {
                OpenMenu();
            }
        }
        if (Input?.Action("map").JustPressed == true)
        {
            if (GameMode == GameMode.Map)
            {
                CloseMap();
            }
            else
            {
                OpenMap();
            }
        }
    }

    /// <summary>Applies the requests queued since the last tick, oldest first, and empties the queue.</summary>
    private void ApplyRequests()
    {
        while (_requests.TryDequeue(out Request request))
        {
            Apply(request);
        }
    }

    /// <summary>
    /// Enters, updates or ends the cutscene to match the world's <see cref="WorldNode.CutsceneOptions"/>. A cutscene
    /// starts only from playing or slowing for a phase. A change of options replaces the current cutscene, and no
    /// options, or no world, end it.
    /// </summary>
    private void ReconcileCutscene()
    {
        CutsceneOptions? cutsceneOptions = World?.CutsceneOptions;
        if (GameMode is GameMode.Playing or GameMode.SlowingForPhase && cutsceneOptions is not null)
        {
            SetGameModeState(new GameModeState.Cutscene(cutsceneOptions));
        }
        else if (_modeState is GameModeState.Cutscene cutscene)
        {
            if (cutsceneOptions is null)
            {
                SetGameModeState(GameModeState.Playing);
            }
            else if (cutsceneOptions != cutscene.Options)
            {
                SetGameModeState(new GameModeState.Cutscene(cutsceneOptions));
            }
        }
    }

    /// <summary>
    /// Advances the slowdown into the phase, and starts or ends it to match the world's
    /// <see cref="WorldNode.PauseRequested"/>. A request starts the slowdown only from playing. Once the world stops
    /// requesting the pause, play resumes at full speed. Does nothing without a world.
    /// </summary>
    private void ReconcilePhase()
    {
        if (World is null)
        {
            return;
        }

        if (_modeState is GameModeState.SlowingForPhase slowing &&
            slowing.Step(1f / Engine.GetPhysicsTicksPerSecond()))
        {
            SetGameModeState(GameModeState.Phasing);
        }

        if (GameMode is GameMode.SlowingForPhase or GameMode.Phasing && !World.PauseRequested)
        {
            SetGameModeState(GameModeState.Playing);
        }
        else if (GameMode == GameMode.Playing && World.PauseRequested)
        {
            SetGameModeState(new GameModeState.SlowingForPhase());
        }
    }

    /// <summary>
    /// Runs the world's paused step if this tick is paused for phasing. The tree is paused, so the world's own step
    /// doesn't run. The paused step runs the entities' controllers on real time. Nothing moves, and no game time passes
    /// for what waits on the world's tick.
    /// </summary>
    private void StepPausedIfPhasing()
    {
        if (World is not null && GameMode == GameMode.Phasing)
        {
            World.StepPaused();
        }
    }

    /// <summary>
    /// Changes to <paramref name="newModeState"/>. Pass null to end a UI pause and return to the state saved under it.
    /// </summary>
    /// <remarks>
    /// Entering a UI pause saves the current state, so that ending the pause returns to it. Changing between UI pauses,
    /// such as from the menu to the map, keeps the first saved state, so that ending either returns to the state before
    /// the first pause. With no saved state, ending a pause returns to playing.
    /// </remarks>
    private void SetGameModeState(GameModeState? newModeState)
    {
        if (newModeState is null)
        {
            _modeState = _savedModeState ?? GameModeState.Playing;
            _savedModeState = null;
        }
        else if (!_modeState.UiPause && newModeState.UiPause)
        {
            _savedModeState = _modeState;
            _modeState = newModeState;
        }
        else
        {
            _modeState = newModeState;
        }

        // Set before the event is raised, so that subscribers see the tree's new paused state.
        GetTree().Paused = _modeState.Pause;
        GameModeChanged?.Invoke(_modeState);
    }

    /// <summary>A request that waits for the manager's next physics tick.</summary>
    private enum Request { OpenMenu, CloseMenu, OpenMap, CloseMap, NotLookingAtMap }
}
