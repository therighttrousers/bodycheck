using System;
using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Input;
using BodyCheck.Look;

using Godot;

namespace BodyCheck.Debugging;

/// <summary>
/// Draws the collision shapes, the contact points of physics bodies, and the corner corrections over the world. Press
/// F4 to show or hide it.
/// </summary>
/// <remarks>
/// Shapes show as Godot's own debug wireframe does with visible collision shapes on, so that a body's shape can be
/// compared with its model. Only enabled shapes show.
/// Contacts show as small diamonds in Godot's contact colour. Every entity reports its contacts. A contact between two
/// entities shows twice, a point on each, as of the engine's last physics step.
/// The last corner correction shows for a moment, fading: a line from where the entity was, marked with a diamond, to
/// where it was nudged. The line is at least a couple of pixels long, so that the smallest nudge shows.
/// While shown, it reads the shapes and contacts from the engine each frame, so it shows the whole loaded world,
/// including entities added since. While hidden, it doesn't process, so it costs nothing.
/// Show it only once it is in the scene tree. <see cref="Visible"/> is read from whether the node processes, and
/// _Ready turns processing off, so a Visible set before then is undone.
/// </remarks>
public partial class CollisionDebug : Node
{
    /// <summary>
    /// The name of the debug mesh that is added under each collision shape, so that it can be found and removed.
    /// </summary>
    private const string MeshName = "DebugMeshInstance";

    /// <summary>The radius of a contact point or diamond marker, in tiles. It is 1.5 pixels.</summary>
    private const float PointRadius = 1.5f / Constants.TilePixels;

    /// <summary>How long a corner correction stays visible, in real seconds.</summary>
    private const float CorrectionShowTime = 1.0f;
    /// <summary>The shortest nudge drawn, in tiles, so that a small nudge is still visible.</summary>
    private const float CorrectionNudgeMinLength = 2f / Constants.TilePixels;
    /// <summary>Half the width of a corner correction's line, in tiles. The line is one pixel wide.</summary>
    private const float CorrectionHalfWidth = 0.5f / Constants.TilePixels;

    /// <summary>The view whose world the debug draws into.</summary>
    private readonly GameView _worldView;
    /// <summary>The action that shows and hides the debug.</summary>
    private readonly InputAction _toggle;
    /// <summary>The node that draws a diamond at each contact point, using one instance per point.</summary>
    private readonly MultiMeshInstance3D _points;
    /// <summary>
    /// The contact points found by the last call to <see cref="Show"/>. Reused, so that the list isn't reallocated each
    /// time.
    /// </summary>
    private readonly List<Vector3> _positions = [];
    /// <summary>
    /// The mesh of the corner correction. It is cleared and redrawn from telemetry on every call to <see cref="Show"/>,
    /// which is every frame while shown, and once more when hidden.
    /// </summary>
    private readonly ImmediateMesh _correctionMesh = new();
    /// <summary>The node that shows the corner correction mesh.</summary>
    private readonly MeshInstance3D _correction;

