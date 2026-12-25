using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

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

    /// <summary>
    /// How far the wall starts behind the front of the back tiles, in tiles. It is a minimum: each wall tile is at
    /// least this far back. The back tiles are 1 to 1.75 tiles deep, so at a depth of 1, some of them extend further
    /// back than the wall.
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
    public override Node3D? Decorate(Room room, AssetLibrary assets)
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
            float front = Constants.StripBoundaryZ - Depth - step * Unevenness;
            float rot = Mathf.Floor(RandomForTile(room, coord, "back_wall_rot") * 4) * Mathf.Pi / 2;
            boxes.Add((new Aabb(new Vector3(coord.X, coord.Y, front - thickness), new Vector3(1, 1, thickness)), rot));
        }
        Node3D node = assets.GetBackWallVisual(DrawnAs, boxes);
        node.Name = "BackWall";
        return node;
    }
}
