using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Maths;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// A decorator that grows blades of grass on top of a room's <see cref="TileIndex.Grass"/> tiles, in both strips. A
/// tile grows grass if the tile above it in its strip is empty. The room's top row grows none, because what is above it
/// is in another room.
/// </summary>
/// <remarks>
/// It grows blades on the tiles that <see cref="Tiles"/> draws, so list it with a <see cref="Tiles"/>.
/// </remarks>
[GlobalClass]
public partial class GrassBlades : RoomDecorator
{
    /// <summary>
    /// How far the roots are below the top of the tile, in tiles, so that no gap shows under a blade.
    /// </summary>
    private const float RootDepth = 0.03f;

    /// <summary>
    /// The mesh of one blade, with its material. It must be one tile wide and one tall, with its root at the origin,
    /// and face along z. The material is what makes the blades wave. If it is a <see cref="ShaderMaterial"/>, its
    /// shader needs the uniforms that <see cref="TileMaterials"/> and <see cref="SeeThroughMaterials"/> set.
    /// </summary>
    [Export] public Mesh Blade { get; set; } = null!;

    /// <summary>The number of blades on each square tile of ground.</summary>
    [Export(PropertyHint.Range, "0,200")] public int Density { get; set; } = 32;

    /// <summary>The mean height of a blade, in tiles.</summary>
    [Export(PropertyHint.Range, "0,2")] public float Height { get; set; } = 0.5f;

    /// <summary>How much taller or shorter than <see cref="Height"/> a blade can be, as a fraction of it.</summary>
    [Export(PropertyHint.Range, "0,1")] public float HeightVariation { get; set; } = 0.3f;

    /// <summary>The width of a blade at its root, in tiles. A pixel is 1/16 of a tile.</summary>
    [Export(PropertyHint.Range, "0,0.5")] public float Width { get; set; } = 0.14f;

    /// <summary>
    /// How far a blade can be turned away from the camera, in degrees. At 90, some blades are seen edge on.
    /// </summary>
    [Export(PropertyHint.Range, "0,90")] public float Turn { get; set; } = 50;

    /// <summary>
    /// Grows the grass of a room. Returns a node named <c>GrassBlades</c>, with a child for each strip that has grass,
    /// or null if neither has any.
    /// </summary>
    public override Node3D? Decorate(Room room, AssetLibrary assets)
    {
        List<Transform3D> front = Grow(room, Strip.Foreground, "front_grass");
        List<Transform3D> back = Grow(room, Strip.Background, "back_grass");
        if (front.Count == 0 && back.Count == 0)
        {
            return null;
        }

        Node3D node = new() { Name = "GrassBlades" };
        if (front.Count > 0)
        {
            node.AddChild(assets.GetFrontPlantsVisual(Blade, front));
        }
        if (back.Count > 0)
        {
            node.AddChild(assets.GetBackPlantsVisual(Blade, back));
        }
        return node;
    }

    /// <summary>Returns the transform of each blade in one strip of a room.</summary>
    private List<Transform3D> Grow(Room room, Strip strip, string salt)
    {
        var blades = new List<Transform3D>();
        foreach (Vector2I coord in Tiles.Coords(room, strip, TileIndex.Grass))
        {
            if (coord.Y == room.Size.Y - 1 || room.GetTileIndex(strip, coord.X, coord.Y + 1) != TileIndex.Empty)
            {
                continue;
            }

            Aabb tile = Tiles.GetBox(room, strip, coord);
            Rand rand = RandForTile(room, coord, salt);
            int count = Mathf.RoundToInt(Density * tile.Size.X * tile.Size.Z);
            for (int i = 0; i < count; i++)
            {
                var root = new Vector3(
                    tile.Position.X + rand.NextFloat() * tile.Size.X,
                    tile.End.Y - RootDepth,
                    tile.Position.Z + rand.NextFloat() * tile.Size.Z);
                float turn = Mathf.DegToRad(Turn) * (2 * rand.NextFloat() - 1);
                float height = Height * (1 + HeightVariation * (2 * rand.NextFloat() - 1)) + RootDepth;
                blades.Add(new Transform3D(new Basis(Vector3.Up, turn), root).ScaledLocal(new Vector3(Width, height, 1)));
            }
        }
        return blades;
    }
}
