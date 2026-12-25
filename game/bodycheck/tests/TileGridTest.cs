using BodyCheck.Core;
using BodyCheck.Core.WorldData;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
public class TileGridTest
{
    /// <summary>
    /// A grid of 20 by 5 tiles, with a column of <see cref="TileIndex.Ground"/> tiles at x = 10 in the top four rows,
    /// and a row of them along the bottom.
    /// </summary>
    private static TileGrid NewGrid() => TileGrid.FromText(
    [
        "..........#.........",
        "..........#.........",
        "..........#.........",
        "..........#.........",
        "####################",
    ]);

    [TestCase]
    public void FromText_puts_the_last_row_at_the_bottom()
    {
        TileGrid grid = NewGrid();

        AssertThat(grid.GetTileIndex(Strip.Foreground, 0, 0)).IsEqual(TileIndex.Ground);
        AssertThat(grid.GetTileIndex(Strip.Foreground, 0, 1)).IsEqual(TileIndex.Empty);
        // Column 10 is a wall in the top row, the highest tile.
        AssertThat(grid.GetTileIndex(Strip.Foreground, 10, 4)).IsEqual(TileIndex.Ground);
    }

    [TestCase]
    public void Outside_the_grid_is_empty()
    {
        TileGrid grid = NewGrid();

        // Left of, right of, and above the grid are all empty.
        AssertThat(grid.GetTileIndex(Strip.Foreground, -1, 2)).IsEqual(TileIndex.Empty);
        AssertThat(grid.GetTileIndex(Strip.Foreground, 20, 2)).IsEqual(TileIndex.Empty);
        AssertThat(grid.GetTileIndex(Strip.Foreground, 5, 5)).IsEqual(TileIndex.Empty);
    }

    [TestCase]
    public void The_background_has_the_foregrounds_tiles_unless_it_has_its_own()
    {
        AssertThat(TileGrid.FromText(["#."]).GetTileIndex(Strip.Background, 0, 0)).IsEqual(TileIndex.Ground);

        TileGrid grid = TileGrid.FromText(["#."], background: [".^"]);
        AssertThat(grid.GetTileIndex(Strip.Foreground, 0, 0)).IsEqual(TileIndex.Ground);
        AssertThat(grid.GetTileIndex(Strip.Background, 0, 0)).IsEqual(TileIndex.Empty);
        AssertThat(grid.GetTileIndex(Strip.Background, 1, 0)).IsEqual(TileIndex.Spikes);
    }
}
