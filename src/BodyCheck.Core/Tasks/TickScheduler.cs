namespace BodyCheck.Core.Tasks;

/// <summary>
/// Runs tasks that wait on time. The owner calls <see cref="Run"/> once for each tick, and the tasks that it resumes
/// run during that call. The owner gives tasks <see cref="Tick"/> to wait on. When the owner is done with the
/// scheduler, it calls <see cref="Stop"/>, which unwinds every wait.
/// </summary>
/// <param name="unhandled">
/// Receives each failure that nothing has awaited, and each exception that a scope condition throws.
/// </param>
/// <param name="cutShort">Receives each scope-ended cancellation that nothing has awaited. Optional.</param>
/// <remarks>
/// Tasks resume only during a call to <see cref="Run"/>, <see cref="EndScopes"/> or <see cref="Stop"/>. The sinks are
/// called during those calls, on the calling thread, at the end of the call.
/// A failed task counts as unhandled if nothing has awaited it by the end of the call in which it failed. Awaiting it
/// later doesn't prevent the report, and fails the awaiting task too, which may be reported in turn, so one failure can
/// reach a sink more than once. A scope-ended cancellation follows the same rule for <c>cutShort</c>, and without
/// <c>cutShort</c> it isn't reported. Cancellations from <see cref="Stop"/> are never reported.
/// Each scope condition that throws is reported once per call.
/// If a sink throws, the call throws that exception after the tasks have resumed. <see cref="Run"/> and
/// <see cref="Stop"/> never throw a task's failure.
/// </remarks>
public sealed class TickScheduler(Action<Exception> unhandled, Action<OperationCanceledException>? cutShort = null)
{
    // Continuations of tasks that have finished. They run in order during a call that settles tasks, so tasks resume
    // in the order they finished.
    private readonly Queue<Action> _queue = new();

    // Waits that have not yet ended, with the time each is due and the condition of its scope, if any.
    private readonly List<(TickTask Task, double Due, Func<bool>? Condition)> _waits = [];

    // Failed and cancelled tasks, and conditions that threw, to report at the end of the call, in the order they were
    // added. A null task marks a condition that threw.
    private readonly List<(TickTask? Task, Exception? Exception)> _failures = [];

    // Conditions that have thrown during this call. A condition is checked for every wait in its scope, so this keeps
    // a throwing condition from reporting once per wait.
    private readonly HashSet<Func<bool>> _conditionsThrown = new(ReferenceEqualityComparer.Instance);

    private double _time;

    private float _dt;

    // Set during Run, EndScopes and Stop, so that a call can't start while another is in progress.
    private bool _running;

    // Set by Stop. Once stopped, Run throws, and every wait is cancelled.
    private bool _stopped;

    /// <summary>The tick with no scope, whose waits end only when they are due or the scheduler stops.</summary>
    public ITick Tick => field ??= new ScopedTick(this, null);

    /// <summary>Queues the continuation of a task that finished, to run during the current call.</summary>
    internal void Add(Action continuation) => _queue.Enqueue(continuation);

    /// <summary>
    /// Records a task that failed or was cancelled, to report at the end of the current call if nothing has awaited it.
    /// </summary>
    internal void Settled(TickTask task) => _failures.Add((task, null));

