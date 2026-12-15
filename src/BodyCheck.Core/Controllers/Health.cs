using BodyCheck.Core.Entities;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="Health"/> is tuned. Supply functions that read the current features. Each is called whenever its
/// value is used, so a change takes effect at once.
/// </summary>
public sealed record HealthTuning
{
    /// <summary>The health when full, in whole units. Should be positive.</summary>
    public required Func<int> Max { get; init; }
    /// <summary>How long, in game seconds, the body must stand still before it starts to heal.</summary>
    public required Func<float> HealDelay { get; init; }
    /// <summary>How long, in game seconds, each unit of healing takes once the body heals. Should be positive.</summary>
    public required Func<float> HealInterval { get; init; }
    /// <summary>
    /// How long, in game seconds, continuous damage must last to take each unit of health. Should be positive.
    /// </summary>
    public required Func<float> ContinuousDamageInterval { get; init; }

    /// <summary>
    /// The tuning for the player's health: its maximum is read from <paramref name="gameState"/>, and the rest from the
    /// player's features.
    /// </summary>
    public static HealthTuning Player(IGameState gameState) => new()
    {
        Max = () => gameState.Player.MaxHealth,
        HealDelay = () => Features.Current.PlayerHealDelay,
        HealInterval = () => Features.Current.PlayerHealInterval,
        ContinuousDamageInterval = () => Features.Current.PlayerContinuousDamageInterval,
    };
}

/// <summary>
/// A body's health, in whole units: what damage takes away and standing still restores, with a time of invulnerability
/// when damage takes nothing. Damage is either a hit, which takes health at once, or continuous, such as a beam's, which
/// takes a unit for each interval that it lasts. Each source of continuous damage is timed separately, so two beams
/// take twice as much as one, however their times overlap. It starts full. The owner decides what standing still means and what 0
/// health means. Call <see cref="Update"/> once per step.
/// </summary>
public sealed class Health(HealthTuning tuning)
{
    private float _invulnerableLeft;

    // How long the body has stood still, less the time that the healing it has had took.
    private float _stillTime;

    // How long each source of continuous damage has lasted without a break, as of the last Update.
    private Dictionary<object, float> _continuousDamage = [];

    // The same for the sources that DamageContinuously was called for since the last Update. Update swaps the two.
    private Dictionary<object, float> _nextContinuousDamage = [];

    /// <summary>The health, from the tuning's maximum down to 0.</summary>
    public int Value { get; private set; } = tuning.Max();

    /// <summary>Whether damage takes no health, until the time that <see cref="Protect"/> started runs out.</summary>
    public bool IsInvulnerable => _invulnerableLeft > 0;

    /// <summary>
    /// How long, in game seconds, the longest-lasting source of continuous damage has lasted without a break, or 0 while
    /// the body isn't under continuous damage. Continuous damage to an invulnerable body doesn't count.
    /// </summary>
    public float ContinuousDamageTime => _continuousDamage.Count == 0 ? 0 : _continuousDamage.Values.Max();

    /// <summary>
    /// How many sources of continuous damage were applied in the last step, such as the beams that hit the body.
    /// Continuous damage to an invulnerable body doesn't count.
    /// </summary>
    public int ContinuousDamageSources => _continuousDamage.Count;

    /// <summary>
    /// Takes <paramref name="amount"/> from the health, down to no less than 0, unless the body is invulnerable. Damage
    /// restarts the wait before healing.
    /// </summary>
    /// <returns>Whether the damage reduced the health, so that the owner can announce it.</returns>
    public bool Damage(int amount)
    {
        if (IsInvulnerable || amount <= 0 || Value == 0)
        {
            return false;
        }
        Value = Math.Max(0, Value - amount);
        _stillTime = 0;
        return true;
    }

    /// <summary>
    /// Applies continuous damage from <paramref name="source"/>, such as a beam's, for a step of
    /// <paramref name="gameDt"/>. Call it on each step that the damage lasts, once for each source, before
    /// <see cref="Update"/>, which ends the damage from each source that it wasn't called for. The body loses a unit
    /// each time a source's time without a break reaches a multiple of the tuning's continuous damage interval, so
    /// damage that ends sooner than the interval takes nothing. An invulnerable body takes no damage. Continuous damage
    /// restarts the wait before healing.
    /// </summary>
    /// <param name="source">What deals the damage, such as the robot that fires a beam. Compared by equality.</param>
    /// <param name="gameDt">The step's length in game time.</param>
    /// <returns>Whether the damage reduced the health, so that the owner can act on it.</returns>
    public bool DamageContinuously(object source, float gameDt)
    {
        if (IsInvulnerable || Value == 0)
        {
            return false;
        }
        float interval = tuning.ContinuousDamageInterval();
        float before = _continuousDamage.GetValueOrDefault(source);
        float after = before + gameDt;
        _nextContinuousDamage[source] = after;
        if ((int)(after / interval) == (int)(before / interval))
        {
            return false;
        }
        Value--;
        return true;
    }

    /// <summary>
    /// Makes the body invulnerable for <paramref name="time"/>, in game seconds, replacing any invulnerability already
    /// under way.
    /// </summary>
    public void Protect(float time) => _invulnerableLeft = time;

    /// <summary>
    /// Counts down the invulnerability, ends the continuous damage from each source that wasn't applied in this step, and heals while the
    /// body stands still. After the tuning's heal delay of standing still, the body regains a unit every heal interval,
    /// until its health is full. A step that isn't still, or that has continuous damage, starts the wait again.
    /// </summary>
    /// <param name="still">Whether the body stood still in this step.</param>
    /// <param name="gameDt">The step's length in game time.</param>
    public void Update(bool still, float gameDt)
    {
        _invulnerableLeft = Math.Max(0, _invulnerableLeft - gameDt);
        (_continuousDamage, _nextContinuousDamage) = (_nextContinuousDamage, _continuousDamage);
        _nextContinuousDamage.Clear();
        if (!still || _continuousDamage.Count > 0 || Value >= tuning.Max())
        {
            _stillTime = 0;
            return;
        }
        _stillTime += gameDt;
        float interval = tuning.HealInterval();
        if (_stillTime >= tuning.HealDelay() + interval)
        {
            Value++;
            _stillTime -= interval;
        }
    }
}
