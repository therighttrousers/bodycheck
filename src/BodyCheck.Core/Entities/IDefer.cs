namespace BodyCheck.Core.Entities;

/// <summary>
/// Queues work that must wait until the entities have stepped, or until the engine's step has finished. Controllers act
/// with forces and impulses, which the engine applies in its step, so no controller sees what another did in the same
/// tick, whatever order they run in. A change that applies at once would break that, so queue it instead of changing
/// a body directly. If the entities' steps fail partway through a tick, that tick's deferred actions never run.
/// </summary>
public interface IDefer
{
    /// <summary>
    /// Queues <paramref name="action"/> to run once every entity has stepped, before the engine's step. Use this to
    /// move bodies or change their state.
    /// </summary>
    void RunAfterEntitySteps(Action action);

    /// <summary>
    /// Queues <paramref name="action"/> to run at the start of the next tick, before any entity steps, whether that
    /// tick is played or paused. Use this for a change that controllers in this tick must not see, even in the engine's
    /// step, such as a change of gravity they have reckoned with. On a paused tick the engine doesn't step, so the
    /// action runs before the engine next steps.
    /// </summary>
    void RunAfterPhysicsStep(Action action);
}
