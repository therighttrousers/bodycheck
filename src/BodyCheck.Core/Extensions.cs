using Godot;

namespace BodyCheck.Core;

/// <summary>
/// Adds conversions and helpers to Godot's types.
/// </summary>
public static class BodyCheckCoreExtensions
{
    extension(Vector2 self)
    {
        /// <summary>
        /// Adds a z component to this vector. For a position, supply the depth it is at. For a direction, an offset or
        /// a force in the plane of play, supply 0.
        /// </summary>
        public Vector3 ToVector3(float z)
        {
            return new Vector3(self.X, self.Y, z);
        }

        /// <summary>
        /// Snaps a direction to the nearest of eight directions: up, down, left, right and the four diagonals. The
        /// result has length 1, except for a zero direction, which gives (1, 0). Check for a dead zone first.
        /// </summary>
        public static Vector2 EightWay(Vector2 direction)
        {
            const float step = MathF.PI / 4;
            float angle = MathF.Round(direction.Angle() / step) * step;
            // Rounding to 6 places makes the components along the axes exactly zero.
            return new Vector2(MathF.Round(MathF.Cos(angle), 6), MathF.Round(MathF.Sin(angle), 6));
        }
    }

    extension(Vector3 self)
    {
        /// <summary>Drops the z component of this vector.</summary>
        public Vector2 ToVector2()
        {
            return new Vector2(self.X, self.Y);
        }
    }
}
