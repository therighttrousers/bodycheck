using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The directions in which a <see cref="BackWallGrowth"/> can spread. Combine them with the <c>|</c> operator.
/// </summary>
[Flags]
public enum GrowDirections
{
    Up = 1,
    Left = 2,
    Down = 4,
    Right = 8,
}

/// <summary>
/// Spreads a <see cref="BackWall"/>'s tiles outward from the tiles of one kind in the room's background strip. In each
/// step, each tile spreads by chance into its empty neighbours in the allowed directions, so the growth is densest near
/// the tiles it spreads from. It spreads only into empty tiles, so it doesn't spread behind tiles of other kinds, such
/// as grass, and it stays inside the room.
/// </summary>
[GlobalClass]
public partial class BackWallGrowth : Resource
{
    /// <summary>The kind of tile that the growth spreads from. Only tiles of this kind seed a growth.</summary>
    [Export] public TileIndex SpreadsFrom { get; set; } = TileIndex.Ground;

    /// <summary>The directions in which the growth can spread.</summary>
    [Export] public GrowDirections Directions { get; set; } = GrowDirections.Up | GrowDirections.Left | GrowDirections.Down | GrowDirections.Right;

    /// <summary>
    /// The number of steps in the growth, from 0 to 10. Each step spreads into the empty tiles next to the growth's
    /// tiles, in the allowed directions.
    /// </summary>
    [Export(PropertyHint.Range, "0,10")] public int Times { get; set; } = 3;

    /// <summary>
    /// The chance, from 0 to 1, that a tile spreads into the empty tile next to it in one direction. At 1, the growth
    /// has no holes within <see cref="Times"/> steps, through empty tiles, of the tiles it spreads from.
    /// </summary>
    [Export(PropertyHint.Range, "0,1")] public float Chance { get; set; } = 0.4f;

    /// <summary>
    /// Returns the coordinates of the tiles in this growth: the room's tiles of kind <see cref="SpreadsFrom"/>, and the
    /// empty tiles that they spread into.
    /// </summary>
    /// <param name="room">The room to grow in. Its tiles are read but not changed.</param>
    /// <param name="salt">
    /// A name for this growth that is unique within the room. Supply a different one for each growth, or the growths
    /// will make the same random choices.
    /// </param>
    /// <returns>
    /// The tiles in the growth, including the tiles that it spreads from, in coordinates relative to the room, not the
    /// world.
    /// </returns>
    public HashSet<Vector2I> Grow(Room room, string salt)
    {
        (GrowDirections Direction, Vector2I Step)[] steps =
            [(GrowDirections.Up, new(0, 1)), (GrowDirections.Left, new(-1, 0)), (GrowDirections.Down, new(0, -1)), (GrowDirections.Right, new(1, 0))];
        var directions = steps.Where(s => Directions.HasFlag(s.Direction)).ToArray();

        var tiles = new HashSet<Vector2I>();
        for (int y = 0; y < room.Size.Y; y++)
        {
            for (int x = 0; x < room.Size.X; x++)
            {
                if (room.GetTileIndex(Strip.Background, x, y) == SpreadsFrom)
                {
                    tiles.Add(new Vector2I(x, y));
                }
            }
        }

        for (int i = 0; i < Times; i++)
        {
            // Iterates over a copy, so that the tiles added in this step spread only in the next step.
            foreach (var coord in tiles.ToArray())
            {
                foreach (var (direction, step) in directions)
                {
                    var next = coord + step;
                    // Each tile and direction makes one random choice, the same in every step. So a direction that
                    // fails once fails in every later step, and Times doesn't give it another chance.
                    if (next.X >= 0 && next.Y >= 0 && next.X < room.Size.X && next.Y < room.Size.Y &&
                        room.GetTileIndex(Strip.Background, next.X, next.Y) == TileIndex.Empty &&
                        RoomDecorator.RandomForTile(room, coord, $"{salt}_grow_{direction}") < Chance)
                    {
                        tiles.Add(next);
                    }
                }
            }
        }
        return tiles;
    }
}
