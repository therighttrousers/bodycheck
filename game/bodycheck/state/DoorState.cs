using BodyCheck.Core.Entities;

namespace BodyCheck.State;

/// <summary>The data that a door saves.</summary>
public sealed record DoorData : EntityData
{
    /// <inheritdoc cref="IGameState.IDoorState.IsOn"/>
    public bool IsOn { get; set; } = false;

    /// <summary>
    /// The last action asked of the door, or <see cref="OpenableAction.None"/> if none has been asked since the game
    /// started. An action can be blocked, so this doesn't say whether the door is open or closed.
    /// </summary>
    public OpenableAction LastAction { get; set; } = OpenableAction.None;
}

/// <summary>
/// A vertical door in the world. Its state is kept in the <see cref="DoorData"/> that it saves. Only the door's
/// controller sets its last action, through Core's view (<see cref="IGameState.IDoorState"/>). The game's own view only
/// reads it, and the game changes it only by asking for an action.
/// </summary>
public sealed partial class DoorState(string id, string kindName, DoorData data)
    : EntityState(id, kindName), IGameState.IDoorState
{
    /// <summary>The door's data, so that the save file contains the door's state.</summary>
    internal override EntityData Saved => data;

    /// <inheritdoc cref="IGameState.IDoorState.IsOn"/>
    public bool IsOn => data.IsOn;
    // A string, because GDScript and dialogue files can't use C# enums: "None", "Open" or "Close".
    /// <inheritdoc cref="IGameState.IDoorState.LastAction"/>
    public string LastAction => data.LastAction.ToString();

    /// <summary>Gives Core read/write access to whether the door is turned on.</summary>
    bool IGameState.IDoorState.IsOn { get => data.IsOn; set => data.IsOn = value; }
    /// <summary>Gives Core read/write access to the last action.</summary>
    OpenableAction IGameState.IDoorState.LastAction { get => data.LastAction; set => data.LastAction = value; }
}
