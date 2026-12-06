using System;
using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;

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
/// and the engine's step both follow the state that the manager set at the start of the tick. Requests that arrive at
/// other times, the menu and map actions and <see cref="NotLookingAtMap"/>, wait for the manager's next physics tick,
/// which applies them in the order they arrived. The menu and map actions each open or close their own screen. Pressed
/// while the other is open, each opens its own. Closing the map goes through <see cref="GameMode.EndingMap"/> until the
/// camera calls <see cref="NotLookingAtMap"/>. The menu and map return to the mode from before the pause, so a
/// slowdown resumes where it stopped. While either is open, <see cref="SlowdownFactor"/> is 1. When the world requests
/// a pause, the game slows in <see cref="GameMode.SlowingForPhase"/>, then enters <see cref="GameMode.Phasing"/>. There
/// the manager calls <see cref="WorldNode.StepPaused"/> each physics tick, in place of the world's step. When the world
/// stops requesting a pause, play resumes at full speed on the next tick. When the world requests a cutscene, the mode becomes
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

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("menu"))
        {
            GetViewport().SetInputAsHandled();
            _requests.Enqueue(Request.Menu);
        }
        else if (@event.IsActionPressed("map"))
        {
            GetViewport().SetInputAsHandled();
            _requests.Enqueue(Request.Map);
        }
    }

    /// <summary>
    /// Ends the map on the next physics tick, which returns to the state saved when the map was opened, and unpauses
    /// the tree if that state doesn't pause. The camera rig calls this when the camera has finished moving back from
    /// the map. It does nothing unless the mode is <see cref="GameMode.EndingMap"/> on that tick.
    /// </summary>
    public void NotLookingAtMap() => _requests.Enqueue(Request.NotLookingAtMap);

    /// <summary>Applies <paramref name="request"/> to the current state.</summary>
    private void Apply(Request request)
    {
        // Each key toggles its own screen. A null state returns to the state saved under the UI pause. The map's key
        // in the map starts ending it, and NotLookingAtMap finishes that.
        switch (request)
        {
            case Request.Menu:
                SetGameModeState(GameMode switch
                {
                    GameMode.Playing => GameModeState.Menu,
                    GameMode.Menu => null,
                    GameMode.Map => GameModeState.Menu,
                    GameMode.EndingMap => GameModeState.Menu,
                    GameMode.SlowingForPhase => GameModeState.Menu,
                    GameMode.Phasing => GameModeState.Menu,
                    GameMode.Cutscene => GameModeState.Menu,
                });
                break;
            case Request.Map:
                SetGameModeState(GameMode switch
                {
                    GameMode.Playing => GameModeState.Map,
                    GameMode.Menu => GameModeState.Map,
                    GameMode.Map => GameModeState.EndingMap,
                    GameMode.EndingMap => GameModeState.Map,
                    GameMode.SlowingForPhase => GameModeState.Map,
                    GameMode.Phasing => GameModeState.Map,
                    GameMode.Cutscene => GameModeState.Map,
                });
                break;
            case Request.NotLookingAtMap when GameMode == GameMode.EndingMap:
                SetGameModeState(null);
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // The requests that arrived since the last tick come first, so that this tick follows them.
        while (_requests.TryDequeue(out Request request))
        {
            Apply(request);
        }

        // Checked before the phase, so that a cutscene requested while slowing for a phase stops the slowdown. The
        // phase check then sees GameMode.Cutscene and does nothing. A new request replaces the current cutscene, and
        // clearing the request ends it.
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

        // The world's requests are as of the end of the last tick. Once the world stops asking to pause, the manager
        // resumes playing.
        if (World is not null)
        {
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

        // Set after the state changes above, so that this step uses the state it has just moved to.
        Engine.TimeScale = SlowdownFactor * Features.Current.GameplaySpeed;

        // While phasing, the world's own step doesn't run, since the tree is paused. The manager calls StepPaused
        // instead, which runs the entities' paused steps on real time. Nothing moves in those steps, and no game time
        // passes for what waits on the world's tick. It runs last, once this tick is settled as paused.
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
    private enum Request { Menu, Map, NotLookingAtMap }
}
