using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// The configuration of one entity, as read from a level. It is either a <see cref="BodyConfig"/> or a
/// <see cref="ControlConfig"/>, and each kind of entity is a nested record of one of those.
/// </summary>
/// <remarks>
/// Positions in a <see cref="Room"/>'s configs are relative to that room. <see cref="World"/> moves them into world
/// coordinates with <see cref="MovedBy"/>. <see cref="Room"/> checks each entity's own fields, and <see cref="World"/>
/// checks the references between entities.
/// </remarks>
public abstract record EntityConfig
{
    /// <summary>The actions that every kind that can be turned on and off responds to.</summary>
    private protected static readonly TriggerAction[] OnOff =
        [TriggerAction.ToggleOnOff, TriggerAction.TurnOn, TriggerAction.TurnOff];

    private protected EntityConfig() { }

    /// <summary>The name of the entity's kind in code, for messages.</summary>
    public abstract string KindName { get; }

    /// <summary>
    /// The actions that the entity responds to when another entity asks it to act. Empty for an entity that responds
    /// to nothing.
    /// </summary>
    public abstract IReadOnlyList<TriggerAction> Responses { get; }

    /// <summary>The entity's id, and the box that it starts in.</summary>
    public required EntityPlacement Placement { get; init; }

    /// <inheritdoc cref="EntityPlacement.Id"/>
    public string Id => Placement.Id;

    /// <summary>
    /// An optional name, which is not translated. The game shows it and finds the entity by it, so no other entity in
    /// the game may have the same name. Null means the entity has none, and it is known by its kind's name.
    /// </summary>
    public string? Name { get; init; }

    /// <inheritdoc cref="EntityPlacement.MapOrigin"/>
    public Vector2I MapOrigin => Placement.MapOrigin;
    /// <inheritdoc cref="EntityPlacement.MapSize"/>
    public Vector2I MapSize => Placement.MapSize;
    /// <inheritdoc cref="EntityPlacement.MapColor"/>
    public Color MapColor => Placement.MapColor;

    /// <summary>The centre of the box, in tiles.</summary>
    public Vector2 MapCenter => MapOrigin + (Vector2)MapSize / 2f;

    /// <summary>
    /// Returns a copy of this config moved by <paramref name="offset"/>. Override this in a kind with other positions,
    /// and move them in the copy that the base returns, so that all of them move with the entity. <see cref="World"/>
    /// calls this to move entities into the world.
    /// </summary>
    public virtual EntityConfig MovedBy(Vector2I offset) =>
        this with { Placement = Placement with { MapOrigin = MapOrigin + offset } };
}
