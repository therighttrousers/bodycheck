using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// Supplies the visuals for the simulation. Most visuals are scenes under <c>res://assets/</c>. The scenes of tiles,
/// environments and background props are in the tables <see cref="TileScenes"/>, <see cref="EnvironmentScenes"/> and
/// <see cref="BackgroundPropScenes"/>. Moving another asset file means changing its path here. Map markers are built in
/// code. Room decorators, which draw rooms' tiles among other things, are read from each environment's scene. Tile
/// meshes and decorators are cached, so each is made once.
/// </summary>
public class AssetLibrary : IAssetLibrary
{
    // The tables are loaded when they are first needed, not when the library is created: a top-level scene creates its
    // library before it runs the finalizers of the scene it replaces, which could race the loading.

    /// <summary>The table of environments' scenes.</summary>
    private EnvironmentScenes EnvironmentTable => field ??= GD.Load<EnvironmentScenes>(EnvironmentScenes.Path);

    /// <summary>The table of tiles' scenes.</summary>
    private TileScenes TileTable => field ??= GD.Load<TileScenes>(TileScenes.Path);

    /// <summary>The table of background props' scenes.</summary>
    private BackgroundPropScenes BackgroundPropTable =>
        field ??= GD.Load<BackgroundPropScenes>(BackgroundPropScenes.Path);

    /// <summary>The scene for a robot.</summary>
    private const string RobotPath = "res://assets/entities/robot/robot.tscn";

    /// <summary>
    /// The scene for a block. Entities of <see cref="BodyKind.Block"/> use it, and so does the player's block.
    /// </summary>
    private const string BlockPath = "res://assets/entities/block/block.tscn";

    /// <summary>The scene for a platform. Its size is set in code, by <see cref="InstantiatePlatform"/>.</summary>
    private const string PlatformPath = "res://assets/entities/platform/platform.tscn";

    /// <summary>The scene for a door. Its size is set in code, by <see cref="InstantiateDoor"/>.</summary>
    private const string DoorPath = "res://assets/entities/door/door.tscn";

    /// <summary>The scene for a lampfly.</summary>
    private const string LampflyPath = "res://assets/entities/lampfly/lampfly.tscn";

    /// <summary>The scene for a power cell.</summary>
    private const string PowerCellPath = "res://assets/entities/power_cell/power_cell.tscn";

    /// <summary>The opacity of the player's block, which makes it look ghostly.</summary>
    private const float PlayerBlockAlpha = 0.4f;

    /// <summary>
    /// The tile meshes already built, keyed by their materials and tile kind. Each is built once.
    /// </summary>
    private readonly Dictionary<(TileMaterials, TileIndex), (Mesh Mesh, Transform3D Transform)> _tiles = [];

    /// <summary>
    /// The copies already made of the meshes of plants, keyed by their materials and the mesh that was copied.
    /// </summary>
    private readonly Dictionary<(TileMaterials, Mesh), Mesh> _plants = [];

    /// <summary>
    /// The materials of every front tile that this library makes, and of the plants on them, which can be darkened and
    /// cut away.
    /// </summary>
    public SeeThroughMaterials FrontTileMaterials { get; } = new();

    /// <summary>
    /// The materials of every back tile that this library makes, and of the plants on them, which can be darkened.
    /// </summary>
    public TileMaterials BackTileMaterials { get; } = new();

    /// <summary>The materials of every back wall that this library makes, which can be darkened.</summary>
    public TileMaterials BackWallMaterials { get; } = new();

    /// <summary>The decorators for each environment, loaded once per environment and reused for every room.</summary>
    private readonly Dictionary<RoomEnvironment, RoomDecorator[]> _decorators = [];

    /// <summary>
    /// Creates the visual for an entity from its config. Returns null for an entity kind with no visual. The caller
    /// owns the returned node.
    /// </summary>
    public Node3D? GetEntityVisual(BodyConfig config) => config.Kind switch
    {
        BodyKind.Robot => InstantiateScene(RobotPath),
        BodyKind.Platform => InstantiatePlatform(config.MapSize),
        BodyKind.Block => InstantiateScene(BlockPath),
        BodyKind.VerticalDoor => InstantiateDoor(config.MapSize),
        BodyKind.Lampfly => InstantiateScene(LampflyPath),
        BodyKind.BackgroundProp => InstantiateBackgroundProp((BodyConfig.BackgroundProp)config),
        BodyKind.PowerCell => InstantiateScene(PowerCellPath),
    };

