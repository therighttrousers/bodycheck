namespace BodyCheck.Core.Tasks;

/// <summary>
/// The tick for one scope. Its waits end early when <paramref name="condition"/> stops holding, so a task that waits
/// on it stops when the thing it depends on is gone. A null condition never ends.
/// </summary>
/// <remarks>
/// Create these only through <see cref="TickScheduler.Tick"/> and <see cref="ITick.Scoped"/>.
/// </remarks>
internal sealed class ScopedTick(TickScheduler scheduler, Func<bool>? condition) : ITick
{
    /// <inheritdoc/>
    public TickTask NextTick() => Wait(0);

    /// <inheritdoc/>
    public TickTask Wait(float seconds) => scheduler.Wait(seconds, condition);

    /// <inheritdoc/>
    public ITick Scoped(Func<bool> inner) =>
        // The outer condition is evaluated first, so it can guard the inner one, such as by checking that an entity
        // still exists. The inner scope can't outlive this one.
        new ScopedTick(scheduler, condition is null ? inner : () => condition() && inner());

    /// <inheritdoc/>
    public async TickTask While(Func<bool> condition)
    {
        while (condition())
        {
            await NextTick();
        }
    }

    /// <inheritdoc/>
    public async TickTask While(Func<bool> condition, Action body)
    {
        while (condition())
        {
            body();
            await NextTick();
        }
    }

    /// <inheritdoc/>
    public async TickTask While(Func<bool> condition, Func<TickTask> body)
    {
        while (condition())
        {
            double time = Time;
            await body();
            // A body that finishes without time passing would make this loop spin within one tick, so wait a tick.
            if (Time == time)
            {
                await NextTick();
            }
        }
    }

    /// <inheritdoc/>
    public async TickTask UntilCompleted(Task task)
    {
        // Polls the task once a tick, so this finishes in the first run after the task completes.
        await While(() => !task.IsCompleted);
        // Awaiting would resume this method off the tick, so rethrow the completed task's exception directly, unwrapped
        // as await would. A cancelled task throws a cancellation, which cancels this method's task.
        task.GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public async TickTask All(IEnumerable<TickTask> tasks)
    {
        // Materialize the sequence first, so that every task starts before any is awaited.
        List<TickTask> taskList = [.. tasks];
        foreach (var task in taskList)
        {
            await task;
        }
    }

    /// <inheritdoc/>
    public float Dt => scheduler.Dt;

    /// <inheritdoc/>
    public double Time => scheduler.Time;
}
