using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>
/// A body that walks. It grips the ground with a joint, and <see cref="ApplyTraction"/> drives it along the ground.
/// </summary>
public partial class WalkerEntity : Entity
{
    #region Properties for AnimationTree advancement expressions
    /// <summary>
    /// How far the walker is through waking, for the animation tree's expressions. The controller sets it. A walker that
    /// never sleeps must set it to <see cref="WakeState.Awake"/>, because it starts as <see cref="WakeState.Asleep"/>.
    /// </summary>
    public WakeState WakeState { get; set; }
    /// <summary>
    /// Whether the walker counts as grounded, for the animation tree's expressions. The controller sets it, so it can
    /// differ from <see cref="Entity.OnGround"/>: the player's includes a leniency time after it leaves the ground.
    /// </summary>
    public bool IsGrounded { get; set; }
    /// <summary>Whether the walker is moving, for the animation tree's expressions.</summary>
    public bool IsMoving { get; set; }
    /// <summary>Whether the walker is jumping, for the animation tree's expressions.</summary>
    public bool IsJumping { get; set; }
    /// <summary>
    /// The walker's horizontal speed over the ground it stands on, so that a body carried by a moving platform doesn't
    /// count as moving.
    /// </summary>
    public float GroundSpeed => LinearVelocity.X - GroundVelocity.X;
    /// <summary>
    /// The direction the walker faces: -1 or 1, or 0 to face the camera, as the player's controller sets it in the air.
    /// The visual turns to face this way.
    /// </summary>
    public float Facing { get; set; }
    #endregion

    /// <summary>
    /// How far the ground contact can move vertically before the grip is re-anchored to it, in tiles.
    /// </summary>
    private const float GripDrift = 0.05f;

    /// <summary>The joint that connects the walker to the ground it grips.</summary>
    private readonly Generic6DofJoint3D _grip;
    private bool _gripAnchored;
    private Entity? _gripAnchor;
    private Vector3 _gripPoint;

    /// <summary>
    /// Creates a walker's body. Supply a tuning with the walker's size, mass and layers, such as
    /// <see cref="BodyTuning.Robot"/>.
    /// </summary>
    public WalkerEntity(string id, BodyTuning tuning, Node3D? visual = null)
        : base(id, tuning, visual)
    {
        _grip = Joints.FreeJoint();
        AddChild(_grip);
    }

    /// <summary>
    /// Drives the walker along the ground toward <paramref name="targetSpeed"/>, with at most
    /// <paramref name="maxForce"/>. The target speed is relative to the ground the walker stands on, and the motor
    /// pushes that ground the other way equally. The engine applies it in this tick's step, as a motor's target speed
    /// and force limit. Call this each tick. The drive stops when the walker isn't on the ground, or when
    /// <paramref name="maxForce"/> isn't positive.
    /// </summary>
    public void ApplyTraction(float targetSpeed, float maxForce)
    {
        if (!OnGround || GroundContact is not Vector3 groundContact || maxForce <= 0)
        {
            _grip.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, false);
            return;
        }

        // The grip is re-anchored when the support changes or the contact drifts, so that it stays at the contact
        // point.
        if (!_gripAnchored || Support != _gripAnchor || MathF.Abs(ToGlobal(_gripPoint).Y - groundContact.Y) > GripDrift)
        {
            _gripAnchored = true;
            _gripAnchor = Support;
            _gripPoint = ToLocal(groundContact);
            Joints.Anchor(_grip, nodeA: Support, nodeB: this, groundContact);
        }
        _grip.SetParamX(Generic6DofJoint3D.Param.LinearMotorTargetVelocity, targetSpeed);
        _grip.SetParamX(Generic6DofJoint3D.Param.LinearDriveForceLimit, maxForce);
        _grip.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, true);
    }

    /// <summary>Also drops the grip's anchor when it is <paramref name="removed"/>.</summary>
    internal override void EntityRemoved(Entity removed)
    {
        base.EntityRemoved(removed);
        if (_gripAnchor == removed)
        {
            _gripAnchored = false;
            _gripAnchor = null;
        }
    }

    /// <summary>Also turns off the grip's motor.</summary>
    protected override void DisableMotors()
    {
        base.DisableMotors();
        _grip.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, false);
    }

    /// <summary>Runs the controller, then updates the animation.</summary>
    protected override void Control(float gameDt, float realDt, IDefer defer)
    {
        base.Control(gameDt, realDt, defer);
        UpdateAnimation(gameDt);
    }

    /// <summary>
    /// Turns the visual toward <see cref="Facing"/>, and drives the animation tree from the ground speed.
    /// </summary>
    private void UpdateAnimation(float gameDt)
    {
        if (Visual is null) return;

        var rot = Visual.Rotation;
        var target = 0.5f * MathF.PI * Facing;
        var newYaw = Mathf.MoveToward(rot.Y, target, 15 * gameDt);
        Visual.Rotation = new Vector3(rot.X, newYaw, rot.Z);

        if (AnimationTree is not null)
        {
            AnimationTree.Set("parameters/Move/BlendSpace1D/blend_position", Math.Abs(GroundSpeed));
            AnimationTree.Set("parameters/Move/TimeScale/scale", Math.Clamp(Math.Abs(GroundSpeed), 0, 30));
        }
    }
}
