using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// Supplies the visuals that a <see cref="WorldNode"/> and its rooms build their scenes from. The game implements it,
/// since the game owns the scenes and meshes.
/// </summary>
/// <remarks>
/// Each method that returns a node must return a new node on every call. The caller adds the node to the scene tree and
/// then owns it.
/// </remarks>
public interface IAssetLibrary
{
    /// <summary>
    /// Returns a visual for the body that <paramref name="config"/> describes, or null if the body has none. The body
    /// adds the visual as a child. The visual's origin must be at the body's anchor point, since the body offsets the
    /// visual by the anchor.
    /// </summary>
    Node3D? GetEntityVisual(EntityConfig config);

    /// <summary>
    /// Returns a visual for the player, or null if the player has none. The player adds it as a child. The visual's
    /// origin must be at the player's anchor point, since the player offsets the visual by the anchor.
    /// </summary>
    Node3D? GetPlayerVisual();

    /// <summary>
    /// Returns a visual for the player's block, whose half size is <paramref name="halfSize"/>. The block adds it as a
    /// child. The visual's origin must be at the block's anchor point, since the block offsets the visual by the
    /// anchor.
    /// </summary>
    Node3D GetPlayerBlockVisual(Vector2 halfSize);

    /// <summary>
    /// Returns a plain box, for debugging or as a placeholder for a model, such as the map markers. The box is centred
    /// on its origin, so callers place it by that origin. Pass its size in tiles and its color. An
    /// <paramref name="alpha"/> below 1 makes the box see-through.
    /// </summary>
    MeshInstance3D GetDebugBoxVisual(Vector2 size, Color color, float alpha = 0.5f);

    /// <summary>
    /// Returns the mesh of a tile of <paramref name="index"/>, darkened by <paramref name="darkening"/>, from 0 for
    /// none to 1 for black, and a transform. The transform fits the mesh to a unit cube centred on the origin, since
    /// callers scale that cube to each box.
    /// </summary>
    /// <remarks>
    /// Callers share the returned mesh, so they must not change it. Callers apply the transform before the box that
    /// places the tile.
    /// </remarks>
    (Mesh Mesh, Transform3D Transform) GetTileMesh(TileIndex index, float darkening = 0);

    /// <summary>
    /// Returns what the environment of <paramref name="room"/> adds besides its tiles, such as a back wall, or null if
    /// it adds nothing. The node is in the room's coordinates, since the room's node is placed at the room's origin.
    /// The room adds the decoration as a child.
    /// </summary>
    Node3D? GetRoomDecoration(Room room);
}
