using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A button that <c>ui_cancel</c> also presses while the button is visible, whichever control has the focus. Use it for
/// the button that leaves a screen, such as Back, Cancel or Resume. If several are visible, the last one in the tree is
/// pressed, so put an overlay after what it covers.
/// </summary>
[GlobalClass]
public partial class CancelButton : Button
{
    // The button can't have a shortcut for this, because Godot doesn't match shortcuts against the InputEventActions that
    // GameInput sends.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && !Disabled && @event.IsActionPressed("ui_cancel"))
        {
            // Handled first, because the press can hide this button and show another.
            GetViewport().SetInputAsHandled();
            EmitSignal(BaseButton.SignalName.Pressed);
        }
    }
}
