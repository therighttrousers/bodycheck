using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The player's body, which <c>PlayerController</c> drives. While it stands on something and doesn't slip, its ground
/// friction is rough, so that it wins over what it stands on and grips what it carries. Otherwise its engine friction,
/// which is zero, lets it slide along walls, so that traction alone moves it. See docs/designs/movement.md.
/// </summary>
public partial class PlayerEntity : WalkerEntity
{
    /// <summary>
    /// Whether the player slips this tick, so that its ground friction isn't applied. Cleared once the friction is set.
    /// </summary>
    private bool _slipAfterEntitySteps;

    /// <summary>
    /// Creates the player's body. Supply a tuning with the player's size and layers, such as
    /// <see cref="BodyTuning.Player"/>.
    /// </summary>
    public PlayerEntity(string id, BodyTuning tuning, Node3D? visual = null)
        : base(id, tuning, visual)
    {
        // A frozen player is still on the ground, as the controller, the animation and scripts see it, because a frozen
        // kinematic body has contacts with the tiles while the project's Jolt setting generate_all_kinematic_contacts
        // is on. A frozen static body has none.
        FreezeMode = FreezeModeEnum.Kinematic;
    }

    /// <summary>
    /// Stops the ground friction for this tick, so that the player can slide. Call this during the tick. The flag is
    /// read after the entities have stepped.
    /// </summary>
    public void SlipAfterEntitySteps() => _slipAfterEntitySteps = true;

    /// <summary>
    /// Does nothing. The player's friction is set every tick after the entities have stepped, by
    /// <see cref="SetFrictionAfterEntitySteps"/>, instead.
    /// </summary>
    protected override void UpdateFrictionFromFeatures()
    {
    }

    /// <summary>
    /// Sets the friction after the entities have stepped: ground friction while the player stands on the ground and
    /// doesn't slip, and engine friction otherwise.
    /// </summary>
    protected override void SetFrictionAfterEntitySteps(IDefer defer)
    {
        defer.RunAfterEntitySteps(() =>
        {
            // A slip requested during the step is read here, after the entities have stepped, and then cleared.
            bool slips = _slipAfterEntitySteps;
            _slipAfterEntitySteps = false;
            // OnGround comes from the engine's last step, so it reflects the contact the player made then.
            if (!slips && OnGround && Tuning.GroundFriction?.Invoke() is float groundFriction)
            {
                SetFriction(groundFriction, rough: true);
            }
            else
            {
                SetFriction(Tuning.EngineFriction(), rough: false);
            }
        });
    }
}
