using System;

using Godot;

namespace BodyCheck.Environments;

/// <summary>
/// A layer of a backdrop, drawn as a quad. Along each axis whose <c>RepeatX</c> or <c>RepeatY</c> is set, the quad
/// covers the camera's view and moves with the camera. Along any other axis, it keeps its authored place and size.
/// The texture stays fixed in the world either way.
/// </summary>
/// <remarks>
/// A layer is authored as an ordinary quad under an environment scene's <c>Backdrop</c> node. Its position and scaled
/// size give where one copy of the picture is in the world. The script doesn't run in the editor, so the editor shows
/// the quad as authored. The camera's perspective gives the parallax, so the deeper the layer, the slower it seems to
/// move. The design is in <c>docs/designs/rendering.md</c>. Scale the node rather than rotating it, and give it a
/// <see cref="QuadMesh"/> with a <see cref="StandardMaterial3D"/>. Layers can share the scene's mesh and material, but
/// each one changes its own every frame, so it draws with copies.
/// </remarks>
public partial class BackdropLayer : MeshInstance3D
{
    // The fraction of the view's half size that a repeating axis's quad extends past each side. The quad is placed from
    // the camera each frame, so without this margin its edges show when the camera moves on before the quad catches up.
    private const float Margin = 0.1f;

    // The quad that this layer draws, a copy of the scene's mesh. Its size is set every frame.
    private QuadMesh _quad = null!;
    // The layer's own copy of the scene's material. Its UV offset and scale are set every frame.
    private StandardMaterial3D _material = null!;
    // The layer's authored position. The texture is fixed at this point, though the layer moves every frame.
    private Vector3 _centre;
    // The layer's authored size in world units, with its scale applied.
    private Vector2 _size;
    // The albedo texture's size in pixels, or zero if there is no texture.
    private Vector2 _texels;

    /// <summary>
    /// Whether the texture repeats across the layer's width. If not, it is drawn once at the layer's authored place and
    /// size along the width.
    /// </summary>
    [Export] public bool RepeatX { get; set; } = true;

    /// <summary>
    /// Whether the texture repeats across the layer's height. If not, it is drawn once at the layer's authored place
    /// and size along the height. Turn it off for a horizon, such as mountains.
    /// </summary>
    [Export] public bool RepeatY { get; set; } = true;

    /// <summary>
    /// Checks that the layer can be drawn, then copies its mesh and material. Throws if the node is rotated, or if its
    /// mesh or material has the wrong type.
    /// </summary>
    public override void _Ready()
    {
        // The layer's axes must match the world's, so the layer can only be scaled. Its scale is folded into _size.
        Basis basis = GlobalBasis;
        Vector3 scale = basis.Scale;
        if (!basis.IsEqualApprox(Basis.FromScale(scale)))
        {
            throw new InvalidOperationException($"The backdrop layer {GetPath()} is turned; it may only be scaled.");
        }
        if (Mesh is not QuadMesh quad)
        {
            throw new InvalidOperationException($"The backdrop layer {GetPath()}'s mesh isn't a {nameof(QuadMesh)}.");
        }
        if (GetActiveMaterial(0) is not StandardMaterial3D material)
        {
            throw new InvalidOperationException(
                $"The backdrop layer {GetPath()}'s material isn't a {nameof(StandardMaterial3D)}.");
        }

        // The layer is placed every frame, to match the camera as it is drawn in that frame. Physics interpolation would
        // draw it between earlier placements instead.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        // Keep the authored placement, since the layer moves itself every frame.
        _centre = GlobalPosition;
        _size = new Vector2(quad.Size.X * scale.X, quad.Size.Y * scale.Y);
        _texels = material.AlbedoTexture?.GetSize() ?? Vector2.Zero;

        // Remove the scale, which is now in _size.
        GlobalBasis = Basis.Identity;
        // Copy the mesh and material, because the layer changes them every frame and the scene's resources may be
        // shared.
        _quad = (QuadMesh)quad.Duplicate();
        Mesh = _quad;
        _material = (StandardMaterial3D)material.Duplicate();
        // The texture is mapped by UV across the quad, not by world position, and it must repeat for Axis to offset it.
        _material.Uv1Triplanar = false;
        _material.Uv1WorldTriplanar = false;
        _material.TextureRepeat = true;
        // Draw the copy, not the material on the mesh.
        MaterialOverride = _material;
    }

