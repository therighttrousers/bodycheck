namespace BodyCheck.Core.WorldData;

/// <summary>
/// The named place that a room is in, such as the entrance. An area contains one or more rooms, and is independent of
/// the rooms' environments.
/// </summary>
/// <remarks>
/// The values are those of the LDtk project's <c>Area</c> enum, matched by name, so renaming one breaks the levels.
/// </remarks>
public enum Area
{
    /// <summary>No area yet. The area of a level that doesn't choose one, and of every text room.</summary>
    None,
    /// <summary>Outdoors, from the spawn to the facility's entrance.</summary>
    Outside,
    /// <summary>The facility's entrance, where the player gets locked in.</summary>
    Entrance,
}
