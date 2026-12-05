using BodyCheck.Core.Maths;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// The tiles of a <see cref="Room"/>, drawn as boxes that vary in depth along z, and the room's decoration. Every tile
/// is one tile wide and one tall. Each kind of tile is drawn as two layers, the front tiles and the back tiles behind
/// them. The node chooses each tile's box, and the asset library draws the boxes. Each tile is turned by a random
/// quarter-turn to hide repetition in the art.
/// </summary>
/// <remarks>
/// A <see cref="WorldNode"/> adds one for each room. This node has no colliders, because the <see cref="WorldNode"/>
/// builds them for all its rooms at once.
/// </remarks>
public partial class RoomNode : Node3D
{
    /// <summary>
    /// Builds the tiles and decoration of <paramref name="room"/>. The node's position is the room's origin, so the
    /// tiles are placed relative to it.
    /// </summary>
    /// <param name="room">The room to draw.</param>
    /// <param name="assets">Supplies the visuals of the room's tiles and of its decoration.</param>
    public RoomNode(Room room, IAssetLibrary assets)
    {
        Position = new Vector3(room.Origin.X, room.Origin.Y, 0);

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

            // Heights and rotations come from each tile's world coordinate, so a tile keeps its look
            // however its room is built.
            var tileBoxes = new List<(Aabb Box, float Rot)>();
            foreach (var coord in coords)
            {
                float h = 1 + MathF.Floor(RandomishForXy(room.Origin + coord, "solid") * 4) / 4;
                float rot = MathF.Floor(RandomishForXy(room.Origin + coord, "solid_rot") * 4) * MathF.PI / 2;
                tileBoxes.Add((new Aabb(new Vector3(coord.X, coord.Y, -0.5f), new Vector3(1, 1, h)), rot));
            }

            // Back boxes touch the front boxes at z = -0.5 and extend away from them.
            var backBoxes = new List<(Aabb Box, float Rot)>();
            foreach (var coord in coords)
            {
                float h = 1 + MathF.Floor(RandomishForXy(room.Origin + coord, "back") * 4) / 4;
                float rot = MathF.Floor(RandomishForXy(room.Origin + coord, "back_rot") * 4) * MathF.PI / 2;
                backBoxes.Add((new Aabb(new Vector3(coord.X, coord.Y, -0.5f - h), new Vector3(1, 1, h)), rot));
            }

            if (tileBoxes.Count > 0)
            {
                AddChild(assets.GetFrontTilesVisual(index, tileBoxes));
            }
            if (backBoxes.Count > 0)
            {
                AddChild(assets.GetBackTilesVisual(index, backBoxes));
            }
        }

        if (assets.GetRoomDecoration(room) is { } decoration)
        {
            AddChild(decoration);
        }
    }

    /// <summary>
    /// Returns a value from 0 up to, but not including, 1 that depends only on <paramref name="worldCoord"/> and
    /// <paramref name="salt"/>. Different salts give unrelated values for the same tile.
    /// </summary>
    private static float RandomishForXy(Vector2I worldCoord, string salt)
    {
        return new Rand($"{worldCoord.X},{worldCoord.Y},{salt}").NextFloat();
    }
}
