using System;
using System.Collections.Generic;

using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// A decorator that draws a room's tiles. Each kind of tile is drawn in two layers: the front tiles, which the player
/// stands on, and the back tiles behind them. Each tile is drawn as a box one tile wide and one tall, with a random
/// depth along z and a random quarter-turn to hide repetition in the art. Spikes are never deepened or turned, so they
/// keep the size and orientation of their mesh.
/// </summary>
/// <remarks>
/// Every environment needs one, or its rooms have no visible tiles.
/// </remarks>
[GlobalClass]
public partial class Tiles : RoomDecorator
{
    /// <summary>How much the front tiles' mesh is darkened, from 0 for none to 1 for black.</summary>
    [Export(PropertyHint.Range, "0,1")] public float FrontTilesDarkening { get; set; } = 0.0f;

    /// <summary>
    /// How much the back tiles' mesh is darkened, from 0 for none to 1 for black. Darkening makes them look set back
    /// behind the front tiles.
    /// </summary>
    [Export(PropertyHint.Range, "0,1")] public float BackTilesDarkening { get; set; } = 0.4f;

    /// <summary>
    /// Builds the tiles of a room. Returns a node named <c>Tiles</c>, which has one child for each layer of each kind
    /// of tile in the room.
    /// </summary>
    public override Node3D? Decorate(Room room, AssetLibrary assets)
    {
        Node3D node = new() { Name = "Tiles" };

        for (TileIndex index = TileIndex.Empty + 1; index < TileIndex.Count; index++)
        {
            var coords = new List<Vector2I>();
            for (int y = 0; y < room.Size.Y; y++)
            {
                for (int x = 0; x < room.Size.X; x++)
                {
                    if (room.GetTileIndex(x, y) == index)
                    {
                        coords.Add(new Vector2I(x, y));
                    }
                }
            }

            // Front boxes start at z = -0.5, which BackWall also depends on.
            var frontTiles = new List<(Aabb Box, float Rot)>();
            foreach (var coord in coords)
            {
                float depth = 1 + RandomExtraDepth(room, coord, index, "front_tiles_depth");
                float rot = RandomRotation(room, coord, index, "front_tiles_rot");
                frontTiles.Add((new Aabb(new Vector3(coord.X, coord.Y, -0.5f), new Vector3(1, 1, depth)), rot));
            }

            // Back boxes touch the front boxes at z = -0.5 and extend away from them.
            var backTiles = new List<(Aabb Box, float Rot)>();
            foreach (var coord in coords)
            {
                float depth = 1 + RandomExtraDepth(room, coord, index, "back_tiles_depth");
                float rot = RandomRotation(room, coord, index, "back_tiles_rot");
                backTiles.Add((new Aabb(new Vector3(coord.X, coord.Y, -0.5f - depth), new Vector3(1, 1, depth)), rot));
            }

            if (frontTiles.Count > 0)
            {
                node.AddChild(assets.GetFrontTilesVisual(index, frontTiles, FrontTilesDarkening));
            }

            if (backTiles.Count > 0)
            {
                node.AddChild(assets.GetBackTilesVisual(index, backTiles, BackTilesDarkening));
            }
        }

        return node;
    }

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
