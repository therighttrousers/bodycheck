using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// The tile indexes of both strips of a room or a world, which have the same size. Tiles are unit squares: tile
/// (x, y) covers [x, x+1] by [y, y+1]. Tile (0, 0) is the bottom-left tile, and y increases upward.
/// </summary>
public sealed class TileGrid
{
    /// <summary>The indexes, by strip, x and y.</summary>
    private readonly TileIndex[,,] _indexes;

    /// <summary>Creates a grid of the given size, with every tile empty.</summary>
    public TileGrid(int width, int height)
    {
        Size = new Vector2I(width, height);
        // Empty is zero, so an array of new cells is an empty grid.
        _indexes = new TileIndex[Enum.GetValues<Strip>().Length, width, height];
    }

    /// <summary>The grid's size in tiles.</summary>
    public Vector2I Size { get; }

    /// <summary>
    /// Returns the tile of <paramref name="strip"/> at <paramref name="x"/> and <paramref name="y"/>. Returns
    /// <see cref="TileIndex.Empty"/> outside the grid.
    /// </summary>
    public TileIndex GetTileIndex(Strip strip, int x, int y) =>
        x >= 0 && y >= 0 && x < Size.X && y < Size.Y ? _indexes[(int)strip, x, y] : TileIndex.Empty;

    /// <summary>
    /// Sets the tile of <paramref name="strip"/> at <paramref name="x"/> and <paramref name="y"/>, which must be inside
    /// the grid.
    /// </summary>
    public void SetTileIndex(Strip strip, int x, int y, TileIndex index) => _indexes[(int)strip, x, y] = index;

    /// <summary>
    /// Creates a grid from text rows, with the first row at the top. A <c>#</c> is ground, a <c>^</c> is spikes, and any
    /// other character is empty. Rows may differ in length, and a short row leaves its right-hand tiles empty.
    /// </summary>
    /// <param name="rows">The foreground's rows. The longest sets the grid's width.</param>
    /// <param name="background">
    /// The background's rows, or null if it has the same tiles as the foreground. They must fit in the grid.
    /// </param>
    public static TileGrid FromText(IReadOnlyList<string> rows, IReadOnlyList<string>? background = null)
    {
        var grid = new TileGrid(rows.Max(row => row.Length), rows.Count);
        SetRows(Strip.Foreground, rows);
        SetRows(Strip.Background, background ?? rows);
        return grid;

        void SetRows(Strip strip, IReadOnlyList<string> rows)
        {
            for (int row = 0; row < rows.Count; row++)
            {
                for (int x = 0; x < rows[row].Length; x++)
                {
                    TileIndex index = rows[row][x] switch
                    {
                        '#' => TileIndex.Ground,
                        '^' => TileIndex.Spikes,
                        _ => TileIndex.Empty,
                    };
                    // The first row is the top, so it has the highest y.
                    grid.SetTileIndex(strip, x, grid.Size.Y - 1 - row, index);
                }
            }
        }
    }
}
