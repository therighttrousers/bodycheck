using BodyCheck.Core.Controllers;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Continuous damage takes a unit of health for each interval that each of its sources lasts without a break.
/// </summary>
[TestSuite]
public class HealthTest
{
    private const float Dt = 0.1f;

    /// <summary>A health of 4 units, which continuous damage takes a unit from every 0.5 seconds.</summary>
    private static Health NewHealth() => new(new HealthTuning
    {
        Max = () => 4,
        HealDelay = () => 2,
        HealInterval = () => 1,
        ContinuousDamageInterval = () => 0.5f,
    });

    /// <summary>
    /// Applies continuous damage from each of <paramref name="sources"/> for <paramref name="steps"/> steps that aren't
    /// still. With no sources, the steps have no damage.
    /// </summary>
    private static void Step(Health health, int steps, params string[] sources)
    {
        for (int i = 0; i < steps; i++)
        {
            foreach (string source in sources)
            {
                health.DamageContinuously(source, Dt);
            }
            health.Update(still: false, Dt);
        }
    }

    [TestCase]
    public void Continuous_damage_takes_a_unit_each_interval()
    {
        Health health = NewHealth();

        Step(health, 4, "beam");
        AssertInt(health.Value).IsEqual(4);
        AssertFloat(health.ContinuousDamageTime).IsEqualApprox(0.4f, 0.001f);

        Step(health, 6, "beam");
        AssertInt(health.Value).IsEqual(2);
    }

    [TestCase]
    public void Continuous_damage_that_stops_before_the_interval_takes_nothing_and_starts_again_from_0()
    {
        Health health = NewHealth();

        Step(health, 4, "beam");
        Step(health, 1);
        AssertFloat(health.ContinuousDamageTime).IsEqual(0);

        Step(health, 4, "beam");
        AssertInt(health.Value).IsEqual(4);
    }

    [TestCase]
    public void An_invulnerable_body_takes_no_continuous_damage_and_counts_no_time()
    {
        Health health = NewHealth();
        health.Protect(1);

        Step(health, 9, "beam");
        AssertInt(health.Value).IsEqual(4);
        AssertFloat(health.ContinuousDamageTime).IsEqual(0);
    }

    /// <summary>Two beams take a unit each per interval, whether they start together or apart.</summary>
    [TestCase]
    public void Each_source_of_continuous_damage_is_timed_separately()
    {
        Health together = NewHealth();
        Step(together, 7, "a", "b");
        AssertInt(together.Value).IsEqual(2);
        AssertInt(together.ContinuousDamageSources).IsEqual(2);

        // "b" starts 0.3 seconds after "a", and each lasts 0.7 seconds, so they overlap for 0.4 seconds.
        Health apart = NewHealth();
        Step(apart, 3, "a");
        Step(apart, 4, "a", "b");
        AssertInt(apart.Value).IsEqual(3);
        AssertFloat(apart.ContinuousDamageTime).IsEqualApprox(0.7f, 0.001f);
        Step(apart, 3, "b");
        AssertInt(apart.Value).IsEqual(2);
        AssertInt(apart.ContinuousDamageSources).IsEqual(1);
    }
}
