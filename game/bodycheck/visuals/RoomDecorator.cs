using BodyCheck.Core.Maths;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The base class for a rule that decorates a room, such as a <see cref="BackWall"/>. Each decorator is a resource: an
/// environment's scene lists its decorators in a <see cref="RoomDecorations"/>, and each decorator's exported
/// properties are its settings, tuned in the editor.
/// </summary>
/// <remarks>
/// A decorator must be pure and deterministic. Its output depends only on the room, its own settings and the asset
/// library's meshes, never on the scene tree or the game's state, so that it could run in the editor to preview a room.
/// It builds its output from the engine's own nodes. See docs/designs/rendering.md.
/// </remarks>
[GlobalClass]
public abstract partial class RoomDecorator : Resource
{
    /// <summary>
    /// Makes the decoration for a room. Receives the room and the asset library that supplies its tile meshes, and
    /// returns the decoration, or null if there is nothing to add.
    /// </summary>
    /// <remarks>
    /// Positions in the returned node are relative to the room's origin, which is its bottom-left tile, because the
    /// node is added to the room's node.
    /// </remarks>
    public abstract Node3D? Decorate(Room room, AssetLibrary assets);

    /// <summary>
    /// Returns a random number from 0 to 1, though rarely exactly 1, for a tile. The number is the same each time for
    /// the same room, tile and salt, so a decoration can vary from tile to tile without changing between loads. It
    /// doesn't depend on the room's position, so moving a room keeps its decorations and anything placed by hand around
    /// them.
    /// </summary>
    /// <param name="room">
    /// The room that contains the tile. Its name is part of the seed, so renaming it changes the numbers.
    /// </param>
    /// <param name="coord">The tile's coordinates within the room.</param>
    /// <param name="salt">
    /// A name for this choice. Supply a different salt for each independent choice, or the choices will match.
    /// </param>
    public static float RandomForTile(Room room, Vector2I coord, string salt) =>
        RandForTile(room, coord, salt).NextFloat();

    /// <summary>
    /// Returns a generator of random numbers for a tile, for a choice that needs many of them. Its sequence is the same
    /// each time for the same room, tile and salt, as the number from <see cref="RandomForTile"/> is, which is the
    /// first of the sequence.
    /// </summary>
    /// <inheritdoc cref="RandomForTile" path="/param"/>
    public static Rand RandForTile(Room room, Vector2I coord, string salt) =>
        new($"{room.Name},{coord.X},{coord.Y},{salt}");
}
