namespace BodyCheck.Core.WorldData;

/// <summary>
/// The look of a room's surroundings: its scene, lighting and sky. Each value names a scene in the asset library.
/// </summary>
/// <remarks>
/// The values are those of the LDtk project's <c>Environment</c> enum, matched by name, so renaming one breaks the
/// levels. Resources save an environment as its number, so renumbering the environments changes what their entries mean.
/// Give a new environment a number that no environment has had.
/// </remarks>
public enum RoomEnvironment
{
    /// <summary>
    /// The environment of a level that doesn't choose one, and of every text room.
    /// </summary>
    Default = 0,
    /// <summary>A test environment.</summary>
    Testing = 1,
    /// <summary>Outdoors.</summary>
    Outside = 2,
    /// <summary>Outdoors, leading into a dark cave.</summary>
    OutsideToDarkCave = 3,
    /// <summary>A dark cave.</summary>
    DarkCave = 4,
}
