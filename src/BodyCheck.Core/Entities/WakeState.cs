namespace BodyCheck.Core.Entities;

/// <summary>The stages of an entity's waking, in order.</summary>
/// <remarks>
/// Animation trees compare these as numbers, so renumbering them breaks the trees.
/// </remarks>
public enum WakeState
{
    /// <summary>It is asleep.</summary>
    Asleep = 0,

    /// <summary>It is waking where it slept, such as by standing up.</summary>
    Waking = 1,

    /// <summary>It is moving from where it slept to where it is awake.</summary>
    Moving = 2,

    /// <summary>It is awake.</summary>
    Awake = 3,
}
