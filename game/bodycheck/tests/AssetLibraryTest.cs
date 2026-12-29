using System.Linq;

using BodyCheck.Core.WorldData;
using BodyCheck.Visuals;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests the visuals that are stretched to the size of an entity's box.</summary>
[TestSuite]
[RequireGodotRuntime]
public class AssetLibraryTest
{
    private const float Tolerance = 0.001f;

    /// <summary>
    /// Releases what the test's library loaded, so that a finalizer can't release it while the next test's library loads
    /// it again.
    /// </summary>
    [AfterTest]
    public void TearDown() => Finalizers.RunPending();

    private static BodyConfig.VerticalDoor Door(Vector2I size) => new()
    {
        Placement = new() { Id = "door", MapOrigin = Vector2I.Zero, MapSize = size },
        OpenStop = new Vector2I(0, size.Y),
        CloseStop = new Vector2I(0, -1),
        ProximityTurnsOn = true,
    };

    private static BodyConfig.Platform Platform(int width) => new()
    {
        Placement = new() { Id = "platform", MapOrigin = Vector2I.Zero, MapSize = new Vector2I(width, 1) },
        RangeA = Vector2I.Zero,
        RangeB = Vector2I.Zero,
    };

    private static BodyConfig.BackgroundProp WideLamp(Vector2I size) => new()
    {
        Placement = new() { Id = "lamp", MapOrigin = Vector2I.Zero, MapSize = size },
        Model = BackgroundPropModel.WideLamp,
        ProximityTurnsOn = true,
    };

    /// <summary>The box, in the scene's coordinates, around the meshes of a node and its descendants.</summary>
    private static Aabb BoundsOf(Node3D root, string path)
    {
        var node = root.GetNode<Node3D>(path);
        return node.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Prepend(node)
            .OfType<MeshInstance3D>()
            .Select(mesh => root.GlobalTransform.AffineInverse() * mesh.GlobalTransform * mesh.GetAabb())
            .Aggregate((a, b) => a.Merge(b));
    }

    /// <summary>
    /// The slices fill the height of the box and meet each other, and the caps' heights are scaled as the width is.
    /// </summary>
    [TestCase(1, 2)]
    [TestCase(1, 3)]
    [TestCase(3, 13)]
    public void A_door_fills_its_box(int width, int height) =>
        AssertFills(Door(new Vector2I(width, height)), "Model", new Vector2(width, height), capHeights: (0.5f, 0.5f), scale: width);

    /// <summary>As for a door, but the lamp's caps differ in height.</summary>
    [TestCase(2, 2)]
    [TestCase(1, 7)]
    [TestCase(2, 20)]
    [TestCase(5, 10)]
    public void A_wide_lamp_fills_its_box(int width, int height) =>
        AssertFills(
            WideLamp(new Vector2I(width, height)),
            "Model",
            new Vector2(width, height),
            capHeights: (0.5f, 0.875f),
            scale: width / 2f);

    /// <summary>
    /// The slices fill the width of the box and meet each other, and the caps keep their widths, since a platform is
    /// always one tile high.
    /// </summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(8)]
    public void A_platform_fills_its_box(int width)
    {
        Node3D visual = new AssetLibrary().GetEntityVisual(Platform(width))!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(visual);
        try
        {
            Aabb left = BoundsOf(visual, "Model/Left");
            Aabb center = BoundsOf(visual, "Model/Center");
            Aabb right = BoundsOf(visual, "Model/Right");

            AssertFloat(left.Size.Y).IsEqualApprox(1, Tolerance);
            AssertFloat(left.Position.X).IsEqualApprox(-width / 2f, Tolerance);
            AssertFloat(left.End.X).IsEqualApprox(-width / 2f + 0.5f, Tolerance);
            AssertFloat(center.Position.X).IsEqualApprox(left.End.X, Tolerance);
            AssertFloat(center.End.X).IsEqualApprox(right.Position.X, Tolerance);
            AssertFloat(right.End.X).IsEqualApprox(width / 2f, Tolerance);
        }
        finally
        {
            visual.Free();
        }
    }

    private static void AssertFills(
        BodyConfig config, string model, Vector2 size, (float Bottom, float Top) capHeights, float scale)
    {
        Node3D visual = new AssetLibrary().GetEntityVisual(config)!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(visual);
        try
        {
            Aabb bottom = BoundsOf(visual, $"{model}/Bottom");
            Aabb middle = BoundsOf(visual, $"{model}/Middle");
            Aabb top = BoundsOf(visual, $"{model}/Top");

            AssertFloat(bottom.Position.Y).IsEqualApprox(-size.Y / 2, Tolerance);
            AssertFloat(bottom.End.Y).IsEqualApprox(-size.Y / 2 + scale * capHeights.Bottom, Tolerance);
            AssertFloat(middle.Position.Y).IsEqualApprox(bottom.End.Y, Tolerance);
            // The top slice's own lower edge isn't compared, because the lamp's shades hang below where it meets the middle.
            AssertFloat(middle.End.Y).IsEqualApprox(size.Y / 2 - scale * capHeights.Top, Tolerance);
            AssertFloat(top.End.Y).IsEqualApprox(size.Y / 2, scale * Tolerance);
        }
        finally
        {
            visual.Free();
        }
    }
}
