using Godot;

namespace BodyCheck.State;

/// <summary>
/// An entity in the world, such as a door or the player, identified by <paramref name="id"/>. Every entity has one of
/// these, including controls such as triggers and onces that have no body, so that any entity can be made to speak, and
/// every entity's state is found by ID the same way. Its name is its given name if it has one, and its kind's name
/// otherwise. A kind with state of its own subclasses this class, keeps that state in an <see cref="EntityData"/>, and
/// returns that record from <see cref="Saved"/>.
/// </summary>
public partial class EntityState(string id, string kindName) : CharacterState(kindName)
{
    /// <summary>
    /// The ID of this entity, by which Core finds its state. IDs are unique across every world in the game. The
    /// player's ID is <see cref="BodyCheck.Core.Constants.PlayerId"/>.
    /// </summary>
    public string Id => id;

    /// <summary>
    /// The name that the world's configuration gives this entity, as the level data writes it (untranslated), or null
    /// if it has none. Only <see cref="GameState"/> sets it, so that its name lookup stays correct.
    /// </summary>
    internal string? GivenName { get; set; }

    /// <summary>The translated given name, or the kind's name if the entity has no given name.</summary>
    public override string Name =>
        GivenName is null ? base.Name : Translatable.Translate(GivenName, GameState.NameContext);

    /// <inheritdoc/>
    public override string UntranslatedName => GivenName ?? base.UntranslatedName;

    /// <summary>The data to save for this entity, or null if the entity has no state to save.</summary>
    internal virtual EntityData? Saved => null;
}
