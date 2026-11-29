namespace BodyCheck.Core;

/// <summary>
/// An action that a route asks its target to perform. The enum matches LDtk's enum of the same name, value for value.
/// Each action is named for its effect, so that a route states what it does, and each kind of entity responds only to
/// the actions that describe something it can do.
/// </summary>
public enum TriggerAction
{
    /// <summary>Turns the target on if it's off, or off if it's on.</summary>
    ToggleOnOff,
    /// <summary>Turns the target on.</summary>
    TurnOn,
    /// <summary>Turns the target off.</summary>
    TurnOff,
    /// <summary>Opens the target if it's closed, or closes it if it's open.</summary>
    ToggleOpenClose,
    /// <summary>Opens the target.</summary>
    Open,
    /// <summary>Closes the target.</summary>
    Close,

    /// <summary>Runs the target: a script, or the steps of a sequence, a fanout or a once.</summary>
    Run,

    /// <summary>Presents the target's dialogue to the player.</summary>
    Present,
}
