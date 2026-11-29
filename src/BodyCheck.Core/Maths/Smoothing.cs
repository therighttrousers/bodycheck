namespace BodyCheck.Core.Maths;

/// <summary>
/// Smooths values toward a target by exponential smoothing, also called a one-pole low-pass filter or an exponential
/// moving average. The result doesn't depend on how time is split into steps.
/// </summary>
public static class Smoothing
{
    /// <summary>
    /// Returns <paramref name="current"/> moved toward <paramref name="target"/> over one step. Call it once per step.
    /// </summary>
    /// <param name="current">The value now.</param>
    /// <param name="target">The value to move toward.</param>
    /// <param name="smoothTime">
    /// The time constant. After this time, the gap to the target is about 37% (1/e) of what it was, so the value has
    /// covered about 63% of the way. That is close to the 60% that
    /// <see cref="Spring.CriticallyDamped(float, float, float, float, float)"/> covers in its smoothing time, so a
    /// caller can choose between the two, or swap one for the other, at similar timing. Should be positive.
    /// </param>
    /// <param name="delta">
    /// The step's length, in the same units as <paramref name="smoothTime"/>. Should not be negative.
    /// </param>
    public static float Exponential(float current, float target, float smoothTime, float delta) =>
        // Exponentials multiply, so one step of delta gives the same result as several steps that add up to delta.
        target + (current - target) * MathF.Exp(-delta / smoothTime);
}
