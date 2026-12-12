using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// Supplies the visuals that a <see cref="WorldNode"/> builds its scene from. The game implements it,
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
    /// Returns the marker that the map shows where an entity starts. The marker is centred on its origin, so callers
    /// place it by that origin. Pass its size in tiles and its color.
    /// </summary>
    Node3D GetMapMarkerVisual(Vector2 size, Color color);

    /// <summary>
    /// Returns the visual of <paramref name="room"/>: its tiles, and whatever else its environment adds, such as a back
    /// wall. The node is placed at the room's origin, so the world adds it as a child without moving it.
    /// </summary>
    Node3D GetRoomVisual(Room room);
}
