using BodyCheck.Core.Tasks;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The actions that triggers and scripts run on a target: a body's controller, or a runner of control entities, such as
/// a trigger, script, sequence, fanout, once or dialogue. There is one method for each <see cref="TriggerAction"/>. An
/// implementer overrides the actions it responds to; the others throw a <see cref="NotSupportedException"/>. The world
/// checks every route when it is built, so no target is asked for an action it doesn't respond to. A controller's
/// action is scoped to its entity's <see cref="Entity.IsLive"/>, so removing the entity cancels the action and anything
/// that awaits it. Each action receives the tick that times it, and returns a task that completes when the action
/// finishes.
/// </summary>
public interface IActionTarget
{
    /// <summary>Toggles the entity between on and off.</summary>
    TickTask ToggleOnOff(ITick tick) => ThrowActionNotSupported(nameof(ToggleOnOff));
    /// <summary>Turns the entity on.</summary>
    TickTask TurnOn(ITick tick) => ThrowActionNotSupported(nameof(TurnOn));
    /// <summary>Turns the entity off.</summary>
    TickTask TurnOff(ITick tick) => ThrowActionNotSupported(nameof(TurnOff));
    /// <summary>Toggles the entity between open and closed.</summary>
    TickTask ToggleOpenClose(ITick tick) => ThrowActionNotSupported(nameof(ToggleOpenClose));
    /// <summary>Opens the entity.</summary>
    TickTask Open(ITick tick) => ThrowActionNotSupported(nameof(Open));
    /// <summary>Closes the entity.</summary>
    TickTask Close(ITick tick) => ThrowActionNotSupported(nameof(Close));
    /// <summary>
    /// Runs the target's script, or the steps of a sequence, fanout or once, as <see cref="TriggerAction.Run"/> does.
    /// </summary>
    TickTask Run(ITick tick) => ThrowActionNotSupported(nameof(Run));
    /// <summary>Activates the target, as <see cref="TriggerAction.Activate"/> does.</summary>
    TickTask Activate(ITick tick) => ThrowActionNotSupported(nameof(Activate));
    TickTask ToggleShowHide(ITick tick) => ThrowActionNotSupported(nameof(ToggleShowHide));
    /// <summary>Shows the entity. Includes showing dialogue.</summary>
    TickTask Show(ITick tick) => ThrowActionNotSupported(nameof(Show));
    TickTask Hide(ITick tick) => ThrowActionNotSupported(nameof(Hide));

    /// <summary>Throws for an action that the entity doesn't implement. The default action methods call this.</summary>
    private TickTask ThrowActionNotSupported(string action) =>
        throw new NotSupportedException($"{GetType().Name} doesn't respond to action {action}.");
}
