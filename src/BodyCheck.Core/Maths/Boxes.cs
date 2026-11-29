using Godot;

namespace BodyCheck.Core.Maths;

/// <summary>Measures the distance from points to axis-aligned boxes, each given by its centre and half size.</summary>
public static class Boxes
{
    /// <summary>
    /// Returns the distance from <paramref name="point"/> to the nearest part of the box, or zero if the point is
    /// inside it. To find the distance between two boxes, pass one box's centre as <paramref name="point"/>, the
    /// other's centre as <paramref name="center"/>, and the sum of their half sizes as <paramref name="halfSize"/>.
    /// </summary>
    /// <param name="point">The point to measure from.</param>
    /// <param name="center">The centre of the box.</param>
    /// <param name="halfSize">Half the box's width and height. Should not be negative.</param>
    public static float Distance(Vector2 point, Vector2 center, Vector2 halfSize) =>
        ((point - center).Abs() - halfSize).Max(Vector2.Zero).Length();

    /// <summary>
    /// Returns the signed distance from <paramref name="point"/> to the edge of the box: positive outside it, zero on
    /// its edge, and negative inside it. Inside the box, the value is minus the distance to the nearest edge. The
    /// result is continuous across the edge, so callers can blend by it as well as compare it with a threshold.
    /// </summary>
    /// <param name="point">The point to measure from.</param>
    /// <param name="center">The centre of the box.</param>
    /// <param name="halfSize">Half the box's width and height. Should not be negative.</param>
    public static float SignedDistance(Vector2 point, Vector2 center, Vector2 halfSize)
    {
        Vector2 outside = (point - center).Abs() - halfSize;
        // Outside the box, the first term is the distance to the nearest edge or corner and the second is zero. Inside
        // it, the first term is zero and the second is the negative depth to the nearest face.
        return outside.Max(Vector2.Zero).Length() + Mathf.Min(Mathf.Max(outside.X, outside.Y), 0);
    }
}
