using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Freezes a body in place for a time: gravity and pushes don't move it. The body stays in contact with what it touches,
/// so a frozen body on the ground is still on the ground. The controller decides what else the body doesn't do while
/// frozen. Call <see cref="Apply"/> once per step.
/// </summary>
public sealed class FreezeAction
{
    private readonly Entity _entity;
    private float _frozenLeft;

    /// <summary>Prepares to freeze <paramref name="entity"/>, which mustn't be frozen by anything else.</summary>
    public FreezeAction(Entity entity)
    {
        _entity = entity;
        // A frozen kinematic body has contacts with the tiles while the project's Jolt setting
        // generate_all_kinematic_contacts is on. A frozen static body, Godot's default, has none.
        _entity.FreezeMode = RigidBody3D.FreezeModeEnum.Kinematic;
    }

    /// <summary>Whether the body is frozen, from a call to start a freeze until its time runs out.</summary>
    public bool IsFrozen => _frozenLeft > 0;

    /// <summary>
    /// Freezes the body now for <paramref name="time"/>, in game seconds, replacing any freeze already under way. Don't
    /// call it for a body that something is about to move: call <see cref="StartAfterMove"/>.
    /// </summary>
    public void Start(float time)
    {
        _frozenLeft = time;
        _entity.Freeze = IsFrozen;
    }

    /// <summary>
    /// Starts a freeze of <paramref name="time"/>, in game seconds, for a body that is moved after the entities have
    /// stepped. The engine moves a frozen, kinematic body to a new place over a step, with the velocity that takes,
    /// which would fling what it touches along with it. So the body unfreezes now, the engine's step teleports it, and
    /// it freezes after that step.
    /// </summary>
    public void StartAfterMove(float time, IDefer defer)
    {
        _frozenLeft = time;
        _entity.Freeze = false;
        defer.RunAfterPhysicsStep(() => _entity.Freeze = IsFrozen);
    }

    /// <summary>
    /// Counts the freeze down by <paramref name="gameDt"/>, and unfreezes the body when it ends. Returns whether the body
    /// was frozen in this step, which the step that ends the freeze counts as.
    /// </summary>
    public bool Apply(float gameDt)
    {
        if (!IsFrozen)
        {
            return false;
        }
        _frozenLeft = Math.Max(0, _frozenLeft - gameDt);
        // Only the end of a freeze changes the body here. A freeze that starts after a move must not take effect in
        // the tick of the move.
        if (!IsFrozen)
        {
            _entity.Freeze = false;
        }
        return true;
    }
}
