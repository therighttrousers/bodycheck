using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="JumpAction"/> is tuned. Supply functions that read the current features. Each is called whenever
/// its value is used, so a change takes effect at once.
/// </summary>
public sealed record JumpTuning
{
    /// <summary>The speed that a jump gives the body, relative to the ground. Should be positive.</summary>
    public required Func<float> Speed { get; init; }
    /// <summary>How long, in game seconds, the thrust lasts while the jump is held.</summary>
    public required Func<float> ThrustTime { get; init; }
    /// <summary>The extra upward force while thrusting, as a fraction of the body's weight.</summary>
    public required Func<float> ThrustFrac { get; init; }

    /// <summary>The tuning for a player's jump, read from the player's features.</summary>
    public static JumpTuning Player { get; } = new()
    {
        Speed = () => Features.Current.PlayerJumpSpeed,
        ThrustTime = () => Features.Current.PlayerJumpThrustTime,
        ThrustFrac = () => Features.Current.PlayerJumpThrustFrac,
    };
}

/// <summary>
/// Makes a walking body jump, and thrusts it upward while the jump is held. The controller decides when to jump, such
/// as after the player's coyote time or a buffered press. The action doesn't check that the body is on the ground.
/// A controller passes the intent, so a script can drive the action too. Call <see cref="Apply"/> once per step, and
/// <see cref="Interrupt"/> to end a jump early.
/// </summary>
public sealed class JumpAction(WalkerEntity entity, JumpTuning tuning)
{
    private Vector3 _lastGroundVelocity = Vector3.Zero;

    private float _thrustTimeLeft;

    /// <summary>
    /// Whether a jump's thrust is still running. It stays true from the tick of the jump until the thrust time runs
    /// out, the body starts to fall while the jump is held, or <see cref="Interrupt"/> is called, whether or not the
    /// jump is held. Use this to avoid starting a new jump during a thrust.
    /// </summary>
    public bool Thrusting => _thrustTimeLeft > 0;

    /// <summary>
    /// Applies a jump if <paramref name="jumps"/> is true, and the thrust while <paramref name="held"/> is true and a
    /// thrust is running. Returns the change in the body's velocity that this step's jump or thrust causes. The change
    /// doesn't show in the body's velocity until after the engine's step, so callers add it to a prediction. What the
    /// body carries is pushed up with it, and shares the change.
    /// </summary>
    public Vector3 Apply(bool jumps, bool held, float gameDt)
    {
        // Remember the ground's velocity on the last tick on it. The body may jump after leaving the ground, in coyote
        // time, and whatever it gained or lost against the ground since is undone.
        if (entity.OnGround)
        {
            _lastGroundVelocity = entity.GroundVelocity;
        }
        Vector3 deltaV = Step(jumps, held, gameDt);
        _thrustTimeLeft = Math.Max(0, _thrustTimeLeft - gameDt);
        return deltaV;
    }

    /// <summary>Ends any thrust now. Call this when something cancels the jump, such as a phase.</summary>
    public void Interrupt()
    {
        _thrustTimeLeft = 0;
    }

    private Vector3 Step(bool jumps, bool held, float gameDt)
    {
        if (jumps)
        {
            // Measure the speed relative to the ground as it was on the last tick on it, so that a jump from a moving
            // platform, or in coyote time, adds the same speed.
            var relativeVelocityY = entity.LinearVelocity.Y - _lastGroundVelocity.Y;
            var impulse = new Vector3(0, entity.Mass * (tuning.Speed() - relativeVelocityY), 0);
            entity.ApplyCentralImpulse(impulse);
            // The support receives the opposite impulse, so the jump's momentum comes from the support.
            entity.Support?.ApplyCentralImpulse(-impulse);
            _thrustTimeLeft = tuning.ThrustTime() + gameDt; // + gameDt to include this tick

            entity.RaiseCue(EntityCue.Jumped);

            return impulse / entity.LoadedMass;
        }

        // The thrust starts on the tick after the jump, since the jump returns before applying any thrust.
        if (!held)
        {
            return Vector3.Zero;
        }

        // Cancel the thrust when the body stops rising, for example because it hit a ceiling.
        if (entity.LinearVelocity.Y <= 0)
        {
            _thrustTimeLeft = 0;
        }

        if (_thrustTimeLeft > 0)
        {
            // The last tick gets only the part of the force that the remaining thrust time covers, so the thrust adds
            // the same speed whatever the tick lengths in game time.
            float share = Math.Min(1, _thrustTimeLeft / gameDt);
            var force = new Vector3(0, share * tuning.ThrustFrac() * entity.Weight, 0);
            entity.ApplyCentralForce(force);
            entity.Support?.ApplyCentralForce(-force);
            return force * gameDt / entity.LoadedMass;
        }
        return Vector3.Zero;
    }
}
