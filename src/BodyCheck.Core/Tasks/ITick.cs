namespace BodyCheck.Core.Tasks;

/// <summary>
/// The time that tasks wait on, counted in the ticks of a <see cref="TickScheduler"/>. Get one from
/// <see cref="TickScheduler.Tick"/>, or from <see cref="Scoped"/> to make waits end when a condition stops holding.
/// </summary>
/// <remarks>
/// Each run of the scheduler is one tick, and its length is the <c>dt</c> it receives. A task runs on the scheduler of
/// the tick it is given, so pass the tick to whatever starts the task. The task's waits resume in that scheduler's
/// runs.
/// </remarks>
public interface ITick
{
    /// <summary>
    /// Waits for the scheduler's next run. Await it from a <see cref="TickTask"/> method.
    /// </summary>
    /// <remarks>
    /// A wait made before a run finishes in that run. A wait made during a run, such as by a task that run resumed,
    /// finishes in the next run.
    /// </remarks>
    TickTask NextTick();

    /// <summary>
    /// Waits for <paramref name="seconds"/> of time, counted in the scheduler's ticks. Should not be negative.
    /// </summary>
    /// <remarks>
    /// A wait of at least half a tick finishes in the run whose tick ends nearest its due time, so up to half a tick
    /// early or late. A wait never finishes in the run it is made in, so a shorter one, such as <c>Wait(0)</c>,
    /// finishes in the next run, up to a whole tick late, and a loop that waits can't spin within one tick.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative.</exception>
    TickTask Wait(float seconds);

    /// <summary>
    /// Returns a tick whose waits end early once <paramref name="condition"/> stops holding. The condition should be
    /// cheap and free of side effects, because it is called often. Nested scopes hold only while all their conditions
    /// hold.
    /// </summary>
    /// <remarks>
    /// The condition is checked when a wait is made, in each run before that wait's due time is checked, and in
    /// <see cref="TickScheduler.EndScopes"/>. A wait whose condition has stopped holding is cancelled, even if it is
    /// due. A cancelled wait unwinds the task that awaits it through its <c>using</c> and <c>finally</c> blocks, which
    /// is what ending early means to the caller. The outer condition is checked first, so it can guard the inner one,
    /// such as by checking that an entity still exists before the inner condition reads it. If the condition throws,
    /// its scope ends, and the unhandled sink receives the exception once in each scheduler call that checks the
    /// condition.
    /// </remarks>
    ITick Scoped(Func<bool> condition);

    /// <summary>
    /// Waits while <paramref name="condition"/> holds, checking it in each run of the scheduler. Use this to wait for
    /// something that changes outside the scheduler's runs, such as the player's input to a menu.
    /// </summary>
    /// <remarks>
    /// Finishes at once, with no tick passing, if the condition doesn't hold when this is called.
    /// </remarks>
    TickTask While(Func<bool> condition);

    /// <summary>
    /// Runs <paramref name="body"/> once a tick, for as long as <paramref name="condition"/> holds. Each iteration
    /// waits one tick after the body runs.
    /// </summary>
    TickTask While(Func<bool> condition, Action body);

    /// <summary>
    /// Runs <paramref name="body"/> for as long as <paramref name="condition"/> holds. If the body finishes without
    /// time passing, the loop waits one tick before it runs the body again.
    /// </summary>
    TickTask While(Func<bool> condition, Func<TickTask> body);

    /// <summary>
    /// Waits until <paramref name="task"/> completes, checking it once in each run. If the task failed, this task fails
    /// with its exception. If the task was cancelled, this task is cancelled. If the task has already completed when
    /// this is called, the exception or cancellation throws to the caller instead, as <see cref="TickTask"/> explains.
    /// </summary>
    /// <remarks>
    /// Use this instead of awaiting the <see cref="Task"/>, because an async method that returns a
    /// <see cref="TickTask"/> can't await a <see cref="Task"/>: the await would resume the method off the tick. This
    /// returns no result. Read a <see cref="Task{TResult}"/>'s result from that task after awaiting this. This task
    /// finishes in the first run after the task completes, or at once if the task has already completed.
    /// </remarks>
    TickTask UntilCompleted(Task task);

    /// <summary>
    /// Waits for every task in <paramref name="tasks"/>, awaiting them in order. The whole sequence is enumerated
    /// before any task is awaited, so every task starts first.
    /// </summary>
    /// <remarks>
    /// This task fails, or is cancelled, when it reaches the first task in that order that failed or was cancelled. If
    /// that task, and every task before it, have already finished when this is called, the exception or cancellation
    /// throws to the caller instead, as <see cref="TickTask"/> explains. A task that fails while an earlier task runs
    /// doesn't end this task until the earlier task finishes. If nothing has awaited that task by the end of the run in
    /// which it failed, the unhandled sink receives it.
    /// </remarks>
    TickTask All(IEnumerable<TickTask> tasks);

    /// <summary>
    /// The length, in seconds, of the tick the scheduler is running, or of the last tick it ran between runs. It is
    /// zero before the first run.
    /// </summary>
    float Dt { get; }

    /// <summary>
    /// The total time, in seconds, that the scheduler has run, including the tick being run. Add to it to set a
    /// deadline, such as <c>Time + 2</c>.
    /// </summary>
    double Time { get; }
}