    /// <summary>Creates the player's visual. The caller owns the returned node.</summary>
    public Node3D? GetPlayerVisual() => InstantiateScene("res://assets/entities/player/player.tscn");

    /// <summary>
    /// Creates the visual for the player's block: a block model, drawn ghostly. The model keeps its own size, so
    /// <paramref name="halfSize"/> doesn't change it. The caller owns the returned node.
    /// </summary>
    public Node3D GetPlayerBlockVisual(Vector2 halfSize)
    {
        Node3D model = InstantiateScene(BlockPath);
        MakeGhostly(model);
        return model;
    }

    /// <summary>
    /// Creates the room environment of the given kind, with screen-space indirect lighting, ambient occlusion,
    /// reflections and glow switched on. The caller owns the returned node.
    /// </summary>
    public Node3D GetEnvironment(RoomEnvironment kind) => InstantiateEnvironment(EnvironmentTable.Scenes[kind]);

    /// <summary>
    /// Creates the environment that the map is drawn in, with the same effects switched on as a room's environment. Its
    /// scene has the same parts as one. The caller owns the returned node.
    /// </summary>
    public Node3D GetMapEnvironment() =>
        InstantiateEnvironment(GD.Load<PackedScene>("res://assets/environments/map.tscn"));

    /// <summary>Instantiates an environment scene and switches on its effects.</summary>
    private static Node3D InstantiateEnvironment(PackedScene scene)
    {
        var node = scene.Instantiate<Node3D>();
        var environment = node.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        environment.SsrEnabled = true;
        environment.SsaoEnabled = true;
        environment.SsilEnabled = true;
        environment.GlowEnabled = true;
        return node;
    }

    /// <summary>
    /// Creates the visual of a room's front tiles: one multimesh, on <see cref="RenderLayer.FrontTiles"/>, with the
    /// materials of <see cref="FrontTileMaterials"/>. The caller owns the returned node.
    /// </summary>
    public Node3D GetFrontTilesVisual(TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes)
    {
        MultiMeshInstance3D tiles = BuildTiles(index, boxes, FrontTileMaterials);
        tiles.Layers = (uint)RenderLayer.FrontTiles;
        return tiles;
    }

    /// <summary>
    /// Creates the visual of a room's back tiles: one multimesh, with the materials of <see cref="BackTileMaterials"/>.
    /// The caller owns the returned node.
    /// </summary>
    public Node3D GetBackTilesVisual(TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes) =>
        BuildTiles(index, boxes, BackTileMaterials);

    /// <summary>
    /// Creates the visual of a room's back wall, drawn as tiles: one multimesh, with the materials of
    /// <see cref="BackWallMaterials"/>. The caller owns the returned node.
    /// </summary>
    public Node3D GetBackWallVisual(TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes) =>
        BuildTiles(index, boxes, BackWallMaterials);

    /// <summary>
    /// Builds one multimesh with a tile in each of <paramref name="boxes"/>, with <paramref name="materials"/>. Each
    /// box's rotation, in radians, turns its tile about the z axis.
    /// </summary>
    private MultiMeshInstance3D BuildTiles(
        TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes, TileMaterials materials)
    {
        if (!_tiles.TryGetValue((materials, index), out var tile))
        {
            (Mesh mesh, Transform3D transform) = LoadMesh(TileTable.Scenes[index]);
            tile = _tiles[(materials, index)] = (materials.Copy(mesh), transform);
        }

        return BuildInstances(tile.Mesh, [.. boxes.Select(item =>
        {
            var (box, rot) = item;
            // Scale before rotating, so each box's size applies along the tile's own axes.
            var transform =
                new Transform3D(Basis.Identity, box.GetCenter())
                    .RotatedLocal(Vector3.Back, rot)
                    .ScaledLocal(box.Size);
            // The tile's transform applies first, so the box's transform places and scales the whole tile.
            return transform * tile.Transform;
        })]);
    }