    /// <summary>
    /// Starts a wait of <paramref name="seconds"/> under <paramref name="condition"/>. The wait finishes when it is
    /// due. It is cancelled if the condition doesn't hold when the wait is made, or when a later call to
    /// <see cref="Run"/> or <see cref="EndScopes"/> finds that it doesn't hold, even if the wait is due. It is also
    /// cancelled at once if the scheduler has stopped.
    /// </summary>
    internal TickTask Wait(float seconds, Func<bool>? condition)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        var task = new TickTask(this);
        if (_stopped)
        {
            task.Cancel(Stopped());
        }
        // A wait made in a scope that has already ended is cancelled now, not queued, so its scope never runs it.
        else if (!Evaluate(condition))
        {
            task.Cancel(new ScopeEndedException());
        }
        else
        {
            _waits.Add((task, _time + seconds, condition));
        }
        return task;
    }

    /// <summary>
    /// The length, in seconds, of the tick being run, or of the last tick run when no run is in progress.
    /// </summary>
    internal float Dt => _dt;

    /// <summary>The total time, in seconds, that has run, including the tick being run.</summary>
    internal double Time => _time;

    /// <summary>
    /// Stops the scheduler, cancelling every wait. The methods that await the waits unwind through their <c>using</c>
    /// and <c>finally</c> blocks within this call, while what their cleanup needs still exists. Calling this again does
    /// nothing.
    /// </summary>
    /// <remarks>
    /// After stopping, <see cref="Run"/> throws. A wait made after stopping, such as by a <c>finally</c> block that
    /// waits, is cancelled at once. A cleanup that throws fails its method's task. That failure goes to the unhandled
    /// sink, after everything has unwound, if nothing awaits the task.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The scheduler is running.</exception>
    public void Stop()
    {
        if (_running)
        {
            throw new InvalidOperationException("A TickScheduler can't be stopped while it runs.");
        }
        if (_stopped)
        {
            return;
        }
        _stopped = true;
        _running = true;
        try
        {
            foreach ((TickTask task, double _, Func<bool>? _) in _waits)
            {
                task.Cancel(Stopped());
            }
            // Cancelling queues the continuations of the cancelled tasks, which RunQueued runs next, so that their
            // finally blocks run.
            _waits.Clear();
            RunQueued();
            ReportUnhandled();
        }
        finally
        {
            _running = false;
        }
    }

    private static OperationCanceledException Stopped() => new("The TickScheduler was stopped.");


    /// <summary>
    /// Runs a tick: advances time by <paramref name="dt"/> seconds, finishes the waits that come due, and resumes the
    /// tasks that finished. Call this once for each tick, with the tick's length. Should be positive.
    /// </summary>
    /// <remarks>
    /// A run settles every wait before any continuation runs. It cancels a wait whose scope has ended, even if the wait
    /// is due, and finishes a wait that is due. Then it runs continuations until none are left, so the tasks resume in
    /// the order their waits were made, and a chain of tasks that finish at once runs to its end in this run. It
    /// reports unhandled failures and cut-short cancellations at the end of the call.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The scheduler is running or has stopped.</exception>
    public void Run(float dt)
    {
        if (_running)
        {
            throw new InvalidOperationException("The TickScheduler is already running.");
        }
        if (_stopped)
        {
            throw new InvalidOperationException("The TickScheduler has stopped.");
        }
        _running = true;
        try
        {
            _dt = dt;
            _time += dt;
            // A wait due up to half a tick after this run's end finishes now, so a wait finishes in the tick that ends
            // nearest its due time, and rounding never adds a tick.
            SettleWaits(dueBy: _time + dt / 2);
            RunQueued();
            ReportUnhandled();
        }
        finally
        {
            _running = false;
        }
    }

    /// <summary>
    /// Cancels the waits whose scope has ended, and resumes the tasks that they cancelled. Time does not advance, and
    /// no wait finishes.
    /// </summary>
    /// <remarks>
    /// Call this after a scope's condition stops holding, so that the tasks in that scope unwind now, while what their
    /// cleanup needs still exists, such as an entity about to be removed. It reports to the sinks at the end of the
    /// call, as <see cref="Run"/> does.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The scheduler is running.</exception>
    public void EndScopes()
    {
        if (_running)
        {
            throw new InvalidOperationException("The TickScheduler is already running.");
        }
        if (_stopped)
        {
            return;
        }
        _running = true;
        try
        {
            SettleWaits(dueBy: null);
            RunQueued();
            ReportUnhandled();
        }
        finally
        {
            _running = false;
        }
    }

    private void RunQueued()
    {
        try
        {
            while (_queue.TryDequeue(out Action? continuation))
            {
                continuation();
            }
        }
        catch
        {
            // A continuation throws only if the tasks have a bug, since the method builder turns a method's exception
            // into a failed task. The queue can't be trusted then, so drop what is still queued, so that none resumes
            // after the call that threw.
            _queue.Clear();
            throw;
        }
    }

    private void ReportUnhandled()
    {
        // Copied and cleared first, so that if a sink throws, nothing is reported twice.
        List<(TickTask? Task, Exception? Exception)> failures = [.. _failures];
        _failures.Clear();
        _conditionsThrown.Clear();
        foreach ((TickTask? task, Exception? exception) in failures)
        {
            // A failed condition has no task, so its exception is reported as it is.
            if ((task?.UnhandledFailure ?? exception) is Exception e)
            {
                unhandled(e);
            }
            else if (task?.UnheardCancellation is OperationCanceledException cancellation)
            {
                cutShort?.Invoke(cancellation);
            }
        }
    }

    /// <summary>
    /// Returns whether <paramref name="condition"/> is null or returns <c>true</c>. If the condition throws, this 
    /// records the exception for reporting and returns <c>false</c>.
    /// </summary>
    private bool Evaluate(Func<bool>? condition)
    {
        if (condition is null)
        {
            return true;
        }
        try
        {
            return condition();
        }
        catch (Exception e)
        {
            // The condition is the caller's code. Its exception goes to the unhandled sink, as it would if the caller
            // hadn't caught it, and each condition is reported once per call.
            if (_conditionsThrown.Add(condition))
            {
                _failures.Add((null, e));
            }
            return false;
        }
    }

    /// <summary>
    /// Settles the waits in the order they were made. A wait whose scope has ended is cancelled, even if it is due. A
    /// wait due by <paramref name="dueBy"/> finishes, and a null <paramref name="dueBy"/> finishes none. The waits
    /// still pending stay in the list.
    /// </summary>
    private void SettleWaits(double? dueBy)
    {
        // Compact the list in place, keeping only the waits that are still pending.
        int kept = 0;
        for (int i = 0; i < _waits.Count; i++)
        {
            (TickTask task, double due, Func<bool>? condition) = _waits[i];
            if (!Evaluate(condition))
            {
                task.Cancel(new ScopeEndedException());
            }
            else if (due <= dueBy)
            {
                task.Finish();
            }
            else
            {
                _waits[kept++] = _waits[i];
            }
        }
        _waits.RemoveRange(kept, _waits.Count - kept);
    }
}
