using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// A decorator that draws a room's tiles. Each kind of tile is drawn in two layers: the front tiles, which are the
/// foreground strip's, and the back tiles, which are the background strip's. Each tile is drawn as a box one tile wide
/// and one tall, with a random depth along z and a random quarter-turn to hide repetition in the art. Spikes always
/// have the size and orientation of their mesh.
/// </summary>
/// <remarks>
/// Every environment needs one, or its rooms have no visible tiles.
/// </remarks>
[GlobalClass]
public partial class Tiles : RoomDecorator
{
    /// <summary>
    /// Builds the tiles of a room. Returns a node named <c>Tiles</c>, which has one child for each layer of each kind
    /// of tile in the room.
    /// </summary>
    public override Node3D? Decorate(Room room, AssetLibrary assets)
    {
        Node3D node = new() { Name = "Tiles" };

        for (TileIndex index = TileIndex.Empty + 1; index < TileIndex.Count; index++)
        {
            var frontTiles = new List<(Aabb Box, float Rot)>();
            foreach (var coord in Coords(room, Strip.Foreground, index))
            {
                float rot = RandomRotation(room, coord, index, "front_tiles_rot");
                frontTiles.Add((GetBox(room, Strip.Foreground, coord), rot));
            }

            var backTiles = new List<(Aabb Box, float Rot)>();
            foreach (var coord in Coords(room, Strip.Background, index))
            {
                float rot = RandomRotation(room, coord, index, "back_tiles_rot");
                backTiles.Add((GetBox(room, Strip.Background, coord), rot));
            }

            if (frontTiles.Count > 0)
            {
                node.AddChild(assets.GetFrontTilesVisual(index, frontTiles));
            }

            if (backTiles.Count > 0)
            {
                node.AddChild(assets.GetBackTilesVisual(index, backTiles));
            }
        }

        return node;
    }

    /// <summary>
    /// Returns the box that a tile is drawn in, in the room's coordinates, so that another decorator can put things on
    /// the tile. The tile must not be empty.
    /// </summary>
    internal static Aabb GetBox(Room room, Strip strip, Vector2I coord)
    {
        TileIndex index = room.GetTileIndex(strip, coord.X, coord.Y);
        bool isFront = strip == Strip.Foreground;
        float depth = 1 + RandomExtraDepth(room, coord, index, isFront ? "front_tiles_depth" : "back_tiles_depth");
        // Back boxes touch the front boxes and extend away from them.
        float z = isFront ? Constants.StripBoundaryZ : Constants.StripBoundaryZ - depth;
        return new Aabb(new Vector3(coord.X, coord.Y, z), new Vector3(1, 1, depth));
    }

    /// <summary>Returns the coordinates of the tiles of one kind in one strip of a room.</summary>
    internal static IEnumerable<Vector2I> Coords(Room room, Strip strip, TileIndex index)
    {
        for (int y = 0; y < room.Size.Y; y++)
        {
            for (int x = 0; x < room.Size.X; x++)
            {
                if (room.GetTileIndex(strip, x, y) == index)
                {
                    yield return new Vector2I(x, y);
                }
            }
        }
    }

    /// <summary>
    /// Returns the coordinates of the open tiles of one kind in one strip of a room, so that another decorator can put
    /// things on them. A tile is open if the tile above it in its strip is empty. No tile in the room's top row is
    /// open, because what is above it is in another room.
    /// </summary>
    internal static IEnumerable<Vector2I> OpenCoords(Room room, Strip strip, TileIndex index) =>
        Coords(room, strip, index).Where(coord =>
            coord.Y < room.Size.Y - 1 && room.GetTileIndex(strip, coord.X, coord.Y + 1) == TileIndex.Empty);

    /// <summary>Returns a tile's depth beyond one tile: 0, 0.25, 0.5 or 0.75. It is always 0 for spikes.</summary>
    private static float RandomExtraDepth(Room room, Vector2I coord, TileIndex index, string salt)
    {
        return index == TileIndex.Spikes ? 0 : MathF.Floor(RandomForTile(room, coord, salt) * 4) / 4;
    }

    /// <summary>
    /// Returns a tile's rotation about z, a whole number of quarter-turns in radians. It is always 0 for spikes.
    /// </summary>
    private static float RandomRotation(Room room, Vector2I coord, TileIndex index, string salt)
    {
        return index == TileIndex.Spikes ? 0 : MathF.Floor(RandomForTile(room, coord, salt) * 4) * MathF.PI / 2;
    }
}
