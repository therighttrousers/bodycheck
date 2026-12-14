using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// A grid of tile indexes. Tiles are unit squares: tile (x, y) covers [x, x+1] by [y, y+1]. Tile (0, 0) is the
/// bottom-left tile, and y increases upward.
/// </summary>
public sealed class TileGrid
{
    private readonly TileIndex[,] _indexes;

    /// <summary>Creates a grid of the given size, with every tile empty.</summary>
    public TileGrid(int width, int height)
    {
        Size = new Vector2I(width, height);
        // Empty is zero, so an array of new cells is an empty grid.
        _indexes = new TileIndex[width, height];
    }

    /// <summary>The grid's size in tiles.</summary>
    public Vector2I Size { get; }

    /// <summary>
    /// Returns the tile at <paramref name="x"/> and <paramref name="y"/>. Returns <see cref="TileIndex.Empty"/> outside
    /// the grid.
    /// </summary>
    public TileIndex GetTileIndex(int x, int y) =>
        x >= 0 && y >= 0 && x < Size.X && y < Size.Y ? _indexes[x, y] : TileIndex.Empty;

    /// <summary>Sets the tile at <paramref name="x"/> and <paramref name="y"/>. Both must be inside the grid.</summary>
    public void SetTileIndex(int x, int y, TileIndex index) => _indexes[x, y] = index;

    /// <summary>
    /// Creates a grid from text rows, with the first row at the top. A <c>#</c> is ground, a <c>^</c> is spikes, and any
    /// other character is empty. Rows may differ in length, and a short row leaves its right-hand tiles empty.
    /// </summary>
    public static TileGrid FromText(IReadOnlyList<string> rows)
    {
        var grid = new TileGrid(rows.Max(row => row.Length), rows.Count);
        for (int row = 0; row < rows.Count; row++)
        {
            for (int x = 0; x < rows[row].Length; x++)
            {
                // The first row is the top, so it has the highest y.
                grid._indexes[x, rows.Count - 1 - row] = rows[row][x] switch
                {
                    '#' => TileIndex.Ground,
                    '^' => TileIndex.Spikes,
                    _ => TileIndex.Empty,
                };
            }
        }
        return grid;
    }
}
