using System.Collections.Generic;
using System.Linq;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>Builds the nodes that draw one tile mesh in many places.</summary>
public static class TileMeshes
{
    /// <summary>
    /// Builds a node that draws <paramref name="tile"/> once in each of <paramref name="boxes"/>. Each box's rotation
    /// turns the tile about the z axis.
    /// </summary>
    /// <param name="boxes">The bounds of each box, and its rotation in radians.</param>
    /// <param name="tile">
    /// The tile's mesh, and the transform that places it in a box one tile in size, centred on the origin.
    /// </param>
    /// <returns>The node. The caller adds it to the scene tree.</returns>
    public static MultiMeshInstance3D BuildTilesMesh(
        IReadOnlyList<(Aabb Box, float Rot)> boxes, (Mesh Mesh, Transform3D Transform) tile)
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
