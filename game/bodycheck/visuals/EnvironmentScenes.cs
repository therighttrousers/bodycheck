using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The table of the scene for each room environment. Load the game's table from <see cref="Path"/>. An artist can edit
/// it in Godot's inspector.
/// </summary>
[GlobalClass]
public partial class EnvironmentScenes : Resource
{
    /// <summary>The path to the game's table.</summary>
    public const string Path = "res://assets/environments/environment_scenes.tres";

    /// <summary>
    /// The scene for each room environment. Give every environment a scene with a <c>WorldEnvironment</c> child and a
    /// <c>Lighting</c> node, which contains the scene's lights for the environment mixer. A <c>Decorations</c> child is
    /// optional, but when present it must be a <see cref="RoomDecorations"/> with no empty decorator.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<RoomEnvironment, PackedScene> Scenes { get; set; } = new();
}
