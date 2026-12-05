using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Decoration;

/// <summary>
/// A wall behind a room, built from the tiles that its <see cref="Growths"/> reach. Each wall tile is a box, set back
/// from the room's tiles by <see cref="Depth"/> plus a random part of <see cref="Unevenness"/>, and turned by a random
/// quarter-turn. The wall is patchy, with tiles only where its growths reach.
/// </summary>
[GlobalClass]
public partial class BackWall : RoomDecorator
{
    /// <summary>
    /// The growths that choose the wall's tiles. Using several lets the wall reach further in some directions than
    /// others. A tile that several growths reach is drawn once.
    /// </summary>
    [Export] public Godot.Collections.Array<BackWallGrowth> Growths { get; set; } = [];

    /// <summary>The kind of tile whose mesh draws the wall.</summary>
    [Export] public TileIndex DrawnAs { get; set; } = TileIndex.Ground;

    /// <summary>How much the wall's mesh is darkened, from 0 to 1.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Darkening { get; set; } = 0.6f;

    /// <summary>
    /// How far the wall starts behind the back of the room's front layer of tiles (z = -0.5), in tiles. It is a
    /// minimum: each wall tile is at least this far back. Behind that front layer is a darker layer, 1 to 1.75 tiles
    /// deep. A depth of 1 puts the wall's front level with the darker layer's shallowest part, so parts of the darker
    /// layer reach further back than the wall.
    /// </summary>
    [Export(PropertyHint.Range, "0,4")] public float Depth { get; set; } = 1;

    /// <summary>
    /// How far a wall tile can sit behind <see cref="Depth"/>, in tiles. Each tile's extra depth is random, in four
    /// steps: 0, 1/3, 2/3 or all of this value.
    /// </summary>
    [Export(PropertyHint.Range, "0,4")] public float Unevenness { get; set; } = 0.75f;

    /// <summary>
    /// Builds the wall for a room. Returns a node named <c>BackWall</c> that draws the wall's boxes, or null if no
    /// growth reaches a tile. Throws if a growth in <see cref="Growths"/> is null.
    /// </summary>
    public override Node3D? Decorate(Room room, IAssetLibrary assets)
    {
        var wall = new HashSet<Vector2I>();
        foreach (var (i, growth) in Growths.Index())
        {
            if (growth is null)
            {
                throw new InvalidOperationException($"{nameof(BackWall)} {ResourcePath}: growth {i} is empty.");
            }
            wall.UnionWith(growth.Grow(room, $"back_wall_{i}"));
        }

        if (wall.Count == 0)
        {
            return null;
        }

        const float thickness = 1;
        var boxes = new List<(Aabb Box, float Rot)>();
        foreach (var coord in wall)
        {
            float step = Mathf.Floor(RandomForTile(room, coord, "back_wall_depth") * 4) / 3;
            // -0.5 must match the depth at which RoomNode starts the room's tile boxes.
            float front = -0.5f - Depth - step * Unevenness;
            float rot = Mathf.Floor(RandomForTile(room, coord, "back_wall_rot") * 4) * Mathf.Pi / 2;
            boxes.Add((new Aabb(new Vector3(coord.X, coord.Y, front - thickness), new Vector3(1, 1, thickness)), rot));
        }
        var node = TileMeshes.BuildTilesMesh(boxes, assets.GetTileMesh(DrawnAs, Darkening));
        node.Name = "BackWall";
        return node;
    }
}
