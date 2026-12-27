using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.State;

/// <summary>The saved state of a switch: whether it is on.</summary>
public sealed record SwitchData : EntityData
{
    /// <summary>
    /// Whether the switch is on. It has no default, because a new switch starts as its configuration says: a trigger
    /// starts as <see cref="BodyCheck.Core.WorldData.ControlConfig.Trigger.StartsOn"/> says, a once starts on, and a
    /// lampfly starts off.
    /// </summary>
    public required bool IsOn { get; set; }
}

/// <summary>
/// The on-or-off state of a trigger, a once or a lampfly, contained in the <see cref="SwitchData"/> that it saves.
/// The entity's runner or controller is its only writer, through Core's view (<see cref="IGameState.ISwitchState"/>).
/// The game's own view only reads it.
/// </summary>
public sealed partial class SwitchState(string id, string kindName, SwitchData data)
    : EntityState(id, kindName), IGameState.ISwitchState
{
    /// <summary>The switch's data, so that the save file contains the switch's state.</summary>
    internal override EntityData Saved => data;

    /// <inheritdoc cref="IGameState.ISwitchState.IsOn"/>
    public bool IsOn => data.IsOn;

    /// <summary>Gives Core access to <see cref="IsOn"/>, which it reads and sets.</summary>
    bool IGameState.ISwitchState.IsOn { get => data.IsOn; set => data.IsOn = value; }
}
