namespace BodyCheck.Core.Controllers;

/// <summary>
/// How an <see cref="OverheatDetector"/> is tuned. Supply functions that read the current features. Each is called
/// whenever its value is used, so a change takes effect at once.
/// </summary>
public sealed record OverheatTuning
{
    /// <summary>The heat that each event adds. Should be positive.</summary>
    public required Func<float> HeatPerEvent { get; init; }
    /// <summary>The heat at which the detector overheats. Should be positive.</summary>
    public required Func<float> MaxHeat { get; init; }
    /// <summary>
    /// The heat lost per game second whenever <see cref="OverheatDetector.CoolDown"/> is called. Should be positive.
    /// </summary>
    public required Func<float> CooldownRate { get; init; }
}

/// <summary>
/// Builds up heat with each event, and cools down over time. It overheats when the heat reaches its maximum, and
/// stays overheated until the heat cools to zero, so that what it limits rests for a while rather than starting again
/// at once. Use this to stop an action that repeats too often.
/// </summary>
internal sealed class OverheatDetector(OverheatTuning tuning)
{
    private float _heat;

    /// <summary>Whether the detector is overheated.</summary>
    public bool Overheated { get; private set; }

    /// <summary>
    /// Adds one event's heat. Call this once per event. Has no effect while the detector is overheated.
    /// </summary>
    public void HeatUp()
    {
        // Events are ignored until the heat has cooled to zero.
        if (Overheated) return;
        float maxHeat = tuning.MaxHeat();
        _heat = Math.Min(maxHeat, _heat + tuning.HeatPerEvent());
        // The heat is capped at the maximum, so it is exactly the maximum when the detector overheats.
        Overheated = _heat == maxHeat;
    }

    /// <summary>Cools the heat down over <paramref name="gameDt"/> game seconds. Call this once per step.</summary>
    public void CoolDown(float gameDt)
    {
        _heat = Math.Max(0, _heat - tuning.CooldownRate() * gameDt);
        // The detector recovers only when the heat has fully cooled, not when it drops below the maximum.
        if (_heat == 0)
        {
            Overheated = false;
        }
    }
}