    /// <summary>
    /// Creates the visual of plants that grow on a room's front tiles, such as blades of grass: one multimesh, which
    /// draws <paramref name="plant"/> with each of <paramref name="transforms"/>. The plants are darkened and cut away
    /// with the front tiles, so their materials must be ones that <see cref="SeeThroughMaterials"/> supports. They cast
    /// no shadows, and the map doesn't draw them. The caller owns the returned node.
    /// </summary>
    public Node3D GetFrontPlantsVisual(Mesh plant, IReadOnlyList<Transform3D> transforms) =>
        BuildPlants(plant, transforms, FrontTileMaterials);

    /// <summary>
    /// Creates the visual of plants that grow on a room's back tiles, as <see cref="GetFrontPlantsVisual"/> does for
    /// front tiles. The plants are darkened with the back tiles. The caller owns the returned node.
    /// </summary>
    public Node3D GetBackPlantsVisual(Mesh plant, IReadOnlyList<Transform3D> transforms) =>
        BuildPlants(plant, transforms, BackTileMaterials);

    /// <summary>Builds one multimesh of plants, with <paramref name="materials"/>.</summary>
    private MultiMeshInstance3D BuildPlants(Mesh plant, IReadOnlyList<Transform3D> transforms, TileMaterials materials)
    {
        if (!_plants.TryGetValue((materials, plant), out Mesh? mesh))
        {
            mesh = _plants[(materials, plant)] = materials.Copy(plant);
        }
        MultiMeshInstance3D plants = BuildInstances(mesh, transforms);
        // The shadows of front plants would fall on a player in the background, as those of front tiles would.
        plants.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        // The wind can move a plant out of the box that the engine computes from the transforms.
        plants.ExtraCullMargin = 1;
        return plants;
    }

