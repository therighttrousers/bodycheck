using System;
using System.Collections.Generic;

using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Camera;

/// <summary>
/// The pixels of a world that a camera centre may be on. Use <see cref="IsValid"/> to test a pixel, and
/// <see cref="IsBoundary"/> to test a tile.
/// </summary>
/// <remarks>
/// A camera boundary is a tile that a room marks for the camera to keep out of view, and every tile outside every room
/// is one too. The map starts from the pixels of every tile that is not a boundary, then thins them. Where the view
/// fits in the open space, what remains is the region of points from which the view shows no boundary. In a space
/// narrower or lower than the view, what remains is a line along its middle, where the view shows the boundary evenly
/// on both sides. The map then grows the result by <see cref="MarginTiles"/> in each direction. So where the view fits,
/// the view from a valid point shows no more than <see cref="MarginTiles"/> of boundary at each edge. Where it doesn't,
/// the view shows more, evenly on both sides. The thinning is Zhang and Suen's, changed
/// so that it also shortens a line's ends, and it keeps every connection. A line's end then comes no nearer its space's
/// end than half the view's size, and a space smaller than that is left with a single point. The map is right only for
/// a 4:3 view of 20 by 15 tiles, because <see cref="PixelsPerTile"/> and <see cref="ThinSteps"/> assume that size. See
/// <c>docs/designs/rendering.md</c>.
/// </remarks>
public sealed class CameraMap
{
    /// <summary>
    /// The number of pixels per tile, horizontally and vertically. A pixel is a third of a tile wide and a quarter of a
    /// tile tall. The 3 by 4 size makes a 20 by 15 tile view 60 by 60 pixels, so each thinning step takes one pixel off
    /// each side, and the thinning shrinks the space in the view's own proportions.
    /// </summary>
    internal static readonly Vector2I PixelsPerTile = new(3, 4);

    /// <summary>
    /// The most thinning steps. Thinning stops sooner once a step removes no pixel. It is half the view's size in
    /// pixels: for a 20 by 15 tile view, which is 60 by 60 pixels, it is 30. Where the view fits, thinning stops at the
    /// points from which the view shows no boundary.
    /// </summary>
    internal const int ThinSteps = 30;

    /// <summary>
    /// How far, in tiles, the thinned space grows in each direction. The growth lets the view show up to this much of
    /// the camera boundary at each edge, so that a painted wall's face shows.
    /// </summary>
    internal const int MarginTiles = 1;

    /// <summary>Whether each pixel is valid, indexed by <c>y * Width + x</c>.</summary>
    private readonly bool[] _valid;

    /// <summary>Whether each tile is a camera boundary, indexed by tile <c>x</c> and <c>y</c>.</summary>
    private readonly bool[,] _boundary;

