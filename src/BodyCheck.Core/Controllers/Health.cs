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
    /// The tuning for the player's health: its maximum is read from <paramref name="gameState"/>, and the rest from the
    /// player's features.
    /// </summary>
    public static HealthTuning Player(IGameState gameState) => new()
    {
        Max = () => gameState.Player.MaxHealth,
        HealDelay = () => Features.Current.PlayerHealDelay,
        HealInterval = () => Features.Current.PlayerHealInterval,
    };
}

/// <summary>
/// A body's health, in whole units: what damage takes away and standing still restores, with a time of invulnerability
/// when damage takes nothing. It starts full. The owner decides what standing still means and what 0 health means.
/// Call <see cref="Update"/> once per step.
/// </summary>
public sealed class Health(HealthTuning tuning)
{
    private float _invulnerableLeft;

    // How long the body has stood still, less the time that the healing it has had took.
    private float _stillTime;

    /// <summary>The health, from the tuning's maximum down to 0.</summary>
    public int Value { get; private set; } = tuning.Max();

    /// <summary>Whether damage takes no health, until the time that <see cref="Protect"/> started runs out.</summary>
    public bool IsInvulnerable => _invulnerableLeft > 0;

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
    /// Makes the body invulnerable for <paramref name="time"/>, in game seconds, replacing any invulnerability already
    /// under way.
    /// </summary>
    public void Protect(float time) => _invulnerableLeft = time;

    /// <summary>
    /// Counts down the invulnerability, and heals while the body stands still. After the tuning's heal delay of standing
    /// still, the body regains a unit every heal interval, until its health is full. A step that isn't still starts the
    /// wait again.
    /// </summary>
    /// <param name="still">Whether the body stood still in this step.</param>
    /// <param name="gameDt">The step's length in game time.</param>
    public void Update(bool still, float gameDt)
    {
        _invulnerableLeft = Math.Max(0, _invulnerableLeft - gameDt);
        if (!still || Value >= tuning.Max())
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
