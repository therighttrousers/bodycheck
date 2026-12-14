using BodyCheck.Core.Tasks;
using BodyCheck.Look;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The suite checks <see cref="RealTimeScheduler"/>, and the task that
/// <see cref="MonitorSignal.Play(ITick, SignalFault)"/> returns. Each test calls <c>_Process</c> itself, so that it
/// chooses the length of each frame.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class RealTimeTasksTest
{
    /// <summary>
    /// A task can remove the scheduler from the tree while it runs, as a change of scene does. The scheduler stops after
    /// the run, so the task's next wait is cancelled instead of throwing from the run.
    /// </summary>
    [TestCase]
    public void ATaskCanRemoveItsSchedulerFromTheTree()
    {
        Window root = ((SceneTree)Engine.GetMainLoop()).Root;
        var scheduler = new RealTimeScheduler();
        root.AddChild(scheduler);
        // Disabled, Godot doesn't run the scheduler between the test's calls.
        scheduler.ProcessMode = Node.ProcessModeEnum.Disabled;
        bool reached = false;
        try
        {
            TickTask task = Remove(scheduler.Tick);
            scheduler._Process(0.1);
            AssertBool(task.IsCancelled).IsTrue();
            AssertBool(reached).IsFalse();
        }
        finally
        {
            scheduler.Free();
        }

        async TickTask Remove(ITick tick)
        {
            await tick.NextTick();
            root.RemoveChild(scheduler);
            await tick.NextTick();
            reached = true;
        }
    }

    /// <summary>Leaving the tree cancels the waits of the scheduler's tasks.</summary>
    [TestCase]
    public void LeavingTheTreeCancelsTheTasks()
    {
        Window root = ((SceneTree)Engine.GetMainLoop()).Root;
        var scheduler = new RealTimeScheduler();
        root.AddChild(scheduler);
        try
        {
            TickTask wait = scheduler.Tick.Wait(1);
            root.RemoveChild(scheduler);
            AssertBool(wait.IsCancelled).IsTrue();
        }
        finally
        {
            scheduler.Free();
        }
    }

    /// <summary>
    /// The task of a fault finishes on the first run after the fault latches, or after another fault replaces it, and
    /// not while the fault plays.
    /// </summary>
    [TestCase]
    public void AFaultsTaskFinishesWhenTheFaultStopsPlaying()
    {
        var scheduler = new TickScheduler(e => throw e);
        var view = new LowResViewportContainer();
        var signal = new MonitorSignal(view);
        try
        {
            TickTask death = signal.Play(scheduler.Tick, SignalFault.Death);
            signal._Process(SignalFault.Death.Duration / 2);
            scheduler.Run(0.1f);
            AssertBool(death.IsFinished).IsFalse();
            signal._Process(SignalFault.Death.Duration);
            AssertBool(signal.IsLatched).IsTrue();
            scheduler.Run(0.1f);
            AssertBool(death.IsFinished).IsTrue();

            TickTask damage = signal.Play(scheduler.Tick, SignalFault.Damage);
            scheduler.Run(0.1f);
            AssertBool(damage.IsFinished).IsFalse();
            TickTask recovery = signal.Play(scheduler.Tick, SignalFault.Recovery);
            scheduler.Run(0.1f);
            AssertBool(damage.IsFinished).IsTrue();
            AssertBool(damage.IsCancelled).IsFalse();
            AssertBool(recovery.IsFinished).IsFalse();
        }
        finally
        {
            scheduler.Stop();
            signal.Free();
            view.Free();
        }
    }
}
