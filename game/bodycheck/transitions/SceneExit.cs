using System;

using BodyCheck.Core.Tasks;
using BodyCheck.Input;
using BodyCheck.Look;

using Godot;

namespace BodyCheck.Transitions;

/// <summary>
/// The way out of a top-level scene, to another scene or out of the game. Add one to each top-level scene, and leave
/// the scene only through it. Closing the window quits through it too. Leaving stops the scene's input, plays
/// <see cref="SignalFault.Death"/> on the monitor's signal, and changes the scene or quits once the fault has latched.
/// Quitting wins over a change of scene that has started.
/// </summary>
public partial class SceneExit : Node
{
    private readonly GameInput _input;
    private readonly GameView _view;
    private readonly RealTimeScheduler _scheduler = new();
    private bool _quitting;

    /// <param name="input">The scene's input, which stops for good when the scene starts to leave.</param>
    /// <param name="view">The scene's view, which shows the fault and stops passing the mouse to its controls.</param>
    public SceneExit(GameInput input, GameView view)
    {
        _input = input;
        _view = view;
        AddChild(_scheduler);
    }

    /// <summary>Whether the scene has started to leave. It never becomes false again.</summary>
    public bool IsLeaving { get; private set; }

    /// <summary>
    /// The least time that leaving takes, in seconds of real time. Set it to give what <see cref="Leaving"/> starts,
    /// such as a fade of the music, time to finish.
    /// </summary>
    public double MinTime { get; set; }

    /// <summary>
    /// Raised once, when the scene starts to leave, whether to another scene or out of the game. Do in it what must
    /// happen in both cases, such as saving.
    /// </summary>
    public event Action? Leaving;

    public override void _Ready()
    {
        // Closing the window quits through Quit.
        GetTree().AutoAcceptQuit = false;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Quit();
        }
    }

    /// <summary>Leaves the scene, and quits the game.</summary>
    public void Quit()
    {
        _quitting = true;
        _ = Leave(() =>
        {
            Finalizers.RunPending();
            GetTree().Quit();
        });
    }

    /// <summary>Leaves the scene for the scene at <paramref name="path"/>, unless the game quits first.</summary>
    /// <param name="path">The resource path of the next scene.</param>
    /// <param name="beforeChange">
    /// Called just before the scene changes, and not if the game quits first. Do in it what only a change of scene
    /// needs, such as setting what the next scene reads.
    /// </param>
    public void ChangeScene(string path, Action? beforeChange = null) =>
        _ = Leave(() =>
        {
            // The window can be closed while input is off. The fault of quitting replaces this one's, which ends the
            // wait.
            if (_quitting)
            {
                return;
            }
            beforeChange?.Invoke();
            GetTree().ChangeSceneToFile(path);
        });

    /// <summary>
    /// Stops the input, plays the fault, and calls <paramref name="finish"/> once the fault stops playing and
    /// <see cref="MinTime"/> has passed.
    /// </summary>
    /// <remarks>
    /// <paramref name="finish"/> always runs on a later frame than the press that chose to leave. Godot removes the
    /// current scene from the tree at once, so a change while the viewport is still passing on the press would leave the
    /// viewport handling input outside the tree.
    /// </remarks>
    private async TickTask Leave(Action finish)
    {
        if (!IsLeaving)
        {
            IsLeaving = true;
            _input.StopReading();
            // The mouse reaches the controls directly, not through a context.
            _view.Viewport.GuiDisableInput = true;
            Leaving?.Invoke();
        }
        ITick tick = _scheduler.Tick;
        double end = tick.Time + MinTime;
        await _view.MonitorSignal.Play(tick, SignalFault.Death);
        await tick.While(() => tick.Time < end);
        finish();
    }
}
