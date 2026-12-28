using System;
using System.Collections.Generic;
using System.Linq;

using Godot;

namespace BodyCheck.Input;

/// <summary>
/// The icons that show the player which input to use for each action, on the device that the player used last. Get the
/// game's from <see cref="GameInput.Icons"/>. Use it wherever the interface names an action's input, and look the icon
/// up again whenever <see cref="Changed"/> is raised.
/// </summary>
public sealed class ActionIcons
{
    /// <summary>
    /// The device that the player used last. It is static, as <see cref="_gamepadFamily"/> is, so that the icons don't go
    /// back to the keyboard's when a new scene brings a new <see cref="GameInput"/>.
    /// </summary>
    private static InputDevice _device = InputDevice.Keyboard;

    /// <summary>
    /// The family of the gamepad that the player used last, one of G.U.I.D.E's <c>ControllerType</c>s, or null if the
    /// player hasn't used one. It is the family and not the gamepad's device ID, so that the icons stay the same if the
    /// gamepad disconnects.
    /// </summary>
    private static int? _gamepadFamily;

    private readonly InputIcons _table = GD.Load<InputIcons>(InputIcons.Path);
    private readonly GDScript _uiJoyButton = GD.Load<GDScript>("res://bodycheck/input/ui_joy_button.gd");

    private readonly IReadOnlyList<InputContext> _contexts;
    /// <summary>
    /// How far from its centre each bound stick axis or trigger must be to do anything, or null if the bindings may have
    /// changed since it was made. Sticks send many events, and reading the bindings for each would be slow.
    /// </summary>
    private Dictionary<JoyAxis, float>? _deadZones;

    /// <param name="contexts">
    /// The contexts whose bindings decide how far a stick or a trigger must move to count as used.
    /// </param>
    internal ActionIcons(IReadOnlyList<InputContext> contexts) => _contexts = contexts;

    /// <summary>Raised when the icon of any action may have changed.</summary>
    public event Action? Changed;

    /// <summary>
    /// Returns the icon of the first input bound to <paramref name="action"/> that is on the device used last and has an
    /// icon, or null if there is none.
    /// </summary>
    public Texture2D? Of(InputAction action) =>
        action.Inputs.Select(ToControlInput)
            .Where(input => input?.Device == _device)
            .Select(input => Of(input!))
            .FirstOrDefault(icon => icon is not null);

    /// <summary>
    /// Returns the icon of <paramref name="input"/>, whichever device the player used last, or null if it has none. A
    /// gamepad's icon is for the gamepad used last, or for the first one connected if the player hasn't used one.
    /// </summary>
    public Texture2D? Of(ControlInput input) => input switch
    {
        ControlInput.KeyInput key => _table.Keys.GetValueOrDefault(key.Key),
        ControlInput.ButtonInput button => Gamepad.Buttons.GetValueOrDefault(button.Button),
        ControlInput.TriggerInput trigger => Gamepad.PositiveAxes.GetValueOrDefault(trigger.Axis),
        _ => null,
    };

    /// <summary>
    /// Notes which device <paramref name="event"/> came from, if it shows that the player used one. A stick or a trigger
    /// counts as used once it is far enough from its centre to do something in one of the contexts, enabled or not.
    /// </summary>
    internal void Observe(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true }:
                Use(InputDevice.Keyboard, _gamepadFamily);
                break;
            case InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion motion when IsOutsideDeadZone(motion):
                Use(InputDevice.Gamepad, FamilyOf(@event.Device));
                break;
        }
    }

    /// <summary>Reads the bindings again, and raises <see cref="Changed"/>. Call this when the bindings change.</summary>
    internal void UpdateBindings()
    {
        _deadZones = null;
        Changed?.Invoke();
    }

    private bool IsOutsideDeadZone(InputEventJoypadMotion motion)
    {
        _deadZones ??= _contexts
            .SelectMany(context => context.Actions)
            .SelectMany(action => action.DeadZones)
            .GroupBy(zone => zone.Axis, zone => zone.Size)
            .ToDictionary(sizes => sizes.Key, sizes => sizes.Min());
        return _deadZones.TryGetValue(motion.Axis, out float size) && Math.Abs(motion.AxisValue) > size;
    }

    /// <summary>Returns the family of the gamepad with the ID <paramref name="device"/>.</summary>
    private int FamilyOf(int device) =>
        // G.U.I.D.E finds a gamepad by its index among those connected, not by its device ID.
        _uiJoyButton.Call("controller_type", Godot.Input.GetConnectedJoypads().IndexOf(device)).AsInt32();

    private void Use(InputDevice device, int? gamepadFamily)
    {
        if (device != _device || gamepadFamily != _gamepadFamily)
        {
            _device = device;
            _gamepadFamily = gamepadFamily;
            Changed?.Invoke();
        }
    }

    /// <summary>The family of the gamepad whose icons to show.</summary>
    private int GamepadFamily => _gamepadFamily ?? FamilyOf(Godot.Input.GetConnectedJoypads().FirstOrDefault());

    private GamepadIcons Gamepad => GamepadFamily switch
    {
        2 => _table.Nintendo,
        3 => _table.Sony,
        4 => _table.SteamDeck,
        // Godot names an unrecognised gamepad's buttons by their positions on an Xbox controller.
        _ => _table.Microsoft,
    };

    /// <summary>
    /// Returns the input that a <c>GUIDEInput</c> reads, on the gamepad whose icons are shown, or null if it is a stick.
    /// </summary>
    private ControlInput? ToControlInput(GodotObject guideInput) => GuideAddon.ClassOf(guideInput) == "UiJoyButton"
        ? new ControlInput.ButtonInput(
            _uiJoyButton.Call("button_for", guideInput.Get("role"), GamepadFamily).As<JoyButton>())
        : ControlInput.From(guideInput);
}
