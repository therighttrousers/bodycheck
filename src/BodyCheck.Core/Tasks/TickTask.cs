using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace BodyCheck.Core.Tasks;

/// <summary>
/// A task that finishes as time passes. An async method that returns a <see cref="TickTask"/> resumes only during a
/// call to its <see cref="TickScheduler"/>, so its waits follow the scheduler's ticks.
/// </summary>
/// <remarks>
/// An async method that returns a <see cref="TickTask"/> can await only <see cref="TickTask"/>s. Awaiting anything else
/// that hasn't completed fails the method's task. Until the method first awaits a <see cref="TickTask"/> that hasn't
/// finished, its task has no scheduler, so a failure or cancellation before then throws to the method's caller instead.
/// That includes awaiting a wait whose scope has already ended, because that wait is cancelled at once. Finishing a
/// task runs nothing that awaits it. Each continuation is queued on the scheduler, and runs later in the scheduler call
/// in which the task finished, or in the next call if the task finished between calls. A failed task that nothing has
/// awaited by the end of the scheduler's call in which it failed goes to the unhandled sink. Cancelling is not failing.
/// Awaiting a cancelled task throws an <see cref="OperationCanceledException"/>, which unwinds the awaiting method
/// through its <c>using</c> and <c>finally</c> blocks and cancels that method's task in turn. Only the scheduler
/// cancels a wait, when it stops or when the wait's scope ends (<see cref="ITick.Scoped"/>). A task that a scope's
/// ending cancelled goes to the cut-short sink if nothing has awaited it by the end of the call. A task finishes once:
/// normally, cancelled, or failed. Tasks and their scheduler are for one thread.
/// </remarks>
[AsyncMethodBuilder(typeof(TickTaskMethodBuilder))]
public sealed class TickTask
{
    // Null for Finished, and for an async method's task until the method first awaits a task that hasn't finished.
    // Awaiting a finished task doesn't set the scheduler.
    private TickScheduler? _scheduler;

    // Continuations of the awaiters, queued on the scheduler when this task finishes.
    private readonly List<Action> _continuations = [];

    // The exception that cancelled or failed this task, or null if it finished normally.
    private ExceptionDispatchInfo? _failure;

    // Whether something awaited this task, which takes over the handling of its failure.
    private bool _awaited;

    /// <summary>Creates a task that finishes on <paramref name="scheduler"/>.</summary>
    internal TickTask(TickScheduler scheduler) => _scheduler = scheduler;

    private TickTask()
    {
    }

    /// <summary>
    /// A task that has already finished, for a non-async method that has nothing to wait for. Awaiting it continues at
    /// once.
    /// </summary>
    public static TickTask Finished { get; } = new() { IsFinished = true };

    /// <summary>
    /// Creates the task of an async method, which has no scheduler until the method first awaits a task that hasn't
    /// finished.
    /// </summary>
    internal static TickTask ForAsyncMethod() => new();

    /// <summary>
    /// The scheduler this task belongs to. Only <see cref="Finished"/>, and an async method's task that finished
    /// without waiting, have none.
    /// </summary>
    internal TickScheduler Scheduler =>
        _scheduler ?? throw new UnreachableException("An unfinished async method's task has a scheduler.");

    /// <summary>Whether the task has finished, by completing, being cancelled or failing.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Whether the task finished by being cancelled.</summary>
    public bool IsCancelled { get; private set; }

    /// <summary>
    /// The failure to report to the unhandled sink, or null if something awaited it or it was cancelled.
    /// </summary>
    internal Exception? UnhandledFailure => _awaited || IsCancelled ? null : _failure?.SourceException;

    /// <summary>
    /// The scope-ended cancellation to report to the cut-short sink. Null if something awaited the task, or if a
    /// scope's ending didn't cancel it.
    /// </summary>
    internal OperationCanceledException? UnheardCancellation =>
        !_awaited && _failure?.SourceException is ScopeEndedException e ? e : null;

