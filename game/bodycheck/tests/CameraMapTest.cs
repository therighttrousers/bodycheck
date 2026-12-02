using System;
using System.Linq;

using BodyCheck.Camera;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class CameraMapTest
{
    /// <summary>Whether the map is valid at a point given in tiles, which is converted to the map's pixels.</summary>
    private static bool ValidAtTile(CameraMap map, float x, float y) =>
        map.IsValid((int)(x * CameraMap.PixelsPerTile.X), (int)(y * CameraMap.PixelsPerTile.Y));

    /// <summary>
    /// The view's centre may be 9 tiles from each side edge of the room, and 6.5 tiles from its top and bottom edges.
    /// Those are the view's half size, 10 by 7.5 tiles, less the margin of one tile.
    /// </summary>
    [TestCase]
    public void Keeps_the_view_less_its_margin_inside_an_open_room()
    {
        var map = new CameraMap(CameraFramingTest.Painted(60, 40, (x, y) => false));

        AssertThat(ValidAtTile(map, 30, 20)).IsTrue();
        AssertThat(ValidAtTile(map, 9.5f, 20)).IsTrue();
        AssertThat(ValidAtTile(map, 8.5f, 20)).IsFalse();
        AssertThat(ValidAtTile(map, 50.5f, 20)).IsTrue();
        AssertThat(ValidAtTile(map, 51.5f, 20)).IsFalse();
        AssertThat(ValidAtTile(map, 30, 7)).IsTrue();
        AssertThat(ValidAtTile(map, 30, 6)).IsFalse();
        AssertThat(ValidAtTile(map, 30, 33)).IsTrue();
        AssertThat(ValidAtTile(map, 30, 34)).IsFalse();
    }

    /// <summary>
    /// The corridor is 4 tiles high, from row 18 to 22, with boundary painted above and below it. It is lower than the
    /// view's 15, so its valid centres form a line along its middle, at 20. The margin of one tile thickens the line to
    /// 19 to 21. Each column from 15 to 45 tiles has a valid centre. The 2 extra pixels allow half a tile either side.
    /// </summary>
    [TestCase]
    public void Leaves_a_line_along_a_corridor_lower_than_the_view()
    {
        var map = new CameraMap(CameraFramingTest.Painted(60, 40, (x, y) => y is < 18 or >= 22));

        for (int x = 15 * CameraMap.PixelsPerTile.X; x < 45 * CameraMap.PixelsPerTile.X; x++)
        {
            int[] rows = [.. Enumerable.Range(0, map.Height).Where(y => map.IsValid(x, y))];
            AssertThat(rows.Length).IsGreater(0);
            AssertThat(rows.Min()).IsGreaterEqual(19 * CameraMap.PixelsPerTile.Y - 2);
            AssertThat(rows.Max()).IsLess(21 * CameraMap.PixelsPerTile.Y + 2);
        }
    }

    /// <summary>
    /// The corridor is 4 tiles high, from row 18 to 22, across the whole world. Its line stops at the same x positions
    /// as an open room's line: from 9 tiles to 51 tiles.
    /// </summary>
    [TestCase]
    public void Ends_a_corridors_line_as_far_from_its_ends_as_in_an_open_room()
    {
        var map = new CameraMap(CameraFramingTest.Painted(60, 40, (x, y) => y is < 18 or >= 22));

        AssertThat(ValidAtTile(map, 9.5f, 20)).IsTrue();
        AssertThat(ValidAtTile(map, 8.5f, 20)).IsFalse();
        AssertThat(ValidAtTile(map, 50.5f, 20)).IsTrue();
        AssertThat(ValidAtTile(map, 51.5f, 20)).IsFalse();
    }

    /// <summary>
    /// The shaft is 5 tiles wide, from 38 to 43, up the whole world. Its line stops at the same heights as an open
    /// room's line: from 6.5 tiles to 33.5 tiles up.
    /// </summary>
    [TestCase]
    public void Ends_a_shafts_line_as_far_from_its_ends_as_in_an_open_room()
    {
        var map = new CameraMap(CameraFramingTest.Painted(80, 40, (x, y) => x is < 38 or >= 43));

        AssertThat(ValidAtTile(map, 40.5f, 7)).IsTrue();
        AssertThat(ValidAtTile(map, 40.5f, 6)).IsFalse();
        AssertThat(ValidAtTile(map, 40.5f, 33)).IsTrue();
        AssertThat(ValidAtTile(map, 40.5f, 34)).IsFalse();
    }

    /// <summary>
    /// A room smaller than the view allows centres only near its middle, which is (4, 3) in this 8 by 6 room. The valid
    /// region is that middle point, grown by the margin of one tile. The 1.5-tile tolerance allows for that margin. The
    /// test checks only that the centres stay near the middle.
    /// </summary>
    [TestCase]
    public void Keeps_the_middle_of_a_room_smaller_than_the_view()
    {
        var map = new CameraMap(CameraFramingTest.Painted(8, 6, (x, y) => false));

        var valid = (
            from x in Enumerable.Range(0, map.Width)
            from y in Enumerable.Range(0, map.Height)
            where map.IsValid(x, y)
            select (X: (x + 0.5f) / CameraMap.PixelsPerTile.X, Y: (y + 0.5f) / CameraMap.PixelsPerTile.Y)).ToList();

        AssertThat(valid.Count).IsGreater(0);
        AssertThat(valid.All(p => Math.Abs(p.X - 4) <= 1.5f && Math.Abs(p.Y - 3) <= 1.5f)).IsTrue();
    }
}
