using System;
using System.Linq;

using BodyCheck.Camera;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class CameraFramingTest
{
    /// <summary>
    /// Half the view's size, in tiles, at the plane of the tiles' front faces. The view is 320 by 240 pixels: 20 by 15
    /// tiles.
    /// </summary>
    private static readonly Vector2 HalfSize = new(10, 7.5f);

    /// <summary>
    /// Builds a world of one room, <paramref name="width"/> by <paramref name="height"/> tiles, with a player start at
    /// the bottom left and no other entities. The room has no tiles: every tile is empty. Only the camera boundary is
    /// painted, on the tiles for which <paramref name="boundary"/> returns true.
    /// </summary>
    internal static World Painted(int width, int height, Func<int, int, bool> boundary)
    {
        string[] rows = [.. Enumerable.Range(0, height).Select(row =>
            row == height - 1 ? "P" + new string('.', width - 1) : new string('.', width))];
        var cameraBoundary = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                cameraBoundary[x, y] = boundary(x, y);
            }
        }
        Room text = Room.FromText("Room", string.Join('\n', rows));
        return new World(new Room(text.Name, text.Origin, TileGrid.FromText(rows), text.EntityConfigs, cameraBoundary));
    }

    /// <summary>
    /// The first frame teleports to the goal, which is the wanted point itself because the room is open. The tolerance
    /// is for float rounding only.
    /// </summary>
    [TestCase]
    public void Keeps_to_the_wanted_framing_where_the_map_allows()
    {
        var framing = new CameraFraming(Painted(60, 40, (x, y) => false));
        var player = new Vector2(30, 17);
        Vector2 wanted = player + new Vector2(0.37f, 3);

        AssertThat(framing.Frame(player, wanted, HalfSize, 0).Centre.DistanceTo(wanted)).IsLess(1e-4f);
    }

    /// <summary>
    /// The view may show the ceiling and the margin past it, but no further. The view also reaches the ceiling, so it
    /// is not stopped short of it. The wanted point would put the view's top at 29.5, 4.5 rows into the ceiling, which
    /// starts at 25, so the test can tell the view was held back. The 0.01 is for float rounding.
    /// </summary>
    [TestCase]
    public void Shows_no_more_than_the_margin_of_a_painted_ceiling()
    {
        const int ceiling = 25;
        var framing = new CameraFraming(Painted(60, 40, (x, y) => y >= ceiling));

        float top = framing.Frame(new Vector2(30, 19), new Vector2(30, 22), HalfSize, 0).Centre.Y + HalfSize.Y;

        AssertThat(top).IsLessEqual(ceiling + CameraMap.MarginTiles + 0.01f);
        AssertThat(top).IsGreaterEqual(ceiling);
    }

    /// <summary>
    /// The corridor is 4 tiles high, from row 18 to 22, with boundary painted above and below it. The wanted point is
    /// 5.6 tiles above the player, who is in the corridor. Centred on it, the view's bottom would be at 18.1, above the
    /// floor. So the view's bottom must be at or below 17, one tile (the margin) under the floor at 18, which brings
    /// the floor into view.
    /// </summary>
    [TestCase]
    public void Keeps_a_corridor_narrower_than_the_view_in_view()
    {
        var framing = new CameraFraming(Painted(60, 40, (x, y) => y is < 18 or >= 22));

        float bottom = framing.Frame(new Vector2(30, 20), new Vector2(30, 25.6f), HalfSize, 0).Centre.Y - HalfSize.Y;

        AssertThat(bottom).IsLessEqual(18 - CameraMap.MarginTiles + 0.01f);
    }

    /// <summary>
    /// The thin band is rows 21 and 22. The space below it is 11 tiles high, from row 10 to 21, less than the view's
    /// 15, and there is open space above the band. The view keeps the player in view, and stays on the line of the
    /// space below the band rather than moving to the open space above. Centred on that space, its top would be at 23,
    /// the top of the band, so it would show the whole band. Its top may go no further than 23, plus the margin the map
    /// allows, plus the line's thickness of one camera-map pixel.
    /// </summary>
    [TestCase]
    public void Keeps_the_player_in_view_under_a_thin_band_between_rooms()
    {
        var framing = new CameraFraming(Painted(60, 45, (x, y) => y is < 10 or 21 or 22 or 44));
        var player = new Vector2(30, 19);

        Vector2 centre = framing.Frame(player, player + new Vector2(0, 3), HalfSize, 0).Centre;

        AssertThat(Math.Abs(centre.Y - player.Y)).IsLessEqual(HalfSize.Y - CameraFraming.PlayerMargin);
        AssertThat(centre.Y + HalfSize.Y).IsLessEqual(23 + CameraMap.MarginTiles + 1f / CameraMap.PixelsPerTile.Y);
    }

    /// <summary>
    /// The camera boundary is a ceiling from row 20 up, with a shaft 5 tiles wide through it, from 38 to 43. The goal
    /// jumps into the shaft and out of it. The player walks at 6 tiles a second, 0.1 tiles a tick, with the wanted
    /// point 3 tiles above. So no tick may move the centre by 0.2 tiles or more: that is about the player's speed,
    /// whereas the goal's jump is 2.5 tiles in one frame.
    /// </summary>
    [TestCase]
    public void Pans_where_the_goal_jumps_rather_than_jumping()
    {
        var framing = new CameraFraming(Painted(80, 40, (x, y) => y >= 20 && x is < 38 or >= 43));
        const float delta = 1 / 60f;

        Vector2 previous = framing.Frame(new Vector2(20, 13), new Vector2(20, 16), HalfSize, 0).Centre;
        float largest = 0;
        for (float x = 20.1f; x <= 60; x += 0.1f)
        {
            Vector2 centre = framing.Frame(new Vector2(x, 13), new Vector2(x, 16), HalfSize, delta).Centre;
            largest = Math.Max(largest, centre.DistanceTo(previous));
            previous = centre;
        }

        AssertThat(largest).IsLess(0.2f);
    }

    /// <summary>
    /// The camera keeps up with a player who walks past a shaft in a ceiling from row 20 up. The shaft is 5 tiles wide,
    /// from 38 to 43. The player walks at 6 tiles a second, with the wanted point 3 tiles above. The test allows the
    /// centre to lag at most 3.5 tiles horizontally behind the player.
    /// </summary>
    [TestCase]
    public void Keeps_up_with_the_player_past_a_shaft_it_rose_into()
    {
        var framing = new CameraFraming(Painted(80, 40, (x, y) => y >= 20 && x is < 38 or >= 43));
        const float delta = 1 / 60f;

        framing.Frame(new Vector2(20, 13), new Vector2(20, 16), HalfSize, 0);
        float lag = 0;
        for (float x = 20.1f; x <= 60; x += 0.1f)
        {
            lag = Math.Max(lag, Math.Abs(framing.Frame(new Vector2(x, 13), new Vector2(x, 16), HalfSize, delta).Centre.X - x));
        }

        AssertThat(lag).IsLess(3.5f);
    }

    /// <summary>
    /// The lower corridor is from row 18 to 22, the band is rows 22 and 23, and the upper corridor is from row 24 to
    /// 28. The wanted point rises over a second to where the upper corridor's line is nearer to it than the lower
    /// corridor's line, so the goal would jump to the upper corridor. The camera must not pan across the band to follow
    /// it: its centre stays below row 22.
    /// </summary>
    [TestCase]
    public void Does_not_pan_across_a_band()
    {
        var framing = new CameraFraming(Painted(60, 40, (x, y) => y is < 18 or 22 or 23 or >= 28));
        var player = new Vector2(30, 20);
        const float delta = 1 / 60f;

        Vector2 centre = Vector2.Zero;
        for (int frame = 0; frame <= 120; frame++)
        {
            // Ease the wanted point up over a second, then hold it there.
            Vector2 wanted = player + new Vector2(0, Math.Min(frame / 60f, 1) * 4.5f);
            centre = framing.Frame(player, wanted, HalfSize, frame == 0 ? 0 : delta).Centre;
        }

        AssertThat(centre.Y).IsLess(22);
    }

    /// <summary>
    /// Stopping a look moves the wanted point back to the player at once, so the easing is the camera's, not the wanted
    /// point's. The camera eases back to the player over about a second, rather than snapping to it.
    /// </summary>
    [TestCase]
    public void Eases_back_when_a_look_stops()
    {
        var framing = new CameraFraming(Painted(60, 40, (x, y) => false));
        var player = new Vector2(30, 20);
        Vector2 looking = player + new Vector2(0, 3);
        const float delta = 1 / 60f;

        framing.Frame(player, looking, HalfSize, 0);
        // One tick after the look stops, the camera is still close to where it was looking.
        Vector2 stopped = framing.Frame(player, player, HalfSize, delta).Centre;
        for (int frame = 0; frame < 60; frame++)
        {
            framing.Frame(player, player, HalfSize, delta);
        }
        // A second of ticks lets the camera settle on the player.
        Vector2 back = framing.Frame(player, player, HalfSize, delta).Centre;

        AssertThat(stopped.DistanceTo(looking)).IsLess(0.1f);
        AssertThat(back.DistanceTo(player)).IsLess(0.01f);
    }
}
