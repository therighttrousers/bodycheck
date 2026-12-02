using System;
using System.Runtime.ExceptionServices;

using GdUnit4.Core.Execution.Exceptions;

namespace BodyCheck.Tests;

/// <summary>Helpers for checking that code throws, and for passing exceptions on, in tests.</summary>
public static class Exceptions
{
    /// <summary>
    /// Runs the action it receives, and returns the exception it throws, which must be of type
    /// <typeparamref name="T"/>. Fails the test if the action throws nothing. An exception of another type is not
    /// caught. This exists because gdUnit4's <see cref="GdUnit4.Assertions.AssertThrown(Action)"/> checks the innermost
    /// exception, not the one thrown, so it can't check an exception that wraps another. The readers wrap exceptions to
    /// put a file's path in a parser's message.
    /// </summary>
    public static T Thrown<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T e)
        {
            return e;
        }
        throw new TestFailedException($"Expected {typeof(T).Name} to be thrown, but nothing was.");
    }

    /// <summary>
    /// Rethrows the exception it receives, with its original stack trace. Pass this as the unhandled handler of a
    /// <see cref="BodyCheck.Core.Tasks.TickScheduler"/> whose tasks aren't expected to fail. It is not a general error
    /// handler. It throws the failure out of the scheduler's run, which fails the test, but not at the point in the
    /// task where the exception was thrown.
    /// </summary>
    public static void Rethrow(Exception e) => ExceptionDispatchInfo.Throw(e);
}