    /// <summary>
    /// Fits the quad to the camera's view along each repeating axis, and sets its UVs so that the texture stays fixed
    /// in the world. Does nothing without a camera, so the layer keeps its last placement.
    /// </summary>
    public override void _Process(double delta)
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera is null)
        {
            return;
        }

        // The camera moves on physics ticks and is drawn interpolated between them, so use where it is drawn.
        Vector3 eye = camera.GetGlobalTransformInterpolated().Origin;
        // The distance from the camera to the layer's plane, along the view axis. The camera looks along negative z,
        // so this is positive when the layer lies ahead of the camera.
        float depth = eye.Z - _centre.Z;
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        // The half-height of the view at the layer's depth. Godot's cameras take their field of view as vertical by
        // default. The margin extends the quad past the view's edges.
        float halfHeight = depth * Mathf.Tan(Mathf.DegToRad(camera.Fov / 2)) * (1 + Margin);
        // Scale the half-height by the viewport's aspect ratio to get the half-width.
        float halfWidth = halfHeight * viewport.X / viewport.Y;

        // Fit the quad to the view on each axis. The UV offset and scale keep the texture fixed in the world.
        (float x, float width, float u, float uScale) =
            Axis(RepeatX, eye.X, halfWidth, _centre.X, _size.X, _texels.X, sign: 1);
        (float y, float height, float v, float vScale) =
            Axis(RepeatY, eye.Y, halfHeight, _centre.Y, _size.Y, _texels.Y, sign: -1);
        // Move the layer within its own plane, keeping its authored depth.
        GlobalPosition = new Vector3(x, y, _centre.Z);
        _quad.Size = new Vector2(width, height);
        _material.Uv1Scale = new Vector3(uScale, vScale, 1);
        _material.Uv1Offset = new Vector3(u, v, 0);

        // Godot sorts transparent objects by their straight-line distance from the camera, minus SortingOffset. Setting
        // the offset to that distance minus the depth along the view makes the sort key the depth, so a layer far above
        // or below the view doesn't sort behind a deeper one. This relies on the camera never turning, so that its view
        // is along -Z.
        Vector3 centre = GlobalTransform * GetAabb().GetCenter();
        SortingOffset = eye.DistanceTo(centre) - (eye.Z - centre.Z);
    }

    /// <summary>
    /// Places the quad and maps the texture along one axis. If <paramref name="repeat"/> is true, the quad spans the
    /// view and the texture stays fixed in the world. Otherwise, the quad keeps the layer's authored centre and size.
    /// </summary>
    /// <param name="repeat">Whether the texture repeats along this axis.</param>
    /// <param name="eye">The camera's position along this axis.</param>
    /// <param name="halfView">Half the view's extent along this axis, at the layer's depth.</param>
    /// <param name="centre">The layer's authored centre along this axis.</param>
    /// <param name="size">The layer's authored size along this axis, in world units. Should be positive.</param>
    /// <param name="texels">The texture's size along this axis in pixels, or zero if there is no texture.</param>
    /// <param name="sign">1 for the x-axis, or -1 for the y-axis, whose texture rows run downward.</param>
    /// <returns>The quad's centre and size along this axis, and the UV offset and scale.</returns>
    private static (float Centre, float Size, float Offset, float Scale) Axis(
        bool repeat, float eye, float halfView, float centre, float size, float texels, float sign)
    {
        // Drawn once: the quad keeps the layer's authored placement. The UVs stop half a texel inside each edge,
        // because the texture repeats, and filtering at an edge would otherwise blend in the texture's opposite edge.
        if (!repeat)
        {
            float inset = texels > 0 ? 0.5f / texels : 0;
            return (centre, size, inset, 1 - 2 * inset);
        }
        // Repeating: the quad is centred on the eye, so it spans the view. Each repeat is size world units wide, so the
        // quad contains 2 * halfView / size repeats.
        float start = eye - sign * halfView;
        // Where the quad starts, in repeats from the layer's authored start edge, which is repeat 0. For the y-axis
        // (sign -1) the start is the top edge, because texture rows run downward. Only the fractional part matters,
        // since the texture repeats. Keeping it small keeps precision when the camera is far from the authored copy.
        float offset = sign * (start - centre) / size + 0.5f;
        return (eye, 2 * halfView, offset - Mathf.Floor(offset), 2 * halfView / size);
    }
}
