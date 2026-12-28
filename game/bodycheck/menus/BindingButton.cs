using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A button that shows the input bound to one action on one device, as the input's icon. A <see cref="ControlsMenu"/>
/// finds each one inside it, sets its icon, and lets the player choose another input when it is pressed. Use one for
/// each binding that the player can change.
/// </summary>
[GlobalClass]
public partial class BindingButton : Button
{
    /// <summary>The action whose input the button shows.</summary>
    [Export]
    public RemappableAction Action { get; set; }

    /// <summary>The device whose input the button shows.</summary>
    [Export]
    public InputDevice Device { get; set; }
}
