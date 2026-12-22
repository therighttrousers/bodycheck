using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The table of the scene for each kind of tile. Load the game's table from <see cref="Path"/>. An artist can edit it in
/// Godot's inspector.
/// </summary>
[GlobalClass]
public partial class TileScenes : Resource
{
    /// <summary>The path to the game's table.</summary>
    public const string Path = "res://assets/tiles/tile_scenes.tres";

    /// <summary>
    /// The scene for each kind of tile. Give every kind except <see cref="TileIndex.Empty"/> a scene that contains a
    /// <see cref="MeshInstance3D"/>, whose mesh draws the tile.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<TileIndex, PackedScene> Scenes { get; set; } = new();
}
