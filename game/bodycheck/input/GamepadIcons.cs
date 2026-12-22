using Godot;

namespace BodyCheck.Input;

/// <summary>The icons of one family of gamepads, in an <see cref="InputIcons"/>.</summary>
[GlobalClass]
public partial class GamepadIcons : Resource
{
    /// <summary>
    /// The icon of each button. Godot names a button by its position on an Xbox controller, and the icon shows the label
    /// that this family has at that position. So on a Nintendo controller, the icon of <see cref="JoyButton.A"/>, the
    /// bottom button, shows a B.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<JoyButton, Texture2D> Buttons { get; set; } = new();

    /// <summary>The icon of each axis's negative direction, which is left or up for a stick.</summary>
    [Export]
    public Godot.Collections.Dictionary<JoyAxis, Texture2D> NegativeAxes { get; set; } = new();

    /// <summary>
    /// The icon of each axis's positive direction, which is right or down for a stick, and pressed for a trigger.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<JoyAxis, Texture2D> PositiveAxes { get; set; } = new();
}