    /// <summary>Builds one multimesh that draws <paramref name="mesh"/> with each transform.</summary>
    private static MultiMeshInstance3D BuildInstances(Mesh mesh, IReadOnlyList<Transform3D> transforms)
    {
        var multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            InstanceCount = transforms.Count,
            Mesh = mesh,
        };
        foreach (var (i, transform) in transforms.Index())
        {
            multimesh.SetInstanceTransform(i, transform);
        }
        return new MultiMeshInstance3D() { Multimesh = multimesh };
    }

    /// <summary>
    /// Creates the visual of a room: a node at the room's origin, with a child for each of its environment's decorators
    /// that adds something. A room's tiles are drawn by its environment's <see cref="Tiles"/> decorator. The caller
    /// owns the returned node.
    /// </summary>
    public Node3D GetRoomVisual(Room room)
    {
        if (!_decorators.TryGetValue(room.Environment, out var decorators))
        {
            decorators = _decorators[room.Environment] = LoadDecorators(room.Environment);
        }
        Node3D roomVisual = new()
        {
            Name = $"Room_{room.Origin.X}_{room.Origin.Y}",
            Position = new Vector3(room.Origin.X, room.Origin.Y, 0)
        };
        foreach (var decorator in decorators)
        {
            if (decorator.Decorate(room, this) is { } node)
            {
                roomVisual.AddChild(node);
            }
        }
        return roomVisual;
    }

    /// <summary>
    /// Loads the decorators of an environment from its <c>Decorations</c> child. Returns an empty array when there is
    /// no such child. Throws when the child is not a <see cref="RoomDecorations"/>, or has an empty decorator.
    /// </summary>
    private RoomDecorator[] LoadDecorators(RoomEnvironment kind)
    {
        PackedScene packed = EnvironmentTable.Scenes[kind];
        string path = packed.ResourcePath;
        Node3D scene = packed.Instantiate<Node3D>();
        try
        {
            return scene.GetNodeOrNull("Decorations") switch
            {
                null => [],
                RoomDecorations { Decorators: var decorators } when decorators.All(d => d != null) => [.. decorators],
                RoomDecorations => throw new InvalidOperationException($"{path}: Decorations has an empty decorator."),
                _ => throw new InvalidOperationException($"{path}: Decorations isn't a {nameof(RoomDecorations)}."),
            };
        }
        finally
        {
            // Each decorator is a Resource, which is reference counted and not owned by the scene's nodes, so it stays
            // valid after the scene is freed.
            scene.Free();
        }
    }

    /// <summary>
    /// Creates a map marker: a see-through box, on <see cref="RenderLayer.InMap"/>. The caller owns the returned node.
    /// </summary>
    public Node3D GetMapMarkerVisual(Vector2 size, Color color)
    {
        MeshInstance3D marker = Box(size, color, alpha: 0.5f);
        marker.Layers = (uint)RenderLayer.InMap;
        return marker;
    }

    /// <summary>
    /// Creates a plain box, <paramref name="size"/> tiles in the plane and 1 tile deep, centred on its origin. An alpha
    /// below 1 makes it see-through.
    /// </summary>
    private static MeshInstance3D Box(Vector2 size, Color color, float alpha)
    {
        return new MeshInstance3D
        {
            Mesh = new BoxMesh
            {
                Size = new Vector3(size.X, size.Y, 1),
                Material = new StandardMaterial3D
                {
                    AlbedoColor = new Color(color.R, color.G, color.B, alpha),
                    Transparency = alpha < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                },
            },
        };
    }

    /// <summary>
    /// Creates the visual for a vertical door of a given <paramref name="size"/>, which should be at least twice as
    /// high as it is wide.
    /// </summary>
    private static Node3D InstantiateDoor(Vector2 size)
    {
        var root = InstantiateScene(DoorPath);
        var modelSize = new Vector2(1, 2);
        StretchVerticalThreeSliceScene(root.GetNode<Node3D>("Model"), modelSize, size);
        // The face keeps its aspect ratio, as the caps do.
        float faceScale = size.X / modelSize.X;
        root.GetNode<Node3D>("FaceDisplay").Scale *= new Vector3(faceScale, faceScale, 1);
        return root;
    }

    /// <summary>
    /// Creates the visual for a background prop: its model's scene, stretched to the size of the prop's box if its
    /// entry in the table says to. A model that isn't in the table gets a plain box, of the prop's size and map colour.
    /// </summary>
    private Node3D InstantiateBackgroundProp(BodyConfig.BackgroundProp config)
    {
        if (!BackgroundPropTable.Scenes.TryGetValue(config.Model, out BackgroundPropEntry? entry))
        {
            return Box(config.MapSize, config.MapColor, alpha: 1);
        }

        var root = entry.Scene.Instantiate<Node3D>();
        Action<Node3D, Vector2, Vector2>? stretch = entry.StretchMethod switch
        {
            StretchMethod.None => null,
            StretchMethod.Scale => ScaleScene,
            StretchMethod.VerticalThreeSlice => StretchVerticalThreeSliceScene,
        };
        stretch?.Invoke(root.GetNode<Node3D>(entry.NodePath), entry.ModelSize, config.MapSize);
        return root;
    }

    /// <summary>
    /// Scales a scene about its origin, from <paramref name="oldSize"/> to <paramref name="newSize"/>. Nothing changes
    /// along Z.
    /// </summary>
    private static void ScaleScene(Node3D scene, Vector2 oldSize, Vector2 newSize)
    {
        var scale = newSize / oldSize;
        scene.Scale *= new Vector3(scale.X, scale.Y, 1);
    }

    /// <summary>
    /// Stretches a scene made of three slices, one above another, from <paramref name="oldSize"/> to
    /// <paramref name="newSize"/>. The slices are the scene's children <c>Bottom</c>, <c>Middle</c> and <c>Top</c>. The
    /// top and bottom slices are scaled to the new width, and the middle slice is stretched between them. See
    /// <see cref="StretchThreeSliceScene"/> for what the slices must be like.
    /// </summary>
    private static void StretchVerticalThreeSliceScene(Node3D scene, Vector2 oldSize, Vector2 newSize) =>
        StretchThreeSliceScene(scene, ("Bottom", "Middle", "Top"), Vector2.Axis.Y, oldSize, newSize);

    /// <summary>
    /// Stretches a scene made of three slices, side by side, from <paramref name="oldSize"/> to
    /// <paramref name="newSize"/>. The slices are the scene's children <c>Left</c>, <c>Center</c> and <c>Right</c>. The
    /// left and right slices are scaled to the new height, and the center slice is stretched between them. See
    /// <see cref="StretchThreeSliceScene"/> for what the slices must be like.
    /// </summary>
    private static void StretchHorizontalThreeSliceScene(Node3D scene, Vector2 oldSize, Vector2 newSize) =>
        StretchThreeSliceScene(scene, ("Left", "Center", "Right"), Vector2.Axis.X, oldSize, newSize);

    /// <summary>
    /// Stretches a scene made of three slices in a row along <paramref name="axis"/>, from <paramref name="oldSize"/>
    /// to <paramref name="newSize"/>. The two end slices, the caps, are scaled to the new size across the axis and keep
    /// their aspect ratio. The middle slice is scaled to the new size across the axis, and to the length left between
    /// the caps. Nothing changes along Z. If the new length leaves no room for the middle slice, it is hidden, and the
    /// caps meet or overlap.
    /// </summary>
    /// <param name="scene">
    /// The parent of the slices. Each slice may have any transform and any children. The middle slice needs a mesh, and
    /// its meshes should reach from one cap to the other.
    /// </param>
    /// <param name="slices">The names of the slices, in order of increasing position along the axis.</param>
    /// <param name="axis">The axis that the slices are arranged along.</param>
    /// <param name="oldSize">
    /// The size of the box that the slices fill together. The box is centred on the scene's origin. Parts that stick
    /// out of it, such as a lamp's shades, stick out in proportion afterward.
    /// </param>
    /// <param name="newSize">The size of the box to fill, which is centred on the scene's origin too.</param>
    private static void StretchThreeSliceScene(
        Node3D scene, (string Low, string Mid, string High) slices, Vector2.Axis axis, Vector2 oldSize, Vector2 newSize)
    {
        var low = scene.GetNode<Node3D>(slices.Low);
        var mid = scene.GetNode<Node3D>(slices.Mid);
        var high = scene.GetNode<Node3D>(slices.High);

        // The indices of the vector components along and across the axis.
        int along = (int)axis;
        int across = 1 - along;

        // Scaling the caps about the scene's origin moves the box's two ends to scale * oldSize[along] / 2 from it.
        // Shifting the caps outward by capShift moves the ends to newSize[along] / 2.
        float scale = newSize[across] / oldSize[across];
        float capShift = (newSize[along] - scale * oldSize[along]) / 2;

        // Each end of the middle slice moves as the cap that it meets does, so they still meet.
        (float oldMidLow, float oldMidHigh) = Extent(mid, scene, axis);
        float newMidLow = scale * oldMidLow - capShift;
        float newMidHigh = scale * oldMidHigh + capShift;
        float midScale = (newMidHigh - newMidLow) / (oldMidHigh - oldMidLow);

        ScaleThenShift(low, scale, -capShift);
        ScaleThenShift(high, scale, capShift);
        if (midScale > 0)
        {
            ScaleThenShift(mid, midScale, newMidLow - midScale * oldMidLow);
        }
        else
        {
            mid.Visible = false;
        }

        // Each slice is transformed in the scene's coordinates, not its own, so where its origin is doesn't matter.
        void ScaleThenShift(Node3D slice, float scaleAlong, float shiftAlong)
        {
            var scales = new Vector3(scale, scale, 1) { [along] = scaleAlong };
            var shift = new Vector3 { [along] = shiftAlong };
            slice.Transform = new Transform3D(Basis.FromScale(scales), shift) * slice.Transform;
        }
    }

    /// <summary>
    /// Returns the lowest and highest positions along <paramref name="axis"/> of the meshes in <paramref name="node"/>
    /// and its descendants, in the coordinates of <paramref name="ancestor"/>. Neither node needs to be in the scene
    /// tree. Throws if there are no meshes.
    /// </summary>
    private static (float Low, float High) Extent(Node3D node, Node3D ancestor, Vector2.Axis axis)
    {
        int along = (int)axis;
        Aabb[] boxes = [.. node.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Prepend(node)
            .OfType<MeshInstance3D>()
            .Select(mesh => TransformTo(ancestor, mesh) * mesh.GetAabb())];
        return (boxes.Min(box => box.Position[along]), boxes.Max(box => box.End[along]));

        static Transform3D TransformTo(Node3D ancestor, Node3D node)
        {
            Transform3D transform = node.Transform;
            for (var parent = node.GetParent<Node3D>(); parent != ancestor; parent = parent.GetParent<Node3D>())
            {
                transform = parent.Transform * transform;
            }
            return transform;
        }
    }

    /// <summary>Instantiates the scene at <paramref name="path"/>, whose root must be a <see cref="Node3D"/>.</summary>
    private static Node3D InstantiateScene(string path)
    {
        var scene = GD.Load<PackedScene>(path);
        return scene.Instantiate<Node3D>();
    }

    /// <summary>
    /// Creates the visual for a platform of a given <paramref name="size"/>, which should be at least as wide as it is
    /// high. Pass the size of its box in the map, which is a little larger than its body.
    /// </summary>
    private static Node3D InstantiatePlatform(Vector2 size)
    {
        Node3D root = InstantiateScene(PlatformPath);
        var modelSize = new Vector2(2, 1);
        StretchHorizontalThreeSliceScene(root.GetNode<Node3D>("Model"), modelSize, size);
        return root;
    }

    /// <summary>
    /// Loads the first mesh in a scene, with its transform relative to the scene's root, then frees the scene. The
    /// root's own transform isn't included. Throws when the scene has no <see cref="MeshInstance3D"/>.
    /// </summary>
    private static (Mesh Mesh, Transform3D Transform) LoadMesh(PackedScene scene)
    {
        Node3D root = scene.Instantiate<Node3D>();
        try
        {
            var (instance, transform) = FindMesh(root, Transform3D.Identity)
                ?? throw new ArgumentException($"The scene {scene.ResourcePath} has no MeshInstance3D.", nameof(scene));
            // Bake in the material overrides from GeometryInstance3D and MeshInstance3D if they're set.
            var mesh = (Mesh)instance.Mesh.Duplicate();
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                mesh.SurfaceSetMaterial(i,
                    instance.MaterialOverride ??
                    instance.GetSurfaceOverrideMaterial(i) ??
                    mesh.SurfaceGetMaterial(i));
            }
            return (mesh, transform);
        }
        finally
        {
            // The mesh is a resource, so it stays valid after the scene that contains it is freed.
            root.Free();
        }
    }

    /// <summary>
    /// Finds the first mesh under <paramref name="node"/>, depth first, and returns it with <paramref name="accum"/>
    /// followed by the transform from <paramref name="node"/> to that mesh. The transform of <paramref name="node"/>
    /// itself isn't applied, so pass the identity transform for the root. Returns null when there is no mesh. If
    /// <paramref name="node"/> is itself a <see cref="MeshInstance3D"/>, returns <paramref name="accum"/> unchanged.
    /// </summary>
    private static (MeshInstance3D MeshInstance, Transform3D Transform)? FindMesh(Node3D node, Transform3D accum)
    {
        if (node is MeshInstance3D meshInstance)
        {
            return (meshInstance, accum);
        }
        foreach (Node child in node.GetChildren())
        {
            if (child is Node3D child3D)
            {
                var found = FindMesh(child3D, accum * child3D.Transform);
                if (found != null)
                {
                    return found;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Makes the meshes under <paramref name="node"/> see-through, replacing each with a copy. Meshes that other
    /// instances of the same scene share, such as those of block entities, are left unchanged.
    /// </summary>
    private static void MakeGhostly(Node node)
    {
        if (node is MeshInstance3D meshInstance)
        {
            meshInstance.Mesh = WithMaterials<BaseMaterial3D>(meshInstance.Mesh, material =>
            {
                material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                material.AlbedoColor = material.AlbedoColor with { A = PlayerBlockAlpha };
            });
        }
        foreach (Node child in node.GetChildren())
        {
            MakeGhostly(child);
        }
    }

    /// <summary>
    /// Returns a copy of <paramref name="mesh"/> whose materials of type <typeparamref name="T"/> are changed by
    /// <paramref name="change"/>. The copy and those materials are new, so the original isn't changed. Other surfaces
    /// are copied as they are.
    /// </summary>
    internal static Mesh WithMaterials<T>(Mesh mesh, Action<T> change) where T : Material
    {
        var copy = (Mesh)mesh.Duplicate();
        for (int i = 0; i < copy.GetSurfaceCount(); i++)
        {
            if (copy.SurfaceGetMaterial(i) is T material)
            {
                var changed = (T)material.Duplicate();
                change(changed);
                copy.SurfaceSetMaterial(i, changed);
            }
        }
        return copy;
    }
}
