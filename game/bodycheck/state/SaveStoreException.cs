using System;

namespace BodyCheck.State;

/// <summary>
/// Thrown when <see cref="SaveStore"/> can't read, write or delete a save. Its message names the file and the reason, so
/// it can be logged on its own.
/// </summary>
public class SaveStoreException : Exception
{
    public SaveStoreException(string message) : base(message) { }
    public SaveStoreException(string message, Exception innerException) : base(message, innerException) { }
}
