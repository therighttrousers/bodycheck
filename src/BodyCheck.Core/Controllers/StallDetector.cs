namespace BodyCheck.Core.Controllers;

/// <summary>
/// The thresholds for a <see cref="StallDetector"/>. Supply functions that read threshold values from the current
/// features so the detector can always use up-to-date thresholds even if the feature configuration changes.
/// </summary>
public sealed record StallTuning
{
    /// <summary>The speed below which a body counts as too slow.</summary>
    public required Func<float> MinSpeed { get; init; }
    /// <summary>How long, in game seconds, a body must stay too slow to count as stalled. Should be positive.</summary>
    public required Func<float> MaxTime { get; init; }
}

/// <summary>
/// Detects a stall: a body that stays too slow for too long, such as one stuck against an obstacle. Call
/// <see cref="Update"/> once per step.
/// </summary>
internal sealed class StallDetector(StallTuning tuning)
{
    private float _slowTime;

    /// <summary>Resets the stall timer. Call this if the body changes direction or stops trying to move.</summary>
    public void Reset() => _slowTime = 0;

    /// <summary>
    /// Adds <paramref name="gameDt"/> to the stall timer if <paramref name="speed"/> is below the minimum, and clears
    /// it otherwise.
    /// </summary>
    /// <param name="speed">
    /// The body's signed speed in the intended direction. It should be negative when velocity is opposite. Consider
    /// passing a scalar projection.
    /// </param>
    /// <param name="gameDt">The physics step's length in game time.</param>
    /// <returns>Whether the body has been slower than the minimum speed for at least the maximum time.</returns>
    public bool Update(float speed, float gameDt)
    {
        _slowTime = speed < tuning.MinSpeed() ? _slowTime + gameDt : 0;
        return _slowTime >= tuning.MaxTime();
    }
}
