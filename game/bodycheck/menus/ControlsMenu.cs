using System.Linq;

using BodyCheck.Input;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The options screen's tab for the controls. It shows the input bound to each action, lets the player choose others,
/// and restores one device's defaults at a time. Call <see cref="UseInput"/> once it is ready.
/// </summary>
/// <remarks>
/// It must contain a <see cref="DropDown"/> with the unique name <c>MoveStick</c>, whose items are the values of
/// <see cref="Stick"/> in order, buttons with the unique names <c>ResetKeyboard</c> and <c>ResetGamepad</c>, and a
/// <see cref="BindingOverlay"/> with the unique name <c>BindingOverlay</c>. It can contain any number of
/// <see cref="BindingButton"/>s, in any layout.
/// </remarks>
[GlobalClass]
public partial class ControlsMenu : MarginContainer
{
    private DropDown _moveStick = null!;
    private BindingOverlay _overlay = null!;
    private BindingButton[] _buttons = [];

    public override void _Ready()
    {
        _moveStick = GetNode<DropDown>("%MoveStick");
        _overlay = GetNode<BindingOverlay>("%BindingOverlay");
        _overlay.Visible = false;
        _buttons = [.. FindChildren("*", owned: false).OfType<BindingButton>()];
    }

    /// <summary>
    /// Supplies the game's input, whose bindings the menu shows and changes. Call it once. <paramref name="input"/> must
    /// last as long as the menu.
    /// </summary>
    public void UseInput(GameInput input)
    {
        void ShowBindings()
        {
            foreach (BindingButton button in _buttons)
            {
                button.Icon = input.Icons.Of(Remapping.InputOf(button.Action, button.Device));
            }
            _moveStick.Select((int)Remapping.MoveStick);
        }

        foreach (BindingButton button in _buttons)
        {
            button.Pressed += () => ChooseInput(input, button);
        }
        _moveStick.ItemSelected += index =>
        {
            Remapping.MoveStick = (Stick)index;
            UserState.Current.RequestSave();
        };
        GetNode<Button>("%ResetKeyboard").Pressed += () => Reset(InputDevice.Keyboard);
        GetNode<Button>("%ResetGamepad").Pressed += () => Reset(InputDevice.Gamepad);
        _overlay.UseInput(input);

        // Raised when a binding changes, whatever changes it, and when the player uses another family of gamepad.
        input.Icons.Changed += ShowBindings;
        ShowBindings();
    }

    private static void Reset(InputDevice device)
    {
        Remapping.RestoreDefaults(device);
        UserState.Current.RequestSave();
    }

    /// <summary>Waits for the player to press an input, and binds it to the button's action.</summary>
    private void ChooseInput(GameInput input, BindingButton button)
    {
        _overlay.Open(button.Device);
        input.ListenForInput(button.Device, chosen =>
        {
            _overlay.Visible = false;
            if (chosen is not null)
            {
                Remapping.Bind(button.Action, chosen);
                UserState.Current.RequestSave();
            }
        });
    }
}
