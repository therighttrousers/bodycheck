using System.Collections.Generic;

using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// The music of each area: a stream, which plays from its initial clip if it is an
/// <see cref="AudioStreamInteractive"/>. Areas that name the same stream share one instance of it, so the music
/// continues across the edge between them instead of fading.
/// </summary>
/// <remarks>
/// To give an area music, add its stream's path to <see cref="Paths"/>. An area with no path is silent, and so is
/// <see cref="Area.None"/>.
/// </remarks>
public static class AreaMusic
{
    private static readonly Dictionary<Area, string> Paths = new()
    {
        [Area.Outside] = "res://assets/music/invention13_interactive.tres",
        [Area.Entrance] = "res://assets/music/placeholders/339982__fullmetaljedi__jazz01-140bpm.wav",
    };

    /// <summary>Returns the stream of <paramref name="area"/>, or null if the area is silent.</summary>
    /// <remarks>
    /// <c>GD.Load</c> returns the instance already loaded from a path while anything still refers to it, so areas
    /// with the same path get the same instance while their music is in use.
    /// </remarks>
    public static AudioStream? StreamOf(Area area) =>
        Paths.TryGetValue(area, out string? path) ? GD.Load<AudioStream>(path) : null;
}
