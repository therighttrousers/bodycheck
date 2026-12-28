using BodyCheck.Input;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// An overlay that covers the screen while the game waits for the player to press an input to bind, which is the root of
/// <c>assets/menus/binding_overlay.tscn</c>. It asks for a key or a button, and shows which input cancels. It only
/// shows this: whatever opens it waits for the input, and hides it.
/// </summary>
/// <remarks>
/// The scene must contain a control with the unique name <c>KeyboardMessage</c> and one with the unique name
/// <c>GamepadMessage</c>, of which the overlay shows one, and an <see cref="ActionPrompt"/> with the unique name
/// <c>CancelPrompt</c>. The rest of its layout is free to change.
/// </remarks>
public partial class BindingOverlay : CanvasLayer
{
    public override void _Ready() => Layer = (int)CanvasRole.Modal;

    /// <summary>
    /// Supplies the game's input, whose bindings decide which input the overlay shows for cancelling. Call it once, when
    /// the overlay is ready. <paramref name="input"/> must last as long as the overlay.
    /// </summary>
    public void UseInput(GameInput input) =>
        GetNode<ActionPrompt>("%CancelPrompt").ShowInputOf(input.Modes.Action("menu"), input.Icons);

    /// <summary>Shows the overlay, which asks for an input of <paramref name="device"/>.</summary>
    public void Open(InputDevice device)
    {
        GetNode<Control>("%KeyboardMessage").Visible = device == InputDevice.Keyboard;
        GetNode<Control>("%GamepadMessage").Visible = device == InputDevice.Gamepad;
        // Set each time, so that it follows the locale.
        // TRANSLATORS: Shown beside a key's or a button's icon while the player chooses a new input for an action.
        GetNode<ActionPrompt>("%CancelPrompt").TextLabel.Text = Translatable.Translate("Cancel", "binding prompt");
        Visible = true;
    }
}
