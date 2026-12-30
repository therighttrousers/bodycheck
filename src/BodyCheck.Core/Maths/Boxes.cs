using Godot;

namespace BodyCheck.Core.Maths;

/// <summary>Measures distances to axis-aligned boxes, each given by its centre and half size.</summary>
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
    /// Returns how far to move a box from a circle's centre, along <paramref name="direction"/>, so that the box just
    /// touches the circle from outside. Both start centred on the same point.
    /// </summary>
    /// <param name="direction">The direction to move the box in, as a unit vector.</param>
    /// <param name="halfSize">Half the box's width and height. Should not be negative.</param>
    /// <param name="radius">The circle's radius. Should not be negative.</param>
    public static float DistanceToTouchCircle(Vector2 direction, Vector2 halfSize, float radius)
    {
        direction = direction.Abs();
        // A side of the box touches the circle if the circle's centre is level with that side.
        float side = direction.X > 0 ? (halfSize.X + radius) / direction.X : float.PositiveInfinity;
        if (side * direction.Y <= halfSize.Y)
        {
            return side;
        }
        float end = direction.Y > 0 ? (halfSize.Y + radius) / direction.Y : float.PositiveInfinity;
        if (end * direction.X <= halfSize.X)
        {
            return end;
        }
        // Otherwise a corner touches it: solve |distance * direction - halfSize| = radius for the farther solution.
        float along = direction.Dot(halfSize);
        return along + MathF.Sqrt(along * along - halfSize.LengthSquared() + radius * radius);
    }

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
