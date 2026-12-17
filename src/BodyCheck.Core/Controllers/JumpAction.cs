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

    /// <summary>
    /// Whether letting go of the jump stops the body's rise, by cancelling its upward velocity.
    /// </summary>
    public required Func<bool> StopOnRelease { get; init; }

    /// <summary>
    /// With <see cref="StopOnRelease"/>, the least that a jump rises, in tiles.
    /// Letting go earlier ends the thrust, and stops the rise once the jump has risen this far. Zero or more.
    /// </summary>
    public required Func<float> MinHeight { get; init; }

    /// <summary>The tuning for a player's jump, read from the player's features.</summary>
    public static JumpTuning Player { get; } = new()
    {
        Speed = () => Features.Current.PlayerJumpSpeed,
        ThrustTime = () => Features.Current.PlayerJumpThrustTime,
        ThrustFrac = () => Features.Current.PlayerJumpThrustFrac,
        StopOnRelease = () => Features.Current.PlayerJumpStopOnRelease,
        MinHeight = () => Features.Current.PlayerJumpMinHeight,
    };
}

/// <summary>
/// Makes a walking body jump, and thrusts it upward while the jump is held. With
/// <see cref="JumpTuning.StopOnRelease"/>, letting go of the jump before the apex stops the rise, once the jump has
/// risen <see cref="JumpTuning.MinHeight"/>. The controller decides when to jump, such as after the player's coyote
/// time or a buffered press. The action doesn't check that the body is on the ground.
/// A controller passes the intent, so a script can drive the action too. Call <see cref="Apply"/> once per step, and
/// <see cref="Interrupt"/> to end a jump early.
/// </summary>
public sealed class JumpAction(WalkerEntity entity, JumpTuning tuning)
{
    private Vector3 _lastGroundVelocity = Vector3.Zero;

    private float _thrustTimeLeft;
    // The body's Entity.ContactSteps when it last jumped, or null before its first jump.
    private long? _jumpContactSteps;
    // Whether a jump is under way: from the jump until it ends or is interrupted.
    private bool _jumping;
    // The body's height when it jumped.
    private float _jumpStartY;
    // Whether jump was let go of before the jump rose its minimum height, so that the rise stops when it has.
    private bool _stopPending;

    /// <summary>
    /// Whether a jump's thrust is still running. It is true from the tick of the jump until the thrust time runs out,
    /// jump is let go of, or the jump ends. A jump ends when jump is let go of, unless the rise must first reach
    /// <see cref="JumpTuning.MinHeight"/>. It also ends when the body stops rising, or when <see cref="Interrupt"/> is
    /// called.
    /// </summary>
    public bool Thrusting => _thrustTimeLeft > 0;

    /// <summary>
    /// Whether the body stands on the ground. It equals <see cref="Entity.OnGround"/>, except in the step after a jump.
    /// The engine then still reports the floor contact from before the jump, though the body has left the ground. Use
    /// this instead of <see cref="Entity.OnGround"/> for what a jump must not see as ground, such as coyote time.
    /// </summary>
    public bool OnGround => entity.OnGround && entity.ContactSteps != _jumpContactSteps + 1;

    /// <summary>
    /// Applies a jump if <paramref name="jumps"/> is true, and the thrust while <paramref name="held"/> is true and a
    /// thrust is running. The first step without <paramref name="held"/> ends the jump. With
    /// <see cref="JumpTuning.StopOnRelease"/>, the jump instead ends on the first such step on which it has risen
    /// <see cref="JumpTuning.MinHeight"/>, and that step stops the body's rise. Returns the change in the body's
    /// velocity that this step's jump, thrust or release causes. The change doesn't show in the body's velocity until
    /// after the engine's step, so callers add it to a prediction. What the body carries moves up with it, and shares
    /// the jump's and the thrust's changes, but not the release's.
    /// </summary>
    public Vector3 Apply(bool jumps, bool held, float gameDt)
    {
        // Remember the ground's velocity on the last tick on it. The body may jump after leaving the ground, in coyote
        // time, and whatever it gained or lost against the ground since is undone.
        if (OnGround)
        {
            _lastGroundVelocity = entity.GroundVelocity;
        }
        Vector3 deltaV = Step(jumps, held, gameDt);
        _thrustTimeLeft = Math.Max(0, _thrustTimeLeft - gameDt);
        return deltaV;
    }

    /// <summary>
    /// Ends the jump now: its thrust stops, and letting go of jump no longer stops the rise. Call this when something
    /// cancels the jump, such as a phase.
    /// </summary>
    public void Interrupt()
    {
        _thrustTimeLeft = 0;
        _jumping = false;
        _stopPending = false;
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
            _jumpContactSteps = entity.ContactSteps;

            _jumping = true;
            _jumpStartY = entity.Position.Y;
            _stopPending = false;
            return impulse / entity.LoadedMass;
        }

        if (!_jumping)
        {
            return Vector3.Zero;
        }

        // The jump ends when the body stops rising, for example at the apex or against a ceiling. So letting go only
        // ever stops a rise, and never a fall.
        if (entity.LinearVelocity.Y <= 0)
        {
            Interrupt();
            return Vector3.Zero;
        }

        if (!held && !tuning.StopOnRelease())
        {
            // Letting go ends the jump, so the thrust doesn't resume on a second press.
            Interrupt();
            return Vector3.Zero;
        }

        if (!held || _stopPending)
        {
            if (entity.Position.Y - _jumpStartY >= tuning.MinHeight())
            {
                // Cancel the upward velocity, which stops the rise. The impulse has no opposite on another body, since
                // stopping in the air isn't physical. It is for the body's own mass, since pulling the body down leaves
                // what it carries behind. Ending the jump applies the impulse once.
                var stop = new Vector3(0, -entity.LinearVelocity.Y, 0);
                entity.ApplyCentralImpulse(stop * entity.Mass);
                Interrupt();
                return stop;
            }
            // Letting go ends the thrust at once, even if jump is pressed again, and the stop waits for the minimum
            // height.
            _thrustTimeLeft = 0;
            _stopPending = true;
        }

        // The thrust starts on the tick after the jump, since the jump returns before applying any thrust.
        if (_thrustTimeLeft <= 0)
        {
            return Vector3.Zero;
        }
        // The last tick gets only the part of the force that the remaining thrust time covers, so the thrust adds the
        // same speed whatever the tick lengths in game time.
        float share = Math.Min(1, _thrustTimeLeft / gameDt);
        var force = new Vector3(0, share * tuning.ThrustFrac() * entity.Weight, 0);
        entity.ApplyCentralForce(force);
        entity.Support?.ApplyCentralForce(-force);
        return force * gameDt / entity.LoadedMass;
    }
}
