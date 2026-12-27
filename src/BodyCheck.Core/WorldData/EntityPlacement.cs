using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// What a level says about every entity, whatever its kind: its id, and the box that it starts in. The box also shows
/// the entity in debug views.
/// </summary>
public sealed record EntityPlacement
{
    /// <summary>
    /// The entity's id. It must be unique across the world, because other entities refer to it by id. The game keeps
    /// each entity's state, including its saved state, under this id, so it must stay stable when the map is edited.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The bottom-left tile of the entity's box. It is relative to its room until <see cref="EntityConfig.MovedBy"/>
    /// moves it.
    /// </summary>
    public required Vector2I MapOrigin { get; init; }

    /// <summary>The box's size in tiles. Both sides must be positive.</summary>
    public required Vector2I MapSize { get; init; }

    /// <summary>The colour of the box in debug views.</summary>
    public Color MapColor { get; init; } = Colors.White;
}
