using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>How a model is fitted to the box that its entity has in LDtk. Nothing changes along Z.</summary>
/// <remarks>
/// Resources save a stretch method as its number, so renumbering the methods changes what their entries mean. Give a new
/// method a number that no method has had.
/// </remarks>
public enum StretchMethod
{
    /// <summary>The model keeps its size, whatever the size of the box.</summary>
    None = 0,
    /// <summary>The whole model is scaled to the box's width and height, so its aspect ratio can change.</summary>
    Scale = 1,
    /// <summary>
    /// The model is three slices, one above another, named <c>Bottom</c>, <c>Middle</c> and <c>Top</c>. The bottom and
    /// top slices are scaled to the box's width and keep their aspect ratio. The middle slice fills the height between
    /// them.
    /// </summary>
    VerticalThreeSlice = 2,
}

/// <summary>
/// The scene for one <see cref="BackgroundPropModel"/>, and how to stretch it. <see cref="BackgroundPropScenes"/> lists
/// the entries.
/// </summary>
[GlobalClass]
public partial class BackgroundPropEntry : Resource
{
    /// <summary>
    /// The prop's scene. Its root must be a <see cref="Node3D"/>, with its origin at the centre of the prop's box.
    /// </summary>
    [Export]
    public PackedScene Scene { get; set; } = null!;

    /// <summary>
    /// How to fit the scene to the prop's box. The other properties are used only if this isn't
    /// <see cref="StretchMethod.None"/>.
    /// </summary>
    [Export]
    public StretchMethod StretchMethod { get; set; } = StretchMethod.None;

    /// <summary>The path from the scene's root to the <see cref="Node3D"/> to stretch.</summary>
    [Export]
    public string NodePath { get; set; } = "Model";

    /// <summary>
    /// The size, in tiles, of the box that the model fills before it is stretched. The box is centred on the model's
    /// origin. Supply a positive width and height if the model is stretched.
    /// </summary>
    [Export]
    public Vector2I ModelSize { get; set; }
}
