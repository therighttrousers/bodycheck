using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Flies a lampfly. A lampfly is off, resting on the ground, until the player first comes within
/// <see cref="Features.LampflyAutoTurnOnDistance"/> of it. It then turns on, and stays on. While it is on, it cancels
/// its weight, swings from side to side, and hovers around where it started in a small ellipse.
/// </summary>
/// <param name="entity">The lampfly's entity, which the controller flies.</param>
public sealed class LampflyController(SwitchEntity entity) : IController<SwitchEntity>
{
    private IWorldView _world = null!;
    private Vector3 _originalPosition;
    // The lampfly's phase in its swing and hover, in radians. It advances by the game time while the lampfly is on.
    private float _phase;

    /// <summary>
    /// Stores the world that the lampfly reads its saved state from, and shows its lights if the saved state says the
    /// lampfly is on.
    /// </summary>
    public void Ready(IWorldView world)
    {
        _world = world;
        _originalPosition = Entity.Position;
        // Start each lampfly at a random phase, so that lampflies that are on when the world is built don't move in
        // step.
        _phase = Random.Shared.NextSingle() * 2 * MathF.PI;
        // The world readies its controllers before it enters the scene tree, so the lights' animation tree sees the
        // saved value from its first step. A lampfly that is already on then shows its lights without playing turn_on.
        Entity.IsOn = State.IsOn;
    }

    /// <summary>
    /// Drops a lampfly that is off onto whatever is below it, without playing the fall. A lampfly that is on stays
    /// where the world's data puts it, where it hovers.
    /// </summary>
    public void RestoreGameState()
    {
        if (!State.IsOn)
        {
            Entity.MoveAndCollide(Vector3.Down * 1000);
        }
    }

    /// <summary>The lampfly's entity, which the controller flies.</summary>
    public SwitchEntity Entity { get; } = entity;

    private IGameState.ISwitchState State => _world.GameState.GetEntity<IGameState.ISwitchState>(Entity.Id);

    /// <summary>
    /// Turns the lampfly on if the player gets near, updates its animation members, and flies it if it is on.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        Features features = Features.Current;

        float distance = Boxes.Distance(
            _world.Player.Position.ToVector2(),
            Entity.Position.ToVector2(),
            _world.Player.HalfSize + Entity.HalfSize);
        if (distance < features.LampflyAutoTurnOnDistance)
        {
            State.IsOn = true;
        }

        // Update animations.
        Entity.IsOn = State.IsOn;

        if (!State.IsOn)
        {
            return;
        }

        _phase += gameDt;

        // Cancel the lampfly's weight. The weight doesn't change from step to step, so this is a constant force.
        Entity.ConstantForce = -Entity.Mass * Entity.GetGravity();

        // Swing from side to side. The tilt each way is half the arc.
        Entity.Rotation = new Vector3(0, 0, MathF.Sin(_phase) * MathF.PI * features.LampflySwingArc);

        // Steer toward a goal that moves around the original position in an ellipse, with limited thrust.
        var radii = new Vector2(features.LampflyHoverRadiusX, features.LampflyHoverRadiusY);
        Vector2 goal = _originalPosition.ToVector2() + radii * new Vector2(MathF.Cos(_phase), MathF.Sin(_phase));
        Vector2 force = Spring.CriticallyDampedForce(
            Entity.Position.ToVector2(),
            Entity.LinearVelocity.ToVector2(),
            goal,
            features.LampflySmoothTime,
            Entity.Mass);
        float maxThrust = features.LampflyMaxThrustFrac * Entity.Mass * Constants.Gravity;
        Entity.ApplyCentralForce(force.LimitLength(maxThrust).ToVector3(0));
    }
}
