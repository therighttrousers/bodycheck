using Godot;

namespace BodyCheck.Core.Maths;

/// <summary>Critically damped springs, which move values toward a goal without oscillating.</summary>
public sealed class Spring
{
    /// <summary>
    /// Moves <paramref name="position"/> toward <paramref name="goal"/> with a critically damped spring, and returns
    /// the new position and velocity. Call it once per step, and pass the returned velocity to the next call.
    /// </summary>
    /// <remarks>
    /// Each axis is a separate spring with the same smooth time. The result is exact for any step length. From rest,
    /// the body approaches the goal without overshooting it.
    /// </remarks>
    /// <param name="position">The current position.</param>
    /// <param name="velocity">The current velocity. Pass back the velocity the last call returned.</param>
    /// <param name="goal">The position to move toward.</param>
    /// <param name="smoothTime">
    /// The time scale of the motion. From rest, the body covers about 60% of the way to the goal in this
    /// time. Should be positive.
    /// </param>
    /// <param name="delta">
    /// The step's length, in the same units as <paramref name="smoothTime"/>. Should not be negative.
    /// </param>
    public static (Vector2 Position, Vector2 Velocity) CriticallyDamped(
        Vector2 position, Vector2 velocity, Vector2 goal, float smoothTime, float delta)
    {
        (float x, float vx) = CriticallyDamped(position.X, velocity.X, goal.X, smoothTime, delta);
        (float y, float vy) = CriticallyDamped(position.Y, velocity.Y, goal.Y, smoothTime, delta);
        return (new Vector2(x, y), new Vector2(vx, vy));
    }

    /// <summary>
    /// Moves a single value toward <paramref name="goal"/> with a critically damped spring, and returns its new
    /// position and velocity. It is the same as the
    /// <see cref="CriticallyDamped(Vector2, Vector2, Vector2, float, float)"/> overload, for one axis.
    /// </summary>
    /// <param name="position">The current position.</param>
    /// <param name="velocity">The current velocity. Pass back the velocity the last call returned.</param>
    /// <param name="goal">The position to move toward.</param>
    /// <param name="smoothTime">
    /// The time scale of the motion. From rest, the body covers about 60% of the way to the goal in this
    /// time. Should be positive.
    /// </param>
    /// <param name="delta">
    /// The step's length, in the same units as <paramref name="smoothTime"/>. Should not be negative.
    /// </param>
    public static (float Position, float Velocity) CriticallyDamped(
        float position, float velocity, float goal, float smoothTime, float delta)
    {
        float w = 2 / smoothTime;
        float decay = MathF.Exp(-w * delta);
        float x = position - goal;
        // The closed-form solution, so the step is exact for any delta, where an integrator's step would go wrong on a
        // long one. With w = 2 / smoothTime, x the offset from the goal and v the velocity, after a time t,
        // x = (x0 + (v0 + w x0) t) e^(-w t) and v = (v0 - w (v0 + w x0) t) e^(-w t).
        float a = velocity + w * x;
        return (goal + (x + a * delta) * decay, (velocity - w * delta * a) * decay);
    }

    /// <summary>
    /// Returns the force that moves a body of <paramref name="mass"/> toward <paramref name="goal"/> along the motion
    /// that <see cref="CriticallyDamped(float, float, float, float, float)"/> gives for the same smooth time. It is a
    /// proportional-derivative (PD) controller, <c>K_p (goal - position) - K_d velocity</c>, with the critical-damping
    /// gains <c>K_p = m w²</c> and <c>K_d = 2 m w</c>, where <c>w = 2 / smoothTime</c>. The force is proportional to
    /// mass, so the motion doesn't depend on mass. The force depends on the current position and velocity, so recompute
    /// it each step.
    /// </summary>
    /// <param name="position">The body's current position.</param>
    /// <param name="velocity">The body's current velocity.</param>
    /// <param name="goal">The position to move toward.</param>
    /// <param name="smoothTime">
    /// The same smooth time that <see cref="CriticallyDamped(float, float, float, float, float)"/> takes. From rest,
    /// the body covers about 60% of the way to the goal in this time. Should be positive.
    /// </param>
    /// <param name="mass">The body's mass. Should be positive.</param>
    /// <returns>The force to apply to the body this step.</returns>
    public static float CriticallyDampedForce(float position, float velocity, float goal, float smoothTime, float mass)
    {
        float w = 2 / smoothTime;
        return mass * w * (w * (goal - position) - 2 * velocity);
    }

    /// <summary>
    /// Returns the force that moves a body of <paramref name="mass"/> toward <paramref name="goal"/> in two dimensions.
    /// It is <see cref="CriticallyDampedForce(float, float, float, float, float)"/> on each axis, so the motion along
    /// each axis doesn't depend on the other.
    /// </summary>
    /// <inheritdoc cref="CriticallyDampedForce(float, float, float, float, float)"/>
    public static Vector2 CriticallyDampedForce(
        Vector2 position, Vector2 velocity, Vector2 goal, float smoothTime, float mass) => new(
            CriticallyDampedForce(position.X, velocity.X, goal.X, smoothTime, mass),
            CriticallyDampedForce(position.Y, velocity.Y, goal.Y, smoothTime, mass));

    /// <summary>
    /// Returns the smooth time that makes a body starting at rest <paramref name="distance"/> from its goal reach a
    /// peak speed of <paramref name="speed"/> under
    /// <see cref="CriticallyDamped(Vector2, Vector2, Vector2, float, float)"/>. Pass the result as the smooth time of a
    /// move from rest. The peak itself comes at half that time.
    /// </summary>
    /// <remarks>
    /// From rest at distance <c>x0</c>, with <c>w = 2 / T</c> for smooth time <c>T</c>, the speed is
    /// <c>w² x0 t e^(-w t)</c>. It peaks at <c>t = 1 / w</c>, at <c>w x0 / e = 2 x0 / (e T)</c>.
    /// </remarks>
    /// <param name="distance">The distance from the body to its goal. Should be positive.</param>
    /// <param name="speed">The peak speed to aim for. Should be positive.</param>
    public static float SmoothTimeForPeakSpeed(float distance, float speed) => 2 * distance / (MathF.E * speed);
}
