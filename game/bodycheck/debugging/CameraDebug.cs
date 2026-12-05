using BodyCheck.Camera;
using BodyCheck.Core;

using Godot;

namespace BodyCheck.Debugging;

/// <summary>
/// Draws the camera's map, and the wanted, target and goal points that the camera reports, to tune its framing. Add it
/// to the scene, and set <see cref="Node3D.Visible"/> to show it. F1, the <c>camera_debug</c> action of <c>Play</c>,
/// switches it on and off.
/// </summary>
/// <remarks>
/// The map is drawn behind the tiles, so it shows only in open space. The lines and marks are drawn through the tiles.
/// The map is bright where the view's centre may be, and dim on boundary tiles. The wanted point is a cross. The target
/// is the view's centre as framed, and the goal is where the framing moves that centre toward. Both are diamonds.
/// The points come from <see cref="Telemetry"/> each frame while shown, so they match what the camera reported. It
/// processes while the tree is paused, as the camera does, and not while hidden.
/// </remarks>
public partial class CameraDebug : Node3D
{
    /// <summary>
    /// The depth of the map quad, at the face between the tiles and the tiles behind them. The tiles hide the map, so
    /// it shows only in open space.
    /// </summary>
    private const float MapDepth = -0.5f;
    /// <summary>
    /// The depth of the lines and markers, at the tiles' front faces, the plane at which the camera's framing is
    /// measured.
    /// </summary>
    private const float PointDepth = 0.5f;
    /// <summary>The half-size of the wanted cross and of the target and goal diamonds, in tiles.</summary>
    private const float MarkSize = 0.3f;
    /// <summary>The corners of a diamond marker, in order around its centre.</summary>
    private readonly Vector2[] DiamondCorners = [new(MarkSize, 0), new(0, MarkSize), new(-MarkSize, 0), new(0, -MarkSize)];
    /// <summary>
    /// Half the width of a drawn line, in tiles. It is half a tile pixel, so a line is one pixel wide.
    /// </summary>
    private const float LineHalfWidth = 0.5f / Constants.TilePixels;

    /// <summary>The colour of the map's valid pixels, where the view's centre may be.</summary>
    private static readonly Color ValidColor = new(0.2f, 1, 0.4f, 0.1f);
    /// <summary>The colour of camera boundary tiles, which the framing keeps out of view.</summary>
    private static readonly Color BoundaryColor = new(1, 0.2f, 0.2f, 0.1f);
    /// <summary>The colour of the wanted point and its line to the target.</summary>
    private static readonly Color WantedColor = new(1, 0.9f, 0.2f, 0.5f);
    /// <summary>The colour of the target point.</summary>
    private static readonly Color TargetColor = new(1, 1, 1, 0.5f);
    /// <summary>The colour of the goal point and its line from the target.</summary>
    private static readonly Color GoalColor = new(0.2f, 0.2f, 1, 0.25f);

    /// <summary>The map to draw.</summary>
    private readonly CameraMap _map;
    /// <summary>The quad that shows the map. Its mesh is made the first time the view is shown.</summary>
    private readonly MeshInstance3D _mapQuad = new()
    {
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Layers = (uint)RenderLayer.InMap,
    };
    /// <summary>The mesh of the lines and markers. It is rebuilt each frame.</summary>
    private readonly ImmediateMesh _pointsMesh = new();

    /// <summary>Creates a view of <paramref name="map"/>. The map is drawn the first time the view is shown.</summary>
    /// <param name="map">The camera's map. Supply the map that the camera uses.</param>
    public CameraDebug(CameraMap map)
    {
        _map = map;
        AddChild(_mapQuad);
        AddChild(new MeshInstance3D
        {
            Mesh = _pointsMesh,
            Layers = (uint)RenderLayer.InMap,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                // Draw over the world, so that the lines show through geometry.
                NoDepthTest = true,
                // Draw both sides, so that it doesn't matter which way round a triangle's corners go.
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo = true,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
        });
    }

    public override void _Ready()
    {
        // Run while the tree is paused, such as in menus, phases and cutscenes, so the view keeps showing what the
        // camera does.
        ProcessMode = ProcessModeEnum.Always;
        Shown();
    }

    public override void _Notification(int what)
    {
        // Godot sends this when visibility changes, so the view can start or stop drawing.
        if (what == NotificationVisibilityChanged && IsInsideTree())
        {
            Shown();
        }
    }

