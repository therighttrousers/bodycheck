using System.Text.Json.Serialization;

namespace BodyCheck.Core.Entities;

/// <summary>
/// What the robots do. The values are in order, and each adds to the one before, so compare them with <c>&gt;=</c>.
/// Saves and dialogue store a value's name, so renaming one breaks them.
/// </summary>
// TODO: Consider using Flags to represent capabilities (i.e. move, attack, chase)
[JsonConverter(typeof(StrictEnumConverter<RobotDisposition>))]
public enum RobotDisposition
{
    /// <summary>They sleep in the background strip.</summary>
    Asleep = 0,

    /// <summary>They are in the foreground strip and patrol, but don't attack.</summary>
    Awake = 1,

    /// <summary>They also attack the player.</summary>
    Attacking = 2,
}
