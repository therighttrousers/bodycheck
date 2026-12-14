using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck;

/// <summary>
/// A node that runs tasks on real time, for sequences outside a world, such as a transition between screens. Add it to
/// the scene, and start tasks on <see cref="Tick"/>. It runs once each frame, including while the game is paused, and
/// its waits count seconds of real time, which the game's speed doesn't change. When it leaves the tree, every task on
/// it unwinds, and it runs no more, so it can't be moved to another place in the tree. A task may remove it from the
/// tree, such as by changing the scene.
/// </summary>
/// <remarks>
/// A task that fails, and that nothing awaits, is logged as an error. A run that a scope's end cut short, and that
/// nothing awaited, is logged as a warning.
/// </remarks>
public partial class RealTimeScheduler : Node
{
    private readonly TickScheduler _scheduler = new(
        e => GD.PushError(e.ToString()),
        e => GD.PushWarning($"A scope's ending cut short a run that nothing awaited: {e}"));

    /// <summary>Whether <see cref="_scheduler"/> is running, during which it can't be stopped.</summary>
    private bool _running;

    public RealTimeScheduler()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>The tick to start tasks on.</summary>
    public ITick Tick => _scheduler.Tick;

    public override void _Process(double delta)
    {
        _running = true;
        try
        {
            // Engine.TimeScale scales delta, so dividing by it gives real time.
            _scheduler.Run((float)(delta / Engine.TimeScale));
        }
        finally
        {
            _running = false;
        }
        // A task that removed this node from the tree couldn't stop the scheduler while it ran.
        if (!IsInsideTree())
        {
            _scheduler.Stop();
        }
    }

    public override void _ExitTree()
    {
        if (!_running)
        {
            _scheduler.Stop();
        }
    }
}