    /// <summary>Finishes the task normally.</summary>
    /// <exception cref="InvalidOperationException">The task has already finished.</exception>
    internal void Finish() => Settle(null);

    /// <summary>Finishes the task by cancelling it with <paramref name="exception"/>.</summary>
    /// <exception cref="InvalidOperationException">The task has already finished.</exception>
    internal void Cancel(OperationCanceledException exception)
    {
        IsCancelled = true;
        Settle(ExceptionDispatchInfo.Capture(exception));
    }

    /// <summary>Finishes the task by failing it with <paramref name="exception"/>.</summary>
    /// <exception cref="InvalidOperationException">The task has already finished.</exception>
    internal void Fail(Exception exception) => Settle(ExceptionDispatchInfo.Capture(exception));

    /// <summary>
    /// Finishes the task with <paramref name="failure"/>, or normally if it is null, and queues the continuations of
    /// its awaiters.
    /// </summary>
    private void Settle(ExceptionDispatchInfo? failure)
    {
        if (IsFinished)
        {
            throw new InvalidOperationException("A TickTask finishes only once.");
        }
        IsFinished = true;
        _failure = failure;

        // Without a scheduler, nothing awaits this task and no run can report it, so a failure or cancellation throws
        // to its caller.
        if (_scheduler is null)
        {
            Debug.Assert(_continuations.Count == 0);
            failure?.Throw();
            return;
        }

        // Reported at the end of the run, in case nothing has awaited it by then.
        if (failure is not null)
        {
            _scheduler.Settled(this);
        }
        foreach (Action continuation in _continuations)
        {
            _scheduler.Add(continuation);
        }
        _continuations.Clear();
    }

    /// <summary>
    /// Gives this task the scheduler of the task it awaits, so that the tasks of one async method share a scheduler.
    /// </summary>
    /// <exception cref="InvalidOperationException">The task already has a different scheduler.</exception>
    internal void AdoptScheduler(TickScheduler scheduler)
    {
        _scheduler ??= scheduler;
        if (_scheduler != scheduler)
        {
            throw new InvalidOperationException("An async method awaited TickTasks of two schedulers.");
        }
    }

    /// <summary>Gets the awaiter that async methods use to await this task.</summary>
    public Awaiter GetAwaiter() => new(this);

    /// <summary>
    /// The awaiter for a <see cref="TickTask"/>. Its continuations run after the task finishes, later in the scheduler
    /// call in which it finished, or in the next call if it finished between calls.
    /// </summary>
    public readonly struct Awaiter : INotifyCompletion
    {
        internal Awaiter(TickTask task) => Task = task;

        internal TickTask Task { get; }

        /// <summary>Whether the task has finished, in which case awaiting it continues at once.</summary>
        public bool IsCompleted => Task.IsFinished;

        /// <summary>
        /// Makes <paramref name="continuation"/> run after the task finishes, as the awaiter's summary says.
        /// </summary>
        /// <exception cref="InvalidOperationException">The task has already finished.</exception>
        public void OnCompleted(Action continuation)
        {
            if (Task.IsFinished)
            {
                throw new InvalidOperationException("The TickTask has already finished.");
            }
            Debug.Assert(Task._scheduler is not null, "An unfinished async method's task has a scheduler.");
            // An awaiter takes over the task's failure, so the scheduler doesn't report it as unhandled.
            Task._awaited = true;
            Task._continuations.Add(continuation);
        }

        /// <summary>Rethrows the task's failure or cancellation, if it has one. A TickTask has no result.</summary>
        /// <exception cref="InvalidOperationException">The task hasn't finished.</exception>
        public void GetResult()
        {
            if (!Task.IsFinished)
            {
                throw new InvalidOperationException("The TickTask hasn't finished.");
            }
            // Rethrowing the failure hands it to the awaiting method, so it isn't reported as unhandled.
            Task._awaited = true;
            Task._failure?.Throw();
        }
    }
}
