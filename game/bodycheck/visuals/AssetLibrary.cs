using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.Entities;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// Supplies the visuals for the simulation. Most visuals are scenes under <c>res://assets/</c>, so moving an asset file
/// means changing its path here. Doors and map markers are built in code. Room decorators, which draw rooms' tiles
/// among other things, are read from each environment's scene. Tile meshes and decorators are cached, so each is made
/// once.
/// </summary>
public class AssetLibrary : IAssetLibrary
{
    /// <summary>
    /// The scene for each room environment. Each scene needs a <c>WorldEnvironment</c> child and a <c>Lighting</c>
    /// node, which contains the scene's lights for the environment mixer. A <c>Decorations</c> child is optional, but
    /// when present it must be a <see cref="RoomDecorations"/> with no empty decorator.
    /// </summary>
    private static readonly Dictionary<RoomEnvironment, string> EnvironmentPaths = new()
    {
        [RoomEnvironment.Default] = "res://assets/environments/default.tscn",
        [RoomEnvironment.Testing] = "res://assets/environments/testing.tscn",
        [RoomEnvironment.Outside] = "res://assets/environments/outside.tscn",
        [RoomEnvironment.OutsideToDarkCave] = "res://assets/environments/outside_to_dark_cave.tscn",
        [RoomEnvironment.DarkCave] = "res://assets/environments/dark_cave.tscn",
    };

    /// <summary>The scene for each tile. Each scene contains the mesh that <see cref="GetTileMesh"/> finds.</summary>
    private static readonly Dictionary<TileIndex, string> TilePaths = new()
    {
        [TileIndex.Ground] = "res://assets/tiles/ground.tscn",
        [TileIndex.Grass] = "res://assets/tiles/grass.tscn",
        [TileIndex.Spikes] = "res://assets/tiles/spikes.tscn",
        [TileIndex.Obsidian] = "res://assets/tiles/obsidian.tscn",
    };

    /// <summary>The scene for a robot.</summary>
    private const string RobotPath = "res://assets/entities/robot/robot.tscn";

    /// <summary>
    /// The scene for a block. Entities of <see cref="EntityKind.Block"/> use it, and so does the player's block.
    /// </summary>
    private const string BlockPath = "res://assets/entities/block/block.tscn";

    /// <summary>The scene for a platform. Its width is set in code, by <see cref="InstantiatePlatform"/>.</summary>
    private const string PlatformPath = "res://assets/entities/platform/platform.tscn";

    /// <summary>The scene for a door. Its height is set in code, by <see cref="InstantiateDoor"/>.</summary>
    private const string DoorPath = "res://assets/entities/door/door.tscn";

    /// <summary>The scene for a lampfly.</summary>
    private const string LampflyPath = "res://assets/entities/lampfly/lampfly.tscn";

    /// <summary>The opacity of the player's block, which makes it look ghostly.</summary>
    private const float PlayerBlockAlpha = 0.4f;

    /// <summary>The tile meshes already built, keyed by tile and darkening. Each is built once.</summary>
    private readonly Dictionary<(TileIndex index, float darkening), (Mesh Mesh, Transform3D Transform)> _tiles = [];

    /// <summary>The decorators for each environment, loaded once per environment and reused for every room.</summary>
    private readonly Dictionary<RoomEnvironment, RoomDecorator[]> _decorators = [];