    /// <summary>
    /// Creates the debug view for <paramref name="worldView"/>. The view is hidden until it is shown.
    /// </summary>
    /// <param name="worldView">
    /// The view whose world the debug draws into. Supply the view that contains the world's bodies.
    /// </param>
    /// <param name="debug">The input context whose <c>collisions</c> action shows and hides the debug.</param>
    public CollisionDebug(GameView worldView, InputContext debug)
    {
        _worldView = worldView;
        _toggle = debug.Action("collisions");
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            // Draw through the bodies, since the points are inside them.
            NoDepthTest = true,
            // Use the editor's contact colour, so that the points match the editor's own debug view.
            AlbedoColor = ProjectSettings.GetSetting("debug/shapes/collision/contact_color").AsColor(),
        };
        var mesh = new SphereMesh
        {
            Radius = PointRadius,
            Height = 2 * PointRadius,
            // Four radial segments and one ring make a diamond, not a sphere.
            RadialSegments = 4,
            Rings = 1,
            Material = material,
        };
        _points = new MultiMeshInstance3D
        {
            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh },
            Layers = (uint)RenderLayer.InMap,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // Each instance shows the contact at its index in this frame, so interpolating would blend from the old
            // contact there.
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            Visible = false,
        };
        _correction = new MeshInstance3D
        {
            Mesh = _correctionMesh,
            Layers = (uint)RenderLayer.InMap,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                NoDepthTest = true,
                // Draw both sides, so that it doesn't matter which way round a triangle's corners go.
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                // The correction's colour and fade come from its vertex colours.
                VertexColorUseAsAlbedo = true,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            Visible = false,
        };
    }

    /// <summary>
    /// Whether the debug is shown. Setting it shows or hides the points, the corner correction and the shape meshes,
    /// and turns the per-frame update on or off.
    /// </summary>
    public bool Visible
    {
        get => IsProcessing();
        set
        {
            // Processing drives the per-frame update in _Process.
            SetProcess(value);
            _points.Visible = value;
            _correction.Visible = value;
            // Call this now, not on the next frame: when hidden, processing stops, so the meshes must be removed here.
            Show(value);
        }
    }

    public override void _Ready()
    {
        // Run while the tree is paused, such as in menus, phases and cutscenes, so the debug can be shown then.
        ProcessMode = ProcessModeEnum.Always;
        // Start hidden. Godot turns processing on before _Ready, because _Process is overridden, so turn it off here.
        SetProcess(false);
        // The nodes go in the world, so that they draw in the world's coordinates.
        _worldView.Viewport.AddChild(_points);
        _worldView.Viewport.AddChild(_correction);
    }

    /// <summary>Shows or hides the debug when its key is pressed.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_toggle.JustPressed)
        {
            Visible = !Visible;
        }
    }

    /// <summary>Updates the debug every frame, as the shapes and contacts move.</summary>
    public override void _Process(double delta) => Show(true);

    /// <summary>
    /// Shows or hides the collision shapes, the contact points and the corner correction. Calling it with
    /// <paramref name="show"/> set to false hides them.
    /// </summary>
    private void Show(bool show)
    {
        // Collect the contact points again on each call, as the bodies move.
        _positions.Clear();
        // Search the CollisionObject3D nodes, since a collision shape works only under one, so this finds every shape.
        foreach (Node node in _worldView.Viewport.FindChildren("*", nameof(CollisionObject3D), owned: false))
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is CollisionShape3D shape)
                {
                    ShowMesh(shape, show && !shape.Disabled);
                }
            }
            // Only bodies that monitor contacts report them.
            if (show && node is RigidBody3D { ContactMonitor: true } body)
            {
                AddContacts(body);
            }
        }
        ShowPoints();
        ShowCornerCorrection(show);
    }

    /// <summary>
    /// Adds the shape's Godot debug mesh under <paramref name="shape"/> when <paramref name="show"/> is true, or
    /// removes it when false. Does nothing if the mesh is already as asked for, since this is called every frame.
    /// </summary>
    private static void ShowMesh(CollisionShape3D shape, bool show)
    {
        var mesh = shape.GetNodeOrNull<MeshInstance3D>(MeshName);
        if (show && mesh is null && shape.Shape is not null)
        {
            shape.AddChild(new MeshInstance3D
            {
                Name = MeshName,
                Mesh = shape.Shape.GetDebugMesh(),
                Layers = (uint)RenderLayer.InMap,
            });
        }
        else if (!show && mesh is not null)
        {
            mesh.QueueFree();
        }
    }

    /// <summary>Adds the contact points of <paramref name="body"/> to the list of points.</summary>
    private void AddContacts(RigidBody3D body)
    {
        // A body that isn't in a physics space has no physics state to read.
        if (!PhysicsServer3D.BodyGetSpace(body.GetRid()).IsValid)
        {
            return;
        }
        PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(body.GetRid());
        for (int i = 0; i < state.GetContactCount(); i++)
        {
            // Despite its name, GetContactLocalPosition returns a global position.
            _positions.Add(state.GetContactLocalPosition(i));
        }
    }

    /// <summary>Places a diamond at each contact point found by the last call to <see cref="Show"/>.</summary>
    private void ShowPoints()
    {
        MultiMesh multimesh = _points.Multimesh;
        // Grow to the list's capacity, not its count, so that the buffer is resized less often.
        if (_positions.Count > multimesh.InstanceCount)
        {
            multimesh.InstanceCount = _positions.Capacity;
        }
        for (int i = 0; i < _positions.Count; i++)
        {
            multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, _positions[i]));
        }
        // Draw only the points found this time, not the rest of the buffer.
        multimesh.VisibleInstanceCount = _positions.Count;
    }

    /// <summary>
    /// Draws the most recent corner correction: a fading line from where the entity was, marked with a diamond, to
    /// where it was nudged. It is drawn for <see cref="CorrectionShowTime"/> seconds after the correction, and not when
    /// hidden.
    /// </summary>
    private void ShowCornerCorrection(bool show)
    {
        // Clear first, so that the mesh is empty when nothing is shown.
        _correctionMesh.ClearSurfaces();
        // With no correction reported, the fallback makes the age infinite, so nothing is drawn.
        float age = Time.GetTicksMsec() / 1000f - Telemetry.Get(Metric.CornerCorrectionTime, float.NegativeInfinity);
        if (!show || age > CorrectionShowTime)
        {
            return;
        }

        var center = Telemetry.Get<Vector2>(Metric.CornerCorrectionCenter);
        var nudge = Telemetry.Get<Vector2>(Metric.CornerCorrectionNudge);
        var nudgeLength = nudge.Length();
        // Draw at least the minimum length, so that a small nudge is still visible.
        nudge = nudge.Normalized() * MathF.Max(CorrectionNudgeMinLength, nudgeLength);

        Vector3 from = center.ToVector3(Constants.ForegroundZ);
        Vector3 to = (center + nudge).ToVector3(Constants.ForegroundZ);
        // Perpendicular to the nudge, so that the line has width.
        Vector3 across = new Vector3(-nudge.Y, nudge.X, 0).Normalized() * CorrectionHalfWidth;
        _correctionMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        // Fade out as the correction ages.
        _correctionMesh.SurfaceSetColor(Colors.Yellow with { A = 1 - age / CorrectionShowTime });
        AddQuad(from - across, to - across, to + across, from + across);
        AddDiamond(from);
        _correctionMesh.SurfaceEnd();
    }

    /// <summary>Adds a diamond of <see cref="PointRadius"/> centred on <paramref name="center"/>.</summary>
    private void AddDiamond(Vector3 center)
    {
        Vector3 right = new(PointRadius, 0, 0);
        Vector3 up = new(0, PointRadius, 0);
        AddQuad(center - right, center - up, center + right, center + up);
    }

    /// <summary>
    /// Adds a quad to the correction mesh as two triangles, a, b, c and a, c, d. Supply the corners in order around a
    /// convex quad, since the split is right only for one.
    /// </summary>
    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        foreach (Vector3 vertex in new[] { a, b, c, a, c, d })
        {
            _correctionMesh.SurfaceAddVertex(vertex);
        }
    }
}
