using System.Runtime.CompilerServices;

namespace BodyCheck.Core.Tasks;

/// <summary>
/// The builder that the compiler uses for an async method that returns a <see cref="TickTask"/>. Code doesn't call it
/// directly.
/// </summary>
/// <remarks>
/// The method runs at once, up to its first await of a task that hasn't finished. The method's task then takes that
/// task's scheduler, and the method resumes during a call to that scheduler. A method that throws an
/// <see cref="OperationCanceledException"/>, such as by awaiting a cancelled task, cancels its task rather than failing
/// it, so cancelling a chain isn't reported as a failure.
/// </remarks>
public struct TickTaskMethodBuilder
{
    // Created on first use, by the Task property.
    private TickTask? _task;

    // The method's state machine, boxed on its first await.
    private IAsyncStateMachine? _stateMachine;

    /// <summary>Creates a builder for one async method call.</summary>
    public static TickTaskMethodBuilder Create() => default;

    /// <summary>The task that the async method returns.</summary>
    public TickTask Task => _task ??= TickTask.ForAsyncMethod();

    /// <summary>Runs the method at once, as async methods do.</summary>
    public readonly void Start<TStateMachine>(ref TStateMachine stateMachine)
        where TStateMachine : IAsyncStateMachine =>
        stateMachine.MoveNext();

    /// <summary>
    /// Keeps the state machine. The boxed copy calls this on its own builder, so that the builder knows which box it
    /// is.
    /// </summary>
    public void SetStateMachine(IAsyncStateMachine stateMachine) => _stateMachine = stateMachine;

    /// <summary>Finishes the task normally when the method returns.</summary>
    public void SetResult() => Task.Finish();

    /// <summary>
    /// Cancels the task if the method throws an <see cref="OperationCanceledException"/>, and fails it otherwise.
    /// </summary>
    public void SetException(Exception exception)
    {
        if (exception is OperationCanceledException cancellation)
        {
            Task.Cancel(cancellation);
        }
        else
        {
            Task.Fail(exception);
        }
    }

    /// <summary>
    /// Makes the method resume when the awaited <see cref="TickTask"/> finishes. The awaited task must belong to the
    /// same scheduler as the others that the method awaits.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The method awaits something other than a <see cref="TickTask"/>, or a TickTask of another scheduler than the
    /// method's other awaited tasks.
    /// </exception>
    public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
        where TAwaiter : INotifyCompletion
        where TStateMachine : IAsyncStateMachine
    {
        if (awaiter is not TickTask.Awaiter tickAwaiter)
        {
            // The compiler calls this inside the method's try, so this exception fails the method's task rather than
            // reaching its caller.
            throw new InvalidOperationException(
                $"An async method that returns a TickTask can await only TickTasks, not {typeof(TAwaiter)}, " +
                "which would resume it off the tick.");
        }

        // Creates the task before boxing copies this builder, so that both builders share it. The method's caller reads
        // Task from this builder only after the first await returns control, and would otherwise get a second task.
        Task.AdoptScheduler(tickAwaiter.Task.Scheduler);

        // A struct state machine is passed by reference, and lives on the stack of the method, which returns at its
        // first await. Box it once, on the first await, so that it outlives that frame and every resumption runs the
        // same copy. If the state machine is a class, as in a Debug build, the box is the same object,
        // and SetStateMachine does nothing.
        if (_stateMachine is null)
        {
            IAsyncStateMachine box = stateMachine;
            box.SetStateMachine(box);
            _stateMachine = box;
        }
        tickAwaiter.OnCompleted(_stateMachine.MoveNext);
    }

    /// <summary>Does the same as <see cref="AwaitOnCompleted{TAwaiter, TStateMachine}"/>.</summary>
    public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
        where TAwaiter : ICriticalNotifyCompletion
        where TStateMachine : IAsyncStateMachine =>
        AwaitOnCompleted(ref awaiter, ref stateMachine);
}
