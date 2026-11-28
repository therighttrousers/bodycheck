namespace BodyCheck.Core.Tasks;

/// <summary>
/// The cancellation of a wait whose scope ended. The scheduler uses this type to tell a cancellation by a scope, which
/// it may report to its cut-short sink, from a cancellation by stopping, which it never reports.
/// </summary>
/// <remarks>
/// It is a cancellation, not a failure, so nothing reports it as an error. The cancellation travels up through the
/// methods that await the wait. The scheduler reports each task it reaches that nothing has awaited by the end of the
/// call in which the task was cancelled, which is usually the outermost method's task, not the wait. If a method
/// catches the cancellation, nothing is reported. If something awaits a reported task later, such as
/// <see cref="ITick.All"/>, the awaiting task is cancelled with the same exception and may be reported in turn.
/// </remarks>
internal sealed class ScopeEndedException() : OperationCanceledException("The scope of the tick waited on has ended.");
