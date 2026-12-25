namespace BodyCheck.Core;

/// <summary>
/// One of the two strips of a world, one behind the other. Each is one tile deep and has its own tiles. A body's Z
/// determines which strip it is in. A deep body, such as a door, spans both.
/// </summary>
public enum Strip
{
    /// <summary>The strip at <see cref="Constants.ForegroundZ"/>, where the player starts.</summary>
    Foreground,

    /// <summary>The strip at <see cref="Constants.BackgroundZ"/>, just behind the foreground.</summary>
    Background,
}

/// <summary>Converts between strips and Z.</summary>
public static class Strips
{
    extension(Strip self)
    {
        /// <summary>The Z of the middle of this strip.</summary>
        public float Z => self switch
        {
            Strip.Foreground => Constants.ForegroundZ,
            Strip.Background => Constants.BackgroundZ,
        };

        /// <summary>The other strip.</summary>
        public Strip Other => self switch
        {
            Strip.Foreground => Strip.Background,
            Strip.Background => Strip.Foreground,
        };

        /// <summary>
        /// Returns the strip that contains <paramref name="z"/>, or the nearer strip if neither contains it.
        /// </summary>
        public static Strip At(float z) => z < Constants.StripBoundaryZ ? Strip.Background : Strip.Foreground;
    }
}
