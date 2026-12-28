using System;
using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Input;

using Godot;

namespace BodyCheck.Modes;

/// <summary>
/// Sets the game's <see cref="GameMode"/>, and pauses and slows the game to match it. The modes are a stack,
/// <see cref="ModeStates"/>: the game's own mode is at the bottom, the map can be open over it, and the menu over either.
/// Subscribe to <see cref="GameModeChanged"/> to react to changes.
/// </summary>
/// <remarks>
/// <para>
/// The game's own mode is playing, slowing for a phase, phasing or a cutscene. The <see cref="World"/>'s requests change
/// it only while neither the menu nor the map is open, so closing them returns to the game as it was, such as a slowdown
/// part of the way through. The state on top of the stack decides whether the tree is paused, and how fast game time
/// runs.
/// </para>
/// <para>
/// The manager changes the stack only in its physics tick, which runs before the world's. So each tick is played or
/// paused as a whole: the world's turn and the engine's step both follow the state that the manager set at the start of
/// the tick. Requests made at other times, through <see cref="OpenMenu"/>, <see cref="CloseMenu"/>,
/// <see cref="OpenMap"/>, <see cref="CloseMap"/> and <see cref="NotLookingAtMap"/>, wait for the manager's next physics
/// tick, which applies them in the order they were made.
/// </para>
/// </remarks>
public partial class GameModeManager : Node
{
    /// <summary>The stack that <see cref="ModeStates"/> shows. It always contains the game's own mode.</summary>
    private readonly List<GameModeState> _modeStates = [GameModeState.Playing];
    /// <summary>The requests that wait for the next physics tick, oldest first.</summary>
    private readonly Queue<Request> _requests = new();

    /// <summary>
    /// The stack of modes, from the bottom up. The first is the game's own mode. Over it is
    /// <see cref="GameModeState.Map"/> or <see cref="GameModeState.EndingMap"/> if the map is open or closing, and then
    /// <see cref="GameModeState.Menu"/> if the menu is open. Read this, not <see cref="GameMode"/>, to find a mode that
    /// may be under another.
    /// </summary>
    public IReadOnlyList<GameModeState> ModeStates => _modeStates;

    /// <summary>The state on top of the stack.</summary>
    private GameModeState Top => _modeStates[^1];

    /// <summary>The current game mode, which is the one on top of the stack.</summary>
    public GameMode GameMode => Top.Mode;

    /// <summary>
    /// The fraction of <see cref="Features.GameplaySpeed"/> at which game time runs: 1 when not slowed, and smaller
    /// when slower. It falls from 1 to <see cref="GameModeState.SlowestSlowdownFactor"/> in
    /// <see cref="GameMode.SlowingForPhase"/>, stays at that in <see cref="GameMode.Phasing"/>, and is 1 in every other
    /// mode.
    /// </summary>
    public double SlowdownFactor => Top.SlowdownFactor;

    /// <summary>
    /// The world whose requests this manager reads on every physics tick. <see cref="WorldNode.PauseRequested"/> starts
    /// and ends phases, and <see cref="WorldNode.CutsceneOptions"/> starts and ends cutscenes. Can be set at any time.
    /// While it is null, the manager starts no phases or cutscenes, and it ends a cutscene in progress. It neither
    /// steps nor ends a phase in progress.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>
    /// The input context whose <c>menu</c> action opens the menu, and whose <c>map</c> action opens and closes the map,
    /// read on every physics tick. While it is null, only calls to this manager's methods do. Neither action does
    /// anything while the menu is open. The menu reads its own input, and whatever shows it calls
    /// <see cref="CloseMenu"/>.
    /// </summary>
    public InputContext? Input { get; set; }

    /// <summary>
    /// Raised when <see cref="ModeStates"/> changes: when a mode starts or ends, on top of the stack or under the menu,
    /// and when a new <see cref="GameModeState.Cutscene"/> replaces another because the request changed. It is not
    /// raised as a slowdown progresses, since <see cref="GameModeState.SlowingForPhase"/> changes in place. The tree's
    /// paused state already matches the stack.
    /// </summary>
    public event Action? GameModeChanged;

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
    /// Opens the menu on the next physics tick, over the map if that is open or closing. It does nothing if the menu is
    /// open on that tick.
    /// </summary>
    public void OpenMenu() => _requests.Enqueue(Request.OpenMenu);

    /// <summary>
    /// Closes the menu on the next physics tick, which returns to the mode under it. It does nothing unless the menu is
    /// open on that tick.
    /// </summary>
    public void CloseMenu() => _requests.Enqueue(Request.CloseMenu);

    /// <summary>
    /// Opens the map on the next physics tick. It does nothing if the map or the menu is open on that tick. A map that
    /// is closing opens again.
    /// </summary>
    public void OpenMap() => _requests.Enqueue(Request.OpenMap);