    /// <summary>
    /// Creates the visual for an entity from its config. Returns null for an entity kind with no visual. The caller
    /// owns the returned node.
    /// </summary>
    public Node3D? GetEntityVisual(EntityConfig config) => config.Kind switch
    {
        EntityKind.Robot => InstantiateScene(RobotPath),
        EntityKind.Platform => InstantiatePlatform(2 * BodyTuning.Platform(config.MapSize).HalfSize.X),
        EntityKind.Block => InstantiateScene(BlockPath),
        EntityKind.VerticalDoor => InstantiateDoor(config.MapSize.Y),
        EntityKind.Lampfly => InstantiateScene(LampflyPath),
        EntityKind.PlayerStart or EntityKind.SavePoint or EntityKind.HazardRespawn or EntityKind.Trigger
            or EntityKind.Sequence or EntityKind.Fanout or EntityKind.Once or EntityKind.Dialogue or EntityKind.Script
            => null,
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
    public static Node3D GetEnvironment(RoomEnvironment kind) => InstantiateEnvironment(EnvironmentPaths[kind]);

    /// <summary>
    /// Creates the environment that the map is drawn in, with the same effects switched on as a room's environment. Its
    /// scene has the same parts as one. The caller owns the returned node.
    /// </summary>
    public static Node3D GetMapEnvironment() => InstantiateEnvironment("res://assets/environments/map.tscn");

    /// <summary>Instantiates an environment scene and switches on its effects.</summary>
    private static Node3D InstantiateEnvironment(string path)
    {
        var node = InstantiateScene(path);
        var environment = node.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        environment.SsrEnabled = true;
        environment.SsaoEnabled = true;
        environment.SsilEnabled = true;
        environment.GlowEnabled = true;
        return node;
    }

    /// <summary>
    /// Gets the mesh and transform for a tile, darkened by <paramref name="darkening"/> (0 for none). The transform
    /// places the mesh as its scene does, relative to the scene's root. Callers must not change the mesh, since every
    /// caller with the same tile and darkening gets the same one.
    /// </summary>
    public (Mesh Mesh, Transform3D Transform) GetTileMesh(TileIndex index, float darkening = 0)
    {
        if (!_tiles.TryGetValue((index, darkening), out var tile))
        {
            (Mesh mesh, Transform3D transform) = LoadMesh(TilePaths[index]);
            tile = _tiles[(index, darkening)] = (darkening == 0 ? mesh : DarkenedMesh(mesh, darkening), transform);
        }
        return tile;
    }

    /// <summary>
    /// Creates the visual of a room's front tiles: one multimesh, on <see cref="RenderLayer.InMap"/>. The caller owns
    /// the returned node.
    /// </summary>
    public Node3D GetFrontTilesVisual(TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes, float darkening)
    {
        MultiMeshInstance3D tiles = TileMeshes.BuildTilesMesh(boxes, GetTileMesh(index, darkening));
        tiles.Layers = (uint)RenderLayer.InMap;
        return tiles;
    }

    /// <summary>
    /// Creates the visual of a room's back tiles: one multimesh. The caller owns the returned node.
    /// </summary>
    public Node3D GetBackTilesVisual(TileIndex index, IReadOnlyList<(Aabb Box, float Rot)> boxes, float darkening) =>
        TileMeshes.BuildTilesMesh(boxes, GetTileMesh(index, darkening));

    /// <summary>
    /// Creates the visual of a room: a node at the room's origin, with a child for each of its environment's decorators
    /// that adds something. A room's tiles are drawn by its environment's <see cref="Tiles"/> decorator. The caller owns
    /// the returned node.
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
    private static RoomDecorator[] LoadDecorators(RoomEnvironment kind)
    {
        string path = EnvironmentPaths[kind];
        Node3D scene = InstantiateScene(path);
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
    /// Creates the visual for a vertical door of a given height. The height should be at least 2 to leave room for
    /// the face. The sounds for its open and close cues are placeholders.
    /// </summary>
    private static Node3D InstantiateDoor(float height)
    {
        var model = InstantiateScene(DoorPath);
        var bottom = model.GetNode<MeshInstance3D>("Model/Bottom");
        var middle = model.GetNode<Node3D>("Model/Middle");
        var top = model.GetNode<MeshInstance3D>("Model/Top");
        float middleHeight = MathF.Max(0, height - 1);
        bottom.Position = bottom.Position with { Y = -0.5f - middleHeight / 2 };
        top.Position = top.Position with { Y = 0.5f + middleHeight / 2 };
        middle.Scale = middle.Scale with { Y = middleHeight };
        // CueSounds finds each sound by its name, so the sounds are named by their cues.
        var sounds = new CueSounds();
        sounds.AddChild(CueSound(EntityCue.DoorOpened, "res://assets/entities/door/sounds/door_open.wav"));
        sounds.AddChild(CueSound(EntityCue.DoorClosed, "res://assets/entities/door/sounds/door_close.wav"));
        model.AddChild(sounds);
        return model;
    }

    /// <summary>
    /// Creates a positional sound player for a cue. Its name is the cue's name, since <see cref="CueSounds"/> finds it
    /// by that name. The <c>Sfx</c> bus must exist in the audio bus layout.
    /// </summary>
    private static AudioStreamPlayer3D CueSound(EntityCue cue, string path) => new()
    {
        Name = cue.ToString(),
        Stream = GD.Load<AudioStream>(path),
        Bus = "Sfx",
    };

    /// <summary>Instantiates the scene at <paramref name="path"/>, whose root must be a <see cref="Node3D"/>.</summary>
    private static Node3D InstantiateScene(string path)
    {
        var scene = GD.Load<PackedScene>(path);
        return scene.Instantiate<Node3D>();
    }

    /// <summary>
    /// Creates a platform visual of the given width, in tiles. The scene's <c>Model/CapLeft</c> and
    /// <c>Model/CapRight</c> meshes have their origins at their outer ends, and <c>Model/Center</c> is one tile wide.
    /// The caps are moved to the two ends, and the centre is scaled to the width left between them.
    /// </summary>
    private static Node3D InstantiatePlatform(float width)
    {
        Node3D model = InstantiateScene(PlatformPath);
        var capLeft = model.GetNode<MeshInstance3D>("Model/CapLeft");
        var capRight = model.GetNode<MeshInstance3D>("Model/CapRight");
        var center = model.GetNode<MeshInstance3D>("Model/Center");
        capLeft.Position = capLeft.Position with { X = -width / 2 };
        capRight.Position = capRight.Position with { X = width / 2 };
        // The centre is scaled to the width left after the caps, so the caps keep their own size.
        float capsWidth = capLeft.GetAabb().Size.X + capRight.GetAabb().Size.X;
        center.Scale = center.Scale with { X = width - capsWidth };
        return model;
    }

    /// <summary>
    /// Loads the first mesh in a scene, with its transform relative to the scene's root, then frees the scene. The
    /// root's own transform isn't included. Throws when the scene has no <see cref="MeshInstance3D"/>.
    /// </summary>
    private static (Mesh Mesh, Transform3D Transform) LoadMesh(string path)
    {
        Node3D root = InstantiateScene(path);
        try
        {
            var (instance, transform) = FindMesh(root, Transform3D.Identity)
                ?? throw new ArgumentException($"The scene {path} has no MeshInstance3D.", nameof(path));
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
    /// Returns a copy of <paramref name="mesh"/> with the albedo colour of each <see cref="BaseMaterial3D"/> surface
    /// darkened by <paramref name="factor"/>.
    /// </summary>
    private static Mesh DarkenedMesh(Mesh mesh, float factor) =>
        WithMaterials(mesh, material => material.AlbedoColor = material.AlbedoColor.Darkened(factor));

    /// <summary>
    /// Makes the meshes under <paramref name="node"/> see-through, replacing each with a copy. Meshes that other
    /// instances of the same scene share, such as those of block entities, are left unchanged.
    /// </summary>
    private static void MakeGhostly(Node node)
    {
        if (node is MeshInstance3D meshInstance)
        {
            meshInstance.Mesh = WithMaterials(meshInstance.Mesh, material =>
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
    /// Returns a copy of <paramref name="mesh"/> whose <see cref="BaseMaterial3D"/> surfaces are changed by
    /// <paramref name="change"/>. The copy and its materials are new, so the original isn't changed. Other surfaces are
    /// copied as they are.
    /// </summary>
    private static Mesh WithMaterials(Mesh mesh, Action<BaseMaterial3D> change)
    {
        var copy = (Mesh)mesh.Duplicate();
        for (int i = 0; i < copy.GetSurfaceCount(); i++)
        {
            if (copy.SurfaceGetMaterial(i) is BaseMaterial3D material)
            {
                var changed = (BaseMaterial3D)material.Duplicate();
                change(changed);
                copy.SurfaceSetMaterial(i, changed);
            }
        }
        return copy;
    }
}
