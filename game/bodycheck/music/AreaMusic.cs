using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// The table of the music of each area. Load the game's table from <see cref="Path"/>. A composer can edit it in Godot's
/// inspector.
/// </summary>
[GlobalClass]
public partial class AreaMusic : Resource
{
    /// <summary>The path to the game's table.</summary>
    public const string Path = "res://assets/music/area_music.tres";

    /// <summary>
    /// The stream of each area, which plays from its initial clip if it is an <see cref="AudioStreamInteractive"/>. An
    /// area missing from the table is silent. Give areas the same stream to continue the music across the edge between
    /// them.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<Area, AudioStream> Streams { get; set; } = new();

    /// <summary>Returns the stream of <paramref name="area"/>, or null if the area is silent.</summary>
    public AudioStream? StreamOf(Area area) => Streams.TryGetValue(area, out AudioStream? stream) ? stream : null;
}
