using Godot;

namespace BodyCheck.Core.Maths;

/// <summary>
/// Walks a line segment through a grid of unit cells, using Amanatides and Woo's voxel traversal algorithm. On a grid,
/// this does what the engine's space queries do for bodies, without needing a scene. A predicate decides which cells
/// block the segment.
/// </summary>
public static class GridSpace
{
    /// <summary>
    /// Returns the point where the segment from <paramref name="from"/> to <paramref name="to"/> first enters a cell
    /// that <paramref name="hits"/> reports, or null if it enters none. Cell (x, y) is the unit square from (x, y) to
    /// (x + 1, y + 1). The cell that contains <paramref name="from"/> is not tested, because the segment doesn't enter
    /// it, so the caller must check that cell itself.
    /// </summary>
    /// <param name="from">The start of the segment, in grid units.</param>
    /// <param name="to">The end of the segment, in grid units. The cell that contains it is tested.</param>
    /// <param name="hits">
    /// Returns whether the cell at the given x and y blocks the segment. It is called once for each cell that the
    /// segment enters after the start cell, in order along the segment. It is not called after the first cell that
    /// returns true, and not at all when <paramref name="from"/> and <paramref name="to"/> are in the same cell.
    /// </param>
    /// <returns>The point on the segment where it enters the first blocking cell, or null.</returns>
    public static Vector2? CastRay(Vector2 from, Vector2 to, Func<int, int, bool> hits)
    {
        int x = Mathf.FloorToInt(from.X);
        int y = Mathf.FloorToInt(from.Y);
        int endX = Mathf.FloorToInt(to.X);
        int endY = Mathf.FloorToInt(to.Y);
        Vector2 d = to - from;
        int stepX = Math.Sign(endX - x);
        int stepY = Math.Sign(endY - y);
        // nextX and nextY are the fractions of the segment at which it next crosses a vertical or horizontal cell edge.
        // deltaX and deltaY are the fractions between successive edges of each kind. They are infinite if the segment
        // never crosses that kind of edge.
        float deltaX = stepX == 0 ? float.PositiveInfinity : 1 / MathF.Abs(d.X);
        float deltaY = stepY == 0 ? float.PositiveInfinity : 1 / MathF.Abs(d.Y);
        float nextX = stepX > 0 ? (x + 1 - from.X) * deltaX : stepX < 0 ? (from.X - x) * deltaX : float.PositiveInfinity;
        float nextY = stepY > 0 ? (y + 1 - from.Y) * deltaY : stepY < 0 ? (from.Y - y) * deltaY : float.PositiveInfinity;

        // Each step enters one more cell, so the walk takes exactly as many steps as it takes to reach the end cell.
        // The guard below stops stepping along an axis once that axis reaches the end cell, so that rounding can't
        // carry the walk past it.
        int steps = Math.Abs(endX - x) + Math.Abs(endY - y);
        for (int n = 0; n < steps; n++)
        {
            float t;
            // Step across whichever edge the segment reaches first. On a tie this steps in x, so a segment through a
            // grid corner also tests a cell that it only touches. Once the segment is on the end row, it can only step
            // in x, and once it is on the end column, it can only step in y.
            if (y == endY || (x != endX && nextX <= nextY))
            {
                x += stepX;
                t = nextX;
                nextX += deltaX;
            }
            else
            {
                y += stepY;
                t = nextY;
                nextY += deltaY;
            }
            if (hits(x, y))
            {
                // Rounding can put t a little past the end of the segment, so clamp it.
                return from + d * MathF.Min(t, 1);
            }
        }
        return null;
    }
}
