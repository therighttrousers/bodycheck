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
    /// <summary>
    /// Activates the target: a save point saves the game, and a hazard respawn becomes the place that hazards move the
    /// player back to.
    /// </summary>
    Activate,

    /// <summary>Shows the target if it's hidden, or hides it if it's shown.</summary>
    ToggleShowHide,
    /// <summary>Shows the target. This includes showing dialogue.</summary>
    Show,
    /// <summary>Hides the target.</summary>
    Hide,
}
