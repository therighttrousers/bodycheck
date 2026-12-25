namespace BodyCheck.Core.WorldData;

/// <summary>
/// The kinds of tile. Each value matches the value that the level files' <c>SolidGeometry</c> layer uses for it, and is
/// one less than the value that their <c>BackgroundExceptions</c> layer uses, so renumbering them breaks existing
/// levels. Every kind except <see cref="Empty"/> is solid. For now the kinds differ only in how they look.
/// </summary>
public enum TileIndex
{
    /// <summary>No tile. The cell is open space.</summary>
    Empty = 0,
    /// <summary>A solid tile, such as a wall or the floor. A <c>#</c> in a text room is ground.</summary>
    Ground = 1,
    /// <summary>A solid tile drawn as grass.</summary>
    Grass = 2,
    /// <summary>A solid tile drawn as spikes.</summary>
    Spikes = 3,
    /// <summary>A solid tile for veins, and the margins of lava flows, sills and dikes.</summary>
    Obsidian = 4,
    /// <summary>
    /// The number of tile kinds, counting <see cref="Empty"/>. It is not a tile itself. It must stay last: code loops
    /// over the kinds below it, and the LDtk reader rejects values at or above it.
    /// </summary>
    Count,
}