    /// <summary>
    /// Starts closing the map on the next physics tick, which <see cref="NotLookingAtMap"/> finishes. It does nothing
    /// unless the map is open on that tick, with no menu over it.
    /// </summary>
    public void CloseMap() => _requests.Enqueue(Request.CloseMap);

    /// <summary>
    /// Finishes closing the map on the next physics tick, which returns to the game's own mode, unless the menu is open.
    /// The camera rig calls this when the camera has finished moving back from the map. It does nothing unless the map is
    /// closing on that tick.
    /// </summary>
    public void NotLookingAtMap() => _requests.Enqueue(Request.NotLookingAtMap);

    /// <summary>Applies <paramref name="request"/> to the stack.</summary>
    private void Apply(Request request)
    {
        switch (request)
        {
            case Request.OpenMenu when GameMode != GameMode.Menu:
                Push(GameModeState.Menu);
                break;
            case Request.CloseMenu:
                Remove(GameModeState.Menu);
                break;
            case Request.OpenMap when GameMode == GameMode.EndingMap:
                ReplaceTop(GameModeState.Map);
                break;
            case Request.OpenMap when GameMode is not (GameMode.Map or GameMode.Menu):
                Push(GameModeState.Map);
                break;
            case Request.CloseMap when GameMode == GameMode.Map:
                ReplaceTop(GameModeState.EndingMap);
                break;
            case Request.NotLookingAtMap:
                // The menu may have opened over the map just before the camera arrived. The camera calls only once, so
                // the map ends now, under the menu.
                Remove(GameModeState.EndingMap);
                break;
        }
    }

    /// <summary>
    /// Settles this tick's mode before the world's turn, and runs the world's paused step if the tick is paused for
    /// phasing. The sources of a change take precedence in this order:
    /// <list type="number">
    /// <item>The requests made since the last tick and on this tick's input, oldest first.</item>
    /// <item>The world's standing requests, as they stood at the end of the last tick: its
    /// <see cref="WorldNode.CutsceneOptions"/>, then its <see cref="WorldNode.PauseRequested"/>. They change the mode
    /// only in the modes that the world controls, which are <see cref="GameMode.Playing"/>,
    /// <see cref="GameMode.SlowingForPhase"/>, <see cref="GameMode.Phasing"/> and <see cref="GameMode.Cutscene"/>.
    /// So they never override the menu or the map, and take effect once those have closed.</item>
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
    /// Requests that the menu open, or that the map open or close, if its action was just pressed. Call it before
    /// <see cref="ApplyRequests"/>.
    /// </summary>
    private void RequestFromInput()
    {
        // The mode is the one the player saw when pressing the key, before any waiting request changes it. So a key
        // doesn't undo a waiting request, such as opening the menu again on the tick that closes it.
        if (GameMode == GameMode.Menu)
        {
            return;
        }
        if (Input?.Action("menu").JustPressed == true)
        {
            OpenMenu();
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
            ReplaceTop(new GameModeState.Cutscene(cutsceneOptions));
        }
        else if (Top is GameModeState.Cutscene cutscene)
        {
            if (cutsceneOptions is null)
            {
                ReplaceTop(GameModeState.Playing);
            }
            else if (cutsceneOptions != cutscene.Options)
            {
                ReplaceTop(new GameModeState.Cutscene(cutsceneOptions));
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

        if (Top is GameModeState.SlowingForPhase slowing &&
            slowing.Step(1f / Engine.GetPhysicsTicksPerSecond()))
        {
            ReplaceTop(GameModeState.Phasing);
        }

        if (GameMode is GameMode.SlowingForPhase or GameMode.Phasing && !World.PauseRequested)
        {
            ReplaceTop(GameModeState.Playing);
        }
        else if (GameMode == GameMode.Playing && World.PauseRequested)
        {
            ReplaceTop(new GameModeState.SlowingForPhase());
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

    /// <summary>Puts <paramref name="modeState"/> on top of the stack.</summary>
    private void Push(GameModeState modeState)
    {
        _modeStates.Add(modeState);
        OnStackChanged();
    }

    /// <summary>Replaces the state on top of the stack with <paramref name="modeState"/>.</summary>
    private void ReplaceTop(GameModeState modeState)
    {
        _modeStates[^1] = modeState;
        OnStackChanged();
    }

    /// <summary>
    /// Removes <paramref name="modeState"/> from the stack, wherever it is. Does nothing if it isn't there. Don't remove
    /// the game's own mode.
    /// </summary>
    private void Remove(GameModeState modeState)
    {
        if (_modeStates.Remove(modeState))
        {
            OnStackChanged();
        }
    }

    private void OnStackChanged()
    {
        // Set before the event is raised, so that subscribers see the tree's new paused state.
        GetTree().Paused = Top.Pause;
        GameModeChanged?.Invoke();
    }

    /// <summary>A request that waits for the manager's next physics tick.</summary>
    private enum Request { OpenMenu, CloseMenu, OpenMap, CloseMap, NotLookingAtMap }
}
