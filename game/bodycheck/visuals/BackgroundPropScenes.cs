using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The table of the scene for each model of background prop. Load the game's table from <see cref="Path"/>. An artist
/// can edit it in Godot's inspector.
/// </summary>
[GlobalClass]
public partial class BackgroundPropScenes : Resource
{
    /// <summary>The path to the game's table.</summary>
    public const string Path = "res://assets/entities/background_prop_scenes.tres";

    /// <summary>
    /// The scene for each model, and how to stretch it. A model may be missing, such as one that hasn't been made yet, so
    /// look it up with <c>TryGetValue</c>.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<BackgroundPropModel, BackgroundPropEntry> Scenes { get; set; } = new();
}
