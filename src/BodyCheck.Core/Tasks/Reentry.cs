namespace BodyCheck.Core.Tasks;

/// <summary>What a <see cref="ReentrantTask"/> does with a request that arrives while a run is in progress.</summary>
/// <remarks>
/// Work that can run alongside any run in progress needs no policy. Start it without a <see cref="ReentrantTask"/>.
/// </remarks>
public enum Reentry
{
    /// <summary>Returns the run in progress, so the request shares it and no second run starts.</summary>
    Join,

    /// <summary>
    /// Starts a run once the run in progress, and any queued before it, have finished. If an earlier run fails or is
    /// cancelled, this run fails or is cancelled with it, and its start function is never called.
    /// </summary>
    Queue,
}

/// <summary>
/// Runs a piece of work with a rule for overlapping requests, so that a run of it starts only when the policy allows.
/// Use this for an action that must not overlap itself, such as opening a door while it is already opening.
/// </summary>
/// <remarks>
/// A request made while a run is starting throws an <see cref="InvalidOperationException"/>, under every policy, even
/// when no other run is in progress, so the mistake shows the first time. A run is starting until its start function
/// returns, which an async start function does at its first wait. A run that <see cref="Reentry.Queue"/> queues behind
/// one in progress starts later, so the exception fails that run's task instead of throwing to a requester, and the
/// unhandled sink receives it if nothing awaits it.
/// <para>
/// One instance can serve several kinds of request, such as opening and closing a door. Those requests then count as
/// runs of the same work, so with <see cref="Reentry.Join"/>, a request for one kind made while another runs gets that
/// run and starts nothing.
/// </para>
/// <para>
/// A request can also reach the instance indirectly, through other requests that share it. Shared work should call the
/// work itself, not a request. A door's toggle, for example, starts the work of opening, not a request to open.
/// </para>
/// </remarks>
public sealed class ReentrantTask(Reentry reentry)
{
    private TickTask? _run;

    private bool _starting;

    /// <summary>
    /// Returns the task of a run of <paramref name="start"/>, following the <see cref="Reentry"/> policy when a run is
    /// already in progress. Call this once per request.
    /// </summary>
    /// <param name="start">
    /// Makes the work. It isn't called for a request that joins a run. With <see cref="Reentry.Queue"/>, it is called
    /// later, in the scheduler run in which the earlier runs finish.
    /// </param>
    /// <exception cref="InvalidOperationException">A request is made while a run is starting.</exception>
    public TickTask Run(Func<TickTask> start)
    {
        if (_starting)
        {
            throw new InvalidOperationException(
                "A ReentrantTask was asked for a run while starting one, which no policy can serve. Call the work itself.");
        }
        return reentry switch
        {
            Reentry.Join => _run is { IsFinished: false } ? _run : _run = Start(start),
            // Each queued run replaces _run, so a later request queues behind it.
            Reentry.Queue => _run = _run is { IsFinished: false } last ? After(last, start) : Start(start),
        };
    }

    private TickTask Start(Func<TickTask> start)
    {
        // With Queue, the new run would wait for the run that waits for it, and other requests would lose track of
        // which run is in progress. Throwing on every such request, not only when another run is in progress, makes the
        // mistake show the first time.
        _starting = true;
        try
        {
            return start();
        }
        finally
        {
            _starting = false;
        }
    }

    private async TickTask After(TickTask last, Func<TickTask> start)
    {
        await last;
        await Start(start);
    }
}
