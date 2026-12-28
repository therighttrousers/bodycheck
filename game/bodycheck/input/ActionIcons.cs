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
    /// The family of the gamepad that the player used last, one of G.U.I.D.E's <c>ControllerType</c>s, or null if the
    /// player used the keyboard last. It is the family and not the gamepad's device ID, so that the icons stay the same
    /// if the gamepad disconnects. It is static so that the icons don't go back to the keyboard's when a new scene brings
    /// a new <see cref="GameInput"/>.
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
    public Texture2D? Of(InputAction action) => action.Inputs.Select(IconOf).FirstOrDefault(icon => icon is not null);

    /// <summary>
    /// Notes which device <paramref name="event"/> came from, if it shows that the player used one. A stick or a trigger
    /// counts as used once it is far enough from its centre to do something in one of the contexts, enabled or not.
    /// </summary>
    internal void Observe(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true }:
                Use(null);
                break;
            case InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion motion when IsOutsideDeadZone(motion):
                Use(FamilyOf(@event.Device));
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

    private void Use(int? gamepadFamily)
    {
        if (gamepadFamily != _gamepadFamily)
        {
            _gamepadFamily = gamepadFamily;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Returns the icon of a <c>GUIDEInput</c>, or null if it isn't on the device used last or has no icon.
    /// </summary>
    private Texture2D? IconOf(GodotObject input)
    {
        string type = InputAction.GuideClassOf(input);
        if (_gamepadFamily is not int family)
        {
            return type == "GUIDEInputKey" ? _table.Keys.GetValueOrDefault(input.Get("key").As<Key>()) : null;
        }

        GamepadIcons icons = family switch
        {
            2 => _table.Nintendo,
            3 => _table.Sony,
            4 => _table.SteamDeck,
            // Godot names an unrecognised gamepad's buttons by their positions on an Xbox controller.
            _ => _table.Microsoft,
        };
        switch (type)
        {
            case "GUIDEInputJoyButton":
                return icons.Buttons.GetValueOrDefault(input.Get("button").As<JoyButton>());
            case "UiJoyButton":
                return icons.Buttons.GetValueOrDefault(
                    _uiJoyButton.Call("button_for", input.Get("role"), family).As<JoyButton>());
            case "GUIDEInputJoyDirection":
                // G.U.I.D.E's direction 0 is positive.
                var directions = input.Get("direction").AsInt32() == 0 ? icons.PositiveAxes : icons.NegativeAxes;
                return directions.GetValueOrDefault(input.Get("axis").As<JoyAxis>());
            default:
                return null;
        }
    }
}
