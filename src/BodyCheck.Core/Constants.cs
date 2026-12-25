using Godot;

namespace BodyCheck.Core;

/// <summary>The constants that the game and its subsystems share.</summary>
public static class Constants
{
    /// <summary>The size, in pixels, of the game's view.</summary>
    public static readonly Vector2I Resolution = new(320, 240);

    /// <summary>
    /// The width and height, in pixels, of one tile, both on screen and in LDtk. A tile is one unit in the game world,
    /// so every length in the game's code is in tiles. At <see cref="Resolution"/>, the view is 20 by 15 tiles.
    /// </summary>
    public const int TilePixels = 16;

    /// <summary>The Z of the middle of <see cref="Strip.Foreground"/>.</summary>
    public const float ForegroundZ = 0;

    /// <summary>The Z of the middle of <see cref="Strip.Background"/>.</summary>
    public const float BackgroundZ = -1;

    /// <summary>
    /// The Z where the two strips meet. A body that reaches into both strips, such as a door, is centred here.
    /// </summary>
    public const float StripBoundaryZ = (ForegroundZ + BackgroundZ) / 2;

    /// <summary>
    /// The id of the player's entity. The save file stores the player under this id. The player isn't configured in a
    /// level like the other entities, so the id is the same in every world.
    /// </summary>
    public const string PlayerId = "player";

    /// <summary>
    /// The id of the block that the player spawns. The block isn't configured in a level like the other entities, so
    /// the id is the same in every world.
    /// </summary>
    public const string PlayerBlockId = "player-block";

    /// <summary>
    /// The gravity, in tiles per second squared, for a body whose gravity scale is 1. It is the project setting
    /// <c>physics/3d/default_gravity</c>, which is read the first time this field is used, so later changes aren't
    /// seen.
    /// </summary>
    public static readonly float Gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

    /// <summary>
    /// The distance, in tiles, within which the physics engine gives two bodies a contact in a step, if they are that
    /// near at the start of the step. It is the project setting
    /// <c>physics/jolt_physics_3d/simulation/speculative_contact_distance</c>, which is read the first time this field
    /// is used, so later changes aren't seen.
    /// </summary>
    public static readonly float SpeculativeContactDistance =
        (float)ProjectSettings.GetSetting("physics/jolt_physics_3d/simulation/speculative_contact_distance");
}
