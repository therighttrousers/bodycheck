using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="RunAction"/> is tuned. Supply functions that read the current features. Each is called whenever
/// its value is used, so a change takes effect at once.
/// </summary>
public sealed record RunTuning
{
    /// <summary>
    /// The fastest that the body runs, in tiles per second, relative to its support, or to the world when it has none.
    /// Running on a platform or blocks thus works like running on tiles.
    /// </summary>
    public required Func<float> TopSpeed { get; init; }
    /// <summary>The force that accelerates the body on the ground.</summary>
    public required Func<float> GroundDriveForce { get; init; }
    /// <summary>The force that slows the body on the ground when the input opposes its motion.</summary>
    public required Func<float> GroundBrakeForce { get; init; }
    /// <summary>The force that accelerates the body in the air.</summary>
    public required Func<float> AirDriveForce { get; init; }
    /// <summary>The force that slows the body in the air when the input opposes its motion.</summary>
    public required Func<float> AirBrakeForce { get; init; }

    /// <summary>The tuning for a player's run, read from the player's features.</summary>
    public static RunTuning Player { get; } = new()
    {
        TopSpeed = () => Features.Current.PlayerTopSpeed,
        GroundDriveForce = () => Features.Current.PlayerGroundDriveForce,
        GroundBrakeForce = () => Features.Current.PlayerGroundBrakeForce,
        AirDriveForce = () => Features.Current.PlayerAirDriveForce,
        AirBrakeForce = () => Features.Current.PlayerAirBrakeForce,
    };

    /// <summary>The tuning for a robot's run. A robot has no air control, and it brakes with its drive force.</summary>
    public static RunTuning Robot { get; } = new()
    {
        TopSpeed = () => Features.Current.RobotTopSpeed,
        GroundDriveForce = () => Features.Current.RobotDriveForce,
        GroundBrakeForce = () => Features.Current.RobotDriveForce,
        AirDriveForce = () => 0,
        AirBrakeForce = () => 0,
    };
}

/// <summary>
/// Runs a walking body along the ground, or drives it in the air, from the move input. Call <see cref="Apply"/> once
/// per step, and add the velocity change that it returns to the body's prediction. The change shows in the body's
/// velocity only after the engine's step.
/// </summary>
public sealed class RunAction(WalkerEntity entity, RunTuning tuning)
{
    /// <summary>
    /// Applies the run for one step, and returns the change in the body's velocity. The returned slip is true when the
    /// body drives or jumps on the ground, so that the caller can skip the ground friction for the step. The slip
    /// matters only for an entity that slips, such as the player; robots don't (see docs/designs/movement.md). Supply
    /// the move input from -1 to 1, whether the body drives with its ground forces, whether it jumps this step, and the
    /// game delta time. The body drives with its ground forces on the ground, and for the player just after leaving it
    /// (coyote time). Whether traction or an air force applies goes by <see cref="Entity.OnGround"/> itself. A body
    /// with no weight doesn't run, so this returns no change.
    /// </summary>
    public (Vector3 DeltaV, bool Slips) Apply(float move, bool grounded, bool jumps, float gameDt)
    {
        // A weightless body, such as one that a phase's grab is on, doesn't run. An entity in the air still runs.
        if (entity.Weight == 0) return (Vector3.Zero, false);

        float topSpeed = tuning.TopSpeed();
        float driveForce = grounded ? tuning.GroundDriveForce() : tuning.AirDriveForce();
        float brakeForce = grounded ? tuning.GroundBrakeForce() : tuning.AirBrakeForce();

        float speed = entity.GroundSpeed;
        // Pushing into a wall counts as moving. Otherwise a support moving under a body held against the wall would
        // make it brake, and grip the wall.
        bool pushes = (move > 0 && entity.Contacts.HasFlag(Contacts.Right))
            || (move < 0 && entity.Contacts.HasFlag(Contacts.Left));
        bool brake = !pushes && speed != 0 && move * speed <= 0;

        bool slips = false;
        float drive = 0;
        if (move != 0)
        {
            // The drive weakens as the body nears its top speed, so that it levels off there. It never slows a body
            // that is already faster than top speed.
            float headroom = Math.Clamp(1 - speed * MathF.Sign(move) / topSpeed, 0, 1);
            drive = MathF.Abs(move) * (brake ? brakeForce : driveForce) * headroom;
        }

        Vector3 deltaV = Vector3.Zero;
        float mass = entity.LoadedMass;

        if (entity.OnGround)
        {
            if (move != 0 || jumps)
            {
                // Idle, friction pins the body to its support. A body that drives the way it goes slips, so that
                // friction doesn't resist it. When braking, friction stays on and helps it stop, and the body stops at
                // no slip, so it doesn't push on past zero toward the drive's target. A jump slips whichever way it
                // drives, so that it leaves with its speed.
                slips = jumps || !brake;
                float targetSpeed = MathF.Sign(move) * topSpeed;
                entity.ApplyTraction(targetSpeed, drive);
                // The motor changes the speed relative to the support toward the target by at most the drive's change
                // in this tick, and not past the target. While the body doesn't slip, friction makes the change
                // smaller.
                float most = drive * gameDt / mass;
                deltaV = new Vector3(Math.Clamp(targetSpeed - speed, -most, most), 0, 0);
            }
        }
        else if (drive > 0)
        {
            // In the air, the force applies directly, since the body has no traction.
            entity.ApplyCentralForce(new Vector3(MathF.Sign(move) * drive, 0, 0));
            deltaV = new Vector3(MathF.Sign(move) * drive * gameDt / mass, 0, 0);
        }
        return (deltaV, slips);
    }
}
