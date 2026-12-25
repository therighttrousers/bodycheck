using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// A grid of tiles that sits at <see cref="Origin"/> in a larger world. Use this to read a grid's tiles and bounds
/// without needing to know what kind of grid contains them.
/// </summary>
public interface IOffsetTileGrid
{
    /// <summary>The world tile where the grid's bottom-left tile sits.</summary>
    Vector2I Origin { get; }
    /// <summary>The grid's size in tiles.</summary>
    Vector2I Size { get; }
    /// <summary>The grid's bounds in world coordinates.</summary>
    Rect2I Bounds { get; }
    /// <summary>
    /// Returns the tile of <paramref name="strip"/> at <paramref name="x"/> and <paramref name="y"/>, counted from the
    /// grid's bottom-left tile. Subtract <see cref="Origin"/> from a world position before calling this. Returns
    /// <see cref="TileIndex.Empty"/> outside the grid.
    /// </summary>
    TileIndex GetTileIndex(Strip strip, int x, int y);
}