    /// <summary>
    /// Builds the map from the world's size and rooms. The map does not follow later changes to the world.
    /// </summary>
    public CameraMap(World world)
    {
        _boundary = Boundary(world);
        Width = world.Size.X * PixelsPerTile.X;
        Height = world.Size.Y * PixelsPerTile.Y;
        _valid = new bool[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                _valid[y * Width + x] = !_boundary[x / PixelsPerTile.X, y / PixelsPerTile.Y];
            }
        }
        // Each step runs both halves, and the first half's result is saved in thinned before the second half runs. The
        // loop stops after the first step in which neither half removes a pixel.
        for (int step = 0; step < ThinSteps; step++)
        {
            bool thinned = Thin(firstHalf: true);
            if (!(Thin(firstHalf: false) | thinned))
            {
                break;
            }
        }
        // Growing along x, then along y, spreads each valid pixel into a rectangle reaching MarginTiles out on every
        // side.
        Grow(MarginTiles * PixelsPerTile.X, 1, 0);
        Grow(MarginTiles * PixelsPerTile.Y, 0, 1);
    }

    /// <summary>The map's width, in pixels.</summary>
    public int Width { get; }

    /// <summary>The map's height, in pixels.</summary>
    public int Height { get; }

    /// <summary>
    /// Whether the pixel at <paramref name="x"/>, <paramref name="y"/> is valid. Pixels are counted from the world's
    /// bottom-left corner, with y increasing upward, and a tile spans <see cref="PixelsPerTile"/> pixels on each axis.
    /// Pixels outside the map are not valid.
    /// </summary>
    public bool IsValid(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && _valid[y * Width + x];

    /// <summary>
    /// Whether the tile at <paramref name="x"/>, <paramref name="y"/> is a camera boundary. Tiles outside the world are
    /// boundaries, so a line that leaves the world crosses one.
    /// </summary>
    public bool IsBoundary(int x, int y) =>
        x < 0 || y < 0 || x >= _boundary.GetLength(0) || y >= _boundary.GetLength(1) || _boundary[x, y];

    /// <summary>
    /// The camera boundary of each tile in <paramref name="world"/>. Tiles outside every room are boundaries, and tiles
    /// in a room take the result of <see cref="World.IsCameraBoundary"/>.
    /// </summary>
    private static bool[,] Boundary(World world)
    {
        var boundary = new bool[world.Size.X, world.Size.Y];
        for (int x = 0; x < world.Size.X; x++)
        {
            for (int y = 0; y < world.Size.Y; y++)
            {
                boundary[x, y] = true;
            }
        }
        foreach (Room room in world.Rooms)
        {
            for (int x = room.Bounds.Position.X; x < room.Bounds.End.X; x++)
            {
                for (int y = room.Bounds.Position.Y; y < room.Bounds.End.Y; y++)
                {
                    boundary[x, y] = world.IsCameraBoundary(x, y);
                }
            }
        }
        return boundary;
    }

    /// <summary>
    /// Removes the edge pixels of valid regions in one half of a thinning step, and reports whether any were removed.
    /// </summary>
    /// <param name="firstHalf">
    /// Whether this is the first half of the step. The first half removes pixels on the right and bottom sides, and at
    /// the top-left corners. The second half removes pixels on the left and top sides, and at the bottom-right corners.
    /// </param>
    /// <returns>Whether this pass removed any pixels.</returns>
    /// <remarks>
    /// A valid pixel is removed only if its valid neighbours form one run around the ring of eight. Removing such a
    /// pixel does not split its region. Pixels with no valid neighbour are kept, and so are pixels with more than six,
    /// which lie inside a thick region. A lone pixel is therefore never removed, so a space that shrinks to a point
    /// keeps it.
    /// Unlike Zhang and Suen's thinning, this also removes line ends, which are pixels with one neighbour, to shorten
    /// lines. Each end is removed in only one half, the one that peels the side it faces. Otherwise a line one pixel
    /// thick, on the edge that both halves peel, would lose its end twice in one step. The two pixels of a two-pixel
    /// line face opposite ways, so they are never removed together.
    /// </remarks>
    private bool Thin(bool firstHalf)
    {
        // Collect the removals first, so that each decision sees the map as it was at the start of the pass.
        var removed = new List<int>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (!_valid[y * Width + x])
                {
                    continue;
                }
                // The eight neighbours, clockwise from the one above, with y increasing upward.
                bool up = IsValid(x, y + 1);
                bool upRight = IsValid(x + 1, y + 1);
                bool right = IsValid(x + 1, y);
                bool downRight = IsValid(x + 1, y - 1);
                bool down = IsValid(x, y - 1);
                bool downLeft = IsValid(x - 1, y - 1);
                bool left = IsValid(x - 1, y);
                bool upLeft = IsValid(x - 1, y + 1);
                ReadOnlySpan<bool> around = [up, upRight, right, downRight, down, downLeft, left, upLeft];

                // The number of valid neighbours, and the number of runs of valid neighbours around the ring. A run
                // starts wherever an invalid neighbour is followed by a valid one.
                int neighbours = 0;
                int runs = 0;
                for (int i = 0; i < around.Length; i++)
                {
                    neighbours += around[i] ? 1 : 0;
                    runs += !around[i] && around[(i + 1) % around.Length] ? 1 : 0;
                }
                if (neighbours is 0 or > 6 || runs != 1)
                {
                    continue;
                }
                // A pixel with one neighbour is the end of a line. It is removed in the first half if its neighbour is
                // left, up-left, up or down-left of it, and in the second half otherwise. A pixel with two to six
                // neighbours is removed when it lacks support on the side that this half peels.
                bool onEdge = neighbours == 1
                    ? firstHalf == (left || upLeft || up || downLeft)
                    : firstHalf
                        ? !(up && right && down) && !(right && down && left)
                        : !(up && right && left) && !(up && down && left);
                if (onEdge)
                {
                    removed.Add(y * Width + x);
                }
            }
        }
        foreach (int i in removed)
        {
            _valid[i] = false;
        }
        return removed.Count > 0;
    }

    /// <summary>
    /// Grows each valid pixel by up to <paramref name="pixels"/> in each direction along one axis, stopping only at the
    /// map's edge. <paramref name="dx"/> and <paramref name="dy"/> select the axis: <c>(1, 0)</c> is horizontal and
    /// <c>(0, 1)</c> is vertical.
    /// </summary>
    private void Grow(int pixels, int dx, int dy)
    {
        // Read from a copy, so that a pixel grown in this pass does not grow again in the same pass.
        bool[] before = (bool[])_valid.Clone();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (!before[y * Width + x])
                {
                    continue;
                }
                for (int d = -pixels; d <= pixels; d++)
                {
                    int gx = x + d * dx;
                    int gy = y + d * dy;
                    if (gx >= 0 && gy >= 0 && gx < Width && gy < Height)
                    {
                        _valid[gy * Width + gx] = true;
                    }
                }
            }
        }
    }
}