    public override void _Process(double delta)
    {
        // Clear first, so a frame without telemetry draws nothing.
        _pointsMesh.ClearSurfaces();
        // The camera reports these three points. Draw nothing until all three are reported.
        if (Telemetry.Get(Metric.CameraWanted) is not Vector2 wanted
            || Telemetry.Get(Metric.CameraTarget) is not Vector2 target
            || Telemetry.Get(Metric.CameraGoal) is not Vector2 goal)
        {
            return;
        }
        _pointsMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        // Lines join the wanted point to the target, and the target to the goal. The wanted point is a cross, and the
        // target and goal are diamonds.
        Line(wanted, target, WantedColor);
        Line(target, goal, GoalColor);
        Line(wanted + new Vector2(-MarkSize, -MarkSize), wanted + new Vector2(MarkSize, MarkSize), WantedColor);
        Line(wanted + new Vector2(-MarkSize, MarkSize), wanted + new Vector2(MarkSize, -MarkSize), WantedColor);
        for (int i = 0; i < DiamondCorners.Length; i++)
        {
            Line(target + DiamondCorners[i], target + DiamondCorners[(i + 1) % DiamondCorners.Length], TargetColor);
        }
        for (int i = 0; i < DiamondCorners.Length; i++)
        {
            Line(goal + DiamondCorners[i], goal + DiamondCorners[(i + 1) % DiamondCorners.Length], GoalColor);
        }
        _pointsMesh.SurfaceEnd();
    }

    /// <summary>
    /// Matches the per-frame update to the visibility. Clears the lines when hidden, and builds the map the first time
    /// it is shown.
    /// </summary>
    private void Shown()
    {
        // Run the per-frame update only while visible.
        SetProcess(Visible);
        if (!Visible)
        {
            _pointsMesh.ClearSurfaces();
            return;
        }
        if (_mapQuad.Mesh is not null)
        {
            return;
        }
        // Valid pixels are green, boundary tiles are red, and the rest are transparent.
        var image = Image.CreateEmpty(_map.Width, _map.Height, useMipmaps: false, Image.Format.Rgba8);
        for (int y = 0; y < _map.Height; y++)
        {
            for (int x = 0; x < _map.Width; x++)
            {
                Color color = _map.IsValid(x, y) ? ValidColor
                    : _map.IsBoundary(x / CameraMap.PixelsPerTile.X, y / CameraMap.PixelsPerTile.Y) ? BoundaryColor
                    : Colors.Transparent;
                // Image rows start at the top, so flip the map's y.
                image.SetPixel(x, _map.Height - 1 - y, color);
            }
        }
        // The quad's size is in tiles, not pixels.
        var size = new Vector2((float)_map.Width / CameraMap.PixelsPerTile.X, (float)_map.Height / CameraMap.PixelsPerTile.Y);
        // Place the quad's bottom-left corner at the origin, not its centre.
        _mapQuad.Mesh = new QuadMesh
        {
            Size = size,
            CenterOffset = new Vector3(size.X / 2, size.Y / 2, MapDepth),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                // Nearest filtering keeps each pixel sharp instead of blurred.
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                AlbedoTexture = ImageTexture.CreateFromImage(image),
            },
        };
    }

    /// <summary>
    /// Adds a line from <paramref name="from"/> to <paramref name="to"/> to the lines mesh, as a strip of two triangles
    /// in <paramref name="color"/>. Adds nothing if the two points are the same.
    /// </summary>
    private void Line(Vector2 from, Vector2 to, Color color)
    {
        Vector2 along = to - from;
        // A line with no length has no direction, so it can't be widened.
        if (along.LengthSquared() < 1e-8f)
        {
            return;
        }
        // Widen the line into a strip, using the direction perpendicular to it.
        Vector2 side = along.Orthogonal().Normalized() * LineHalfWidth;
        Vector3 a = At(from - side), b = At(from + side), c = At(to + side), d = At(to - side);
        // The strip is two triangles: a, b, c and a, c, d.
        foreach (Vector3 corner in (Vector3[])[a, b, c, a, c, d])
        {
            _pointsMesh.SurfaceSetColor(color);
            _pointsMesh.SurfaceAddVertex(corner);
        }
    }

    /// <summary>Places a world position, in tiles, at the depth of the lines.</summary>
    private static Vector3 At(Vector2 point) => new(point.X, point.Y, PointDepth);
}
