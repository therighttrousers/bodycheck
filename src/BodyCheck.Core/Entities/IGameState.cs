using System.Text.Json.Serialization;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The last action asked of an openable entity, such as a door, since the game started. Something in the way may have
/// stopped it. The game state records it so that the entity's position can be restored.
/// </summary>
[JsonConverter(typeof(StrictEnumConverter<OpenableAction>))]
public enum OpenableAction
{
    /// <summary>
    /// No open or close action has been asked since the game started, so the entity is where the world's data puts it.
    /// </summary>
    None,
    /// <summary>The entity was last asked to open.</summary>
    Open,
    /// <summary>The entity was last asked to close.</summary>
    Close,
}

/// <summary>
/// The game state that controllers, and the runners of triggers and onces, read and write. The game owns it and
/// populates it before it builds a world. It contains only what Core's rules read or change, such as the player's
/// abilities. It outlives a world, and it is saved with the game. Each piece of it has one writer in Core. Read it when
/// it is needed, not once and kept.
/// </summary>
public interface IGameState
{
    /// <summary>The player's state, including which abilities the player has.</summary>
    IPlayerState Player { get; }

    /// <summary>The state of the facility as a whole.</summary>
    IFacilityState Facility { get; }

    /// <summary>
    /// Returns the state of the entity with <paramref name="id"/>, as <typeparamref name="T"/>. Throws
    /// <see cref="KeyNotFoundException"/> if there is no entity with that id, and
    /// <see cref="InvalidOperationException"/> if its state isn't a <typeparamref name="T"/>.
    /// </summary>
    T GetEntity<T>(string id) where T : IEntityState;

    /// <summary>Marks the state of an entity. Each kind of entity has an interface that extends this.</summary>
    interface IEntityState;

    /// <summary>The state of the player.</summary>
    interface IPlayerState : IEntityState
    {
        /// <summary>Whether the player can phase.</summary>
        bool CanPhase { get; }
        /// <summary>Whether the player can spawn its block.</summary>
        bool CanSpawn { get; }
        /// <summary>Whether the player can cross between the strips.</summary>
        bool CanCross { get; }
        /// <summary>The player's health when full, in whole units. It is positive.</summary>
        int MaxHealth { get; }
    }

    /// <summary>The state of the facility as a whole. The game sets it, and Core only reads it.</summary>
    interface IFacilityState
    {
        /// <summary>What every robot does.</summary>
        RobotDisposition RobotDisposition { get; }
    }

    /// <summary>
    /// The state of a switch, which is either on or off. Triggers and onces have one. A trigger is fired only while
    /// its switch is on. A once runs its step only while its switch is on, and turns the switch off when the step
    /// finishes. Whatever runs a trigger or once is the switch's only writer.
    /// </summary>
    interface ISwitchState : IEntityState
    {
        /// <summary>
        /// Whether the entity is on. Setting it changes the entity's state, which is saved with the game.
        /// </summary>
        bool IsOn { get; set; }
    }

    /// <summary>The state of a script entity. The entity's runner is its only writer.</summary>
    interface IScriptState : IEntityState
    {
        /// <summary>
        /// Whether a run of the entity's script has finished since the game started. A run that failed or was cut
        /// short doesn't count. Once true, it stays true.
        /// </summary>
        bool HasFinished { get; set; }
    }

    /// <summary>
    /// The state of a door, which can be opened and closed. The door's controller is its only writer.
    /// </summary>
    interface IDoorState : ISwitchState
    {
        /// <summary>
        /// The last action asked of the door. It is set when the door starts to open or close, so that toggling
        /// reverses what was asked, even if something blocked the door. It says what was asked, not whether the door is
        /// open. It is <see cref="OpenableAction.None"/> if nothing has been asked since the game started. Restore the
        /// door's position from this when the world loads.
        /// </summary>
        OpenableAction LastAction { get; set; }
    }
}
