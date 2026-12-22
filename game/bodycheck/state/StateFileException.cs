using System;

namespace BodyCheck.State;

/// <summary>
/// Thrown when a save or the user's state can't be read, written or deleted. Its message names the file and the reason,
/// so it can be logged on its own.
/// </summary>
public class StateFileException : Exception
{
    public StateFileException(string message) : base(message) { }
    public StateFileException(string message, Exception innerException) : base(message, innerException) { }
}
