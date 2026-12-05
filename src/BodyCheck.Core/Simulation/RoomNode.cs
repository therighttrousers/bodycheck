using BodyCheck.Core.Maths;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// The tiles of a <see cref="Room"/>, drawn as boxes that vary in depth along z, and the room's decoration. Every tile
/// is one tile wide and one tall. Each kind of tile is drawn as two layers, the tiles and a darker layer behind them,
/// each layer one multimesh. Each tile is turned by a random quarter-turn to hide repetition in the art. The front
/// tiles are on <see cref="RenderLayer.InMap"/>.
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
    /// <param name="assets">Supplies the room's tile meshes and its decoration.</param>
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
                MultiMeshInstance3D front = BuildTilesMesh(tileBoxes, assets.GetTileMesh(index));
                front.Layers = (uint)RenderLayer.InMap;
                AddChild(front);
            }
            // The darker layer uses darkened tile meshes, so it looks set back behind the front tiles.
            if (backBoxes.Count > 0)
            {
                AddChild(BuildTilesMesh(backBoxes, assets.GetTileMesh(index, darkening: 0.4f)));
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

    /// <summary>
    /// Builds a node that draws <paramref name="tile"/> once in each of <paramref name="boxes"/>. Each box's rotation
    /// turns the tile about the z axis.
    /// </summary>
    /// <param name="boxes">The bounds of each box, and its rotation in radians.</param>
    /// <param name="tile">
    /// The tile's mesh and transform, from <see cref="IAssetLibrary.GetTileMesh"/>.
    /// </param>
    /// <returns>The node. The caller adds it to the scene tree.</returns>
    public static MultiMeshInstance3D BuildTilesMesh(
        List<(Aabb Box, float Rot)> boxes, (Mesh Mesh, Transform3D Transform) tile)
    {
        var multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            InstanceCount = boxes.Count,
            Mesh = tile.Mesh,
        };
        foreach (var (i, (box, rot)) in boxes.Index())
        {
            // Scale before rotating, so each box's size applies along the tile's own axes.
            var transform =
                new Transform3D(Basis.Identity, box.GetCenter())
                    .RotatedLocal(Vector3.Back, rot)
                    .ScaledLocal(box.Size);
            // The tile's transform applies first, so the box's transform places and scales the whole tile.
            multimesh.SetInstanceTransform(i, transform * tile.Transform);
        }
        return new MultiMeshInstance3D() { Multimesh = multimesh };
    }
}
