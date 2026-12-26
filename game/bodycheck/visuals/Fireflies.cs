using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using BodyCheck.Core;
using BodyCheck.Core.Maths;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// A decorator that fills the air above a room's <see cref="TileIndex.Grass"/> tiles with fireflies, in both strips.
/// Fireflies appear only above a tile that is open, as <see cref="Tiles.OpenCoords"/> defines it. How they look and
/// move is set in <see cref="Swarm"/>, and how many there are and where they appear is set here.
/// </summary>
[GlobalClass]
public partial class Fireflies : RoomDecorator
{
    /// <summary>
    /// The number of places above each tile where a firefly can appear. A firefly that fades out reappears in another
    /// place, so more places make the swarm look less repetitive.
    /// </summary>
    private const int PointsPerTile = 8;

    /// <summary>
    /// How far a firefly is expected to fly from where it appears, in tiles. The engine stops drawing the swarm when no
    /// place within this distance is in view.
    /// </summary>
    private const float Reach = 5;

    /// <summary>
    /// The scene of the swarm. Its root must be a <see cref="GpuParticles3D"/> with a
    /// <see cref="ParticleProcessMaterial"/>. The decorator replaces its amount, its seed, its visibility box and the
    /// shape that it emits from, so those only affect the preview in the editor.
    /// </summary>
    [Export] public PackedScene Swarm { get; set; } = null!;

    /// <summary>The mean number of fireflies above each open tile of grass.</summary>
    [Export(PropertyHint.Range, "0,2")] public float Density { get; set; } = 0.3f;

    /// <summary>The lowest that a firefly can appear above the grass's tile, in tiles.</summary>
    [Export(PropertyHint.Range, "0,10")] public float MinHeight { get; set; } = 0.4f;

    /// <summary>
    /// The highest that a firefly can appear above the grass's tile, in tiles. Where there is a ceiling below this, the
    /// ceiling is the limit instead.
    /// </summary>
    [Export(PropertyHint.Range, "0,10")] public float MaxHeight { get; set; } = 3;

    /// <summary>
    /// Makes the fireflies of a room. Returns one swarm for the whole room, or null if the room has too little open
    /// grass for a firefly.
    /// </summary>
    public override Node3D? Decorate(Room room, AssetLibrary assets)
    {
        var points = new List<Vector3>();
        AddPoints(points, room, Strip.Foreground, "front_fireflies");
        AddPoints(points, room, Strip.Background, "back_fireflies");
        int amount = Mathf.RoundToInt(Density * points.Count / PointsPerTile);
        if (amount == 0)
        {
            return null;
        }

        var swarm = Swarm.Instantiate<GpuParticles3D>();
        swarm.Name = "Fireflies";
        swarm.Amount = amount;
        swarm.UseFixedSeed = true;
        swarm.Seed = (uint)new Rand($"{room.Name},fireflies").NextUlong();
        swarm.VisibilityAabb = Bounds(points).Grow(Reach);

        // Every swarm of the scene shares its material, and each room needs its own points.
        var process = (ParticleProcessMaterial)swarm.ProcessMaterial.Duplicate();
        process.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Points;
        process.EmissionPointTexture = ToTexture(points);
        process.EmissionPointCount = points.Count;
        swarm.ProcessMaterial = process;
        return swarm;
    }

    /// <summary>
    /// Adds the places where fireflies can appear in one strip of a room, <see cref="PointsPerTile"/> for each open
    /// tile of grass.
    /// </summary>
    private void AddPoints(List<Vector3> points, Room room, Strip strip, string salt)
    {
        foreach (Vector2I coord in Tiles.OpenCoords(room, strip, TileIndex.Grass))
        {
            Aabb tile = Tiles.GetBox(room, strip, coord);
            Rand rand = RandForTile(room, coord, salt);
            float highest = Mathf.Min(MaxHeight, Headroom(room, strip, coord));
            float lowest = Mathf.Min(MinHeight, highest);
            for (int i = 0; i < PointsPerTile; i++)
            {
                points.Add(new Vector3(
                    tile.Position.X + rand.NextFloat() * tile.Size.X,
                    tile.End.Y + Mathf.Lerp(lowest, highest, rand.NextFloat()),
                    tile.Position.Z + rand.NextFloat() * tile.Size.Z));
            }
        }
    }

    /// <summary>
    /// Returns the number of empty tiles directly above a tile, up to the next tile in its strip or the top of the
    /// room.
    /// </summary>
    private static int Headroom(Room room, Strip strip, Vector2I coord)
    {
        int top = coord.Y + 1;
        while (top < room.Size.Y && room.GetTileIndex(strip, coord.X, top) == TileIndex.Empty)
        {
            top++;
        }
        return top - coord.Y - 1;
    }

    /// <summary>Returns the smallest box that contains all the points, of which there must be at least one.</summary>
    private static Aabb Bounds(List<Vector3> points)
    {
        var bounds = new Aabb(points[0], Vector3.Zero);
        foreach (Vector3 point in points)
        {
            bounds = bounds.Expand(point);
        }
        return bounds;
    }

    /// <summary>
    /// Returns a texture with a point in each texel, row by row, which is how a material reads its points.
    /// </summary>
    private static ImageTexture ToTexture(List<Vector3> points)
    {
        // Several rows, because the engine limits an image's width.
        const int width = 1024;
        int height = Mathf.CeilToInt(points.Count / (float)width);
        var texels = new Vector3[width * height];
        points.CopyTo(texels);
        byte[] data = MemoryMarshal.AsBytes(texels.AsSpan()).ToArray();
        return ImageTexture.CreateFromImage(Image.CreateFromData(width, height, false, Image.Format.Rgbf, data));
    }
}
