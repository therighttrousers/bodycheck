using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Moves a platform back and forth between two ends of a straight path, and confines it to that path. Call
/// <see cref="Apply"/> once per step. The platform thrusts three ways: against gravity, cancelling its own weight;
/// along the path, toward the end it is heading for; and across the path, back onto it. The last two are capped, so a
/// heavy enough load overpowers them. It publishes <see cref="StrainingEntity.Strain"/>, the share of its thrust limit
/// that goes to fighting something, such as a load that pushes it off its line or resists the drive.
/// </summary>
public sealed class PlatformController : IController<StrainingEntity>
{
    private readonly StrainingEntity _entity;
    private readonly Vector2 _rangeA;
    private readonly Vector2 _rangeB;
    private readonly float _length;
    private readonly Vector2 _along;
    private readonly Vector2 _across;
    private bool _towardB = true;
    private readonly StallDetector _stall = new(new StallTuning
    {
        MinSpeed = () => Features.Current.PlatformStallSpeed,
        MaxTime = () => Features.Current.PlatformStallTime,
    });
    private float _lastDrive;
    private Vector2 _lastHeading;
    private Vector2 _lastVelocity;
    private float _lastDt;

    /// <summary>
    /// Creates a controller that moves <paramref name="entity"/> between <paramref name="rangeA"/> and
    /// <paramref name="rangeB"/>. Supply two different points, since the direction of the path comes from them. The
    /// platform starts toward <paramref name="rangeB"/>.
    /// </summary>
    public PlatformController(StrainingEntity entity, Vector2 rangeA, Vector2 rangeB)
    {
        _entity = entity;
        _rangeA = rangeA;
        _rangeB = rangeB;
        _length = rangeA.DistanceTo(rangeB);
        _along = (rangeB - rangeA) / _length;
        _across = _along.Orthogonal();
        // For now, platforms are always on, just to show the face.
        entity.IsOn = true;
    }

    /// <summary>The platform that this controller moves.</summary>
    public StrainingEntity Entity => _entity;

    /// <summary>
    /// Drives the platform toward its current end, and reverses it at each end and at a stall between the ends. Call
    /// this once per step, with the game and real delta times.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        Features features = Features.Current;
        var position = new Vector2(_entity.Position.X, _entity.Position.Y);
        var velocity = new Vector2(_entity.LinearVelocity.X, _entity.LinearVelocity.Y);

        float fraction = (position - _rangeA).Dot(_along) / _length;
        // The platform turns a turn distance short of each end, so that it doesn't touch a wall there.
        float turnFraction = features.PlatformTurnDistance / _length;
        bool atEnd = _towardB ? fraction >= 1 - turnFraction : fraction <= turnFraction;

        // A stall reverses the platform only between the turns. Beyond them, the end it heads for is the way back onto
        // its line, so a stall there would send it the wrong way. A stall happens when something stops the platform on
        // the way, such as the player.
        bool between = fraction > turnFraction && fraction < 1 - turnFraction;
        bool stalled = _stall.Update(velocity.Dot(_towardB ? _along : -_along), gameDt);

        if (atEnd || (stalled && between))
        {
            _towardB = !_towardB;
            _stall.Reset();
        }

        // The caps don't depend on the gravity scale, so a platform pushes as hard while a phase's grab is on it.
        float unscaledWeight = _entity.Mass * Constants.Gravity;

        float maxThrustFrac = features.PlatformCapacityPerTile / features.PlatformMassPerTile;

        Vector2 heading = _towardB ? _along : -_along;
        float distanceLeft = ((_towardB ? _rangeB : _rangeA) - position).Dot(heading);
        // The deceleration that the drive can give, which limits the speed near each end.
        float braking = features.PlatformBrakeFrac * maxThrustFrac * Constants.Gravity;
        // The braking curve aims past the end by the turn distance, so the target speed is still above zero where the
        // platform turns. A load can't stop it getting there.
        float targetSpeed = MathF.Min(
            features.PlatformTopSpeed,
            MathF.Sqrt(2 * braking * MathF.Max(0, distanceLeft + features.PlatformTurnDistance)));
        float maxThrust = maxThrustFrac * unscaledWeight;
        // Drive toward the target speed, within the thrust limit.
        float drive = Math.Clamp(
            _entity.Mass * features.PlatformDriveGain * (targetSpeed - velocity.Dot(heading)), -maxThrust, maxThrust);

        // Hold the platform on its path with a critically damped spring, which pulls it back onto the line between the
        // ends.
        float hold = Math.Clamp(
            Spring.CriticallyDampedForce(
                position.Dot(_across),
                velocity.Dot(_across),
                goal: _rangeA.Dot(_across),
                features.PlatformSmoothTime,
                _entity.Mass),
            -maxThrust,
            maxThrust);

        Vector2 thrust = drive * heading + hold * _across;
        _entity.ApplyCentralForce(new Vector3(thrust.X, thrust.Y, 0));
        // Cancel gravity, so that only the drive and the hold move the platform. The platform's weight doesn't change
        // from step to step, so this is a constant force, which lasts until it is removed. Setting the gravity scale to
        // 0 would do the same, but a phase's grab sets and restores the scale.
        _entity.ConstantForce = -_entity.Mass * _entity.GetGravity();

        // Strain is the share of the thrust limit that goes to fighting something: the larger of the hold and the drive
        // that didn't accelerate the platform. It is smoothed over time.
        float strain = MathF.Min(1, MathF.Max(MathF.Abs(hold), DriveStrain(velocity)) / maxThrust);
        _entity.Strain = Smoothing.Exponential(_entity.Strain, strain, features.PlatformStrainTime, gameDt);
        _lastDrive = drive;
        _lastHeading = heading;
        _lastVelocity = velocity;
        _lastDt = gameDt;
    }

    /// <summary>
    /// Returns the part of the last drive that did not accelerate the platform. A load that resists the platform
    /// shows up here, as strain. It is zero when something helped the drive, such as a load on a platform going down.
    /// </summary>
    private float DriveStrain(Vector2 velocity)
    {
        // No step has run yet, so there is no drive to compare with.
        if (_lastDt == 0)
        {
            return 0;
        }
        float acceleration = (velocity - _lastVelocity).Dot(_lastHeading) / _lastDt;
        return MathF.Max(0, _lastDrive - _entity.Mass * acceleration);
    }
}
