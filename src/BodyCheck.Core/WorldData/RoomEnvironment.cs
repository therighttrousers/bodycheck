namespace BodyCheck.Core.WorldData;

/// <summary>
/// The look of a room's surroundings: its scene, lighting and sky. Each value names a scene in the asset library.
/// </summary>
/// <remarks>
/// The values are those of the LDtk project's <c>Environment</c> enum, matched by name, so renaming one breaks the
/// levels.
/// </remarks>
public enum RoomEnvironment
{
    /// <summary>
    /// The environment of a level that doesn't choose one, and of every text room, which uses the default.
    /// </summary>
    Default,
    /// <summary>The environment that a level in the LDtk project chooses for testing.</summary>
    Testing,
    /// <summary>Outdoors.</summary>
    Outside,
    /// <summary>Outdoors, leading into a dark cave.</summary>
    OutsideToDarkCave,
    /// <summary>A dark cave.</summary>
    DarkCave,
}
