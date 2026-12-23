using BodyCheck.Core.Entities;
using BodyCheck.Core.Tasks;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// One step of a route, such as a trigger's or a sequence's: an action to run on a target. The target is a runner
/// or a controller.
/// </summary>
/// <remarks>
/// Choose an action that the target responds to. Otherwise <see cref="Run"/> throws a
/// <see cref="NotSupportedException"/>.
/// </remarks>
/// <param name="Target">
/// Returns the target. It is called each time the step runs, and not before, so the target may be built after the call.
/// It must return the same target each time.
/// </param>
/// <param name="Action">The action to run on the target.</param>
public readonly record struct Call(Func<IActionTarget> Target, TriggerAction Action)
{
    /// <summary>Creates a call on a target that is already built.</summary>
    public Call(IActionTarget target, TriggerAction action) : this(() => target, action) { }

    /// <summary>Starts the action on the target. Returns the task that finishes when the action does.</summary>
    /// <param name="tick">The tick that the action waits on.</param>
    public TickTask Run(ITick tick)
    {
        IActionTarget target = Target();
        return Action switch
        {
            TriggerAction.ToggleOnOff => target.ToggleOnOff(tick),
            TriggerAction.TurnOn => target.TurnOn(tick),
            TriggerAction.TurnOff => target.TurnOff(tick),
            TriggerAction.ToggleOpenClose => target.ToggleOpenClose(tick),
            TriggerAction.Open => target.Open(tick),
            TriggerAction.Close => target.Close(tick),
            TriggerAction.Run => target.Run(tick),
            TriggerAction.Activate => target.Activate(tick),
            TriggerAction.ToggleShowHide => target.ToggleShowHide(tick),
            TriggerAction.Show => target.Show(tick),
            TriggerAction.Hide => target.Hide(tick),
        };
    }
}
