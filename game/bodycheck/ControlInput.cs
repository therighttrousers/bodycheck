using System;

using Godot;

namespace BodyCheck;

/// <summary>A kind of device, each of which has bindings of its own.</summary>
public enum InputDevice
{
    Keyboard,
    Gamepad,
}

/// <summary>
/// An input that the player can bind to a <see cref="RemappableAction"/>: a key, or a button or a trigger of a gamepad.
/// Two are equal if they are the same input. The direction of a stick isn't one.
/// </summary>
public abstract record ControlInput
{
    /// <summary>How far a trigger must be pressed for <see cref="From(InputEvent)"/> to count it, from 0 to 1.</summary>
    private const float TriggerPress = 0.5f;

    /// <summary>
    /// How far a bound trigger must be pressed to act, from 0 to 1. It is what the default bindings use, so that a
    /// trigger feels the same whichever action it is bound to.
    /// </summary>
    private const float TriggerThreshold = 0.2f;

    // Private, so that the records below are the only kinds.
    private ControlInput() { }

    /// <summary>A key, by its position on a keyboard with the US layout.</summary>
    public sealed record KeyInput(Key Key) : ControlInput;

    /// <summary>A gamepad's button, by its position on an Xbox controller.</summary>
    public sealed record ButtonInput(JoyButton Button) : ControlInput;

    /// <summary>A gamepad's trigger, which is one of the two trigger axes.</summary>
    public sealed record TriggerInput(JoyAxis Axis) : ControlInput;

    public InputDevice Device => this is KeyInput ? InputDevice.Keyboard : InputDevice.Gamepad;

    /// <summary>
    /// The input's name in Godot, such as <c>Space</c> or <c>TriggerRight</c>. It is unique among the inputs of its
    /// <see cref="Device"/>, but a key and a button can have the same name.
    /// </summary>
    public string Name => this switch
    {
        KeyInput input => input.Key.ToString(),
        ButtonInput input => input.Button.ToString(),
        TriggerInput input => input.Axis.ToString(),
        _ => throw new InvalidOperationException($"{GetType()} has no name."),
    };

    /// <summary>
    /// Returns the input of <paramref name="device"/> whose <see cref="Name"/> is <paramref name="name"/>, or null if
    /// there is none.
    /// </summary>
    public static ControlInput? Parse(InputDevice device, string name)
    {
        // Enum.TryParse also accepts numbers, which aren't names.
        static bool TryParse<T>(string name, out T value) where T : struct, Enum =>
            Enum.TryParse(name, out value) && value.ToString() == name;

        if (device == InputDevice.Keyboard)
        {
            return TryParse(name, out Key key) && key != Key.None ? new KeyInput(key) : null;
        }
        if (TryParse(name, out JoyButton button))
        {
            return button is not (JoyButton.Invalid or JoyButton.Max) ? new ButtonInput(button) : null;
        }
        return TryParse(name, out JoyAxis axis) && IsTrigger(axis) ? new TriggerInput(axis) : null;
    }

    /// <summary>
    /// Returns the input that <paramref name="event"/> presses, or null if it doesn't press one. A key that repeats
    /// while it is held isn't pressed again.
    /// </summary>
    public static ControlInput? From(InputEvent @event) => @event switch
    {
        InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: not Key.None } key =>
            new KeyInput(key.PhysicalKeycode),
        InputEventJoypadButton { Pressed: true } button => new ButtonInput(button.ButtonIndex),
        InputEventJoypadMotion { AxisValue: > TriggerPress } motion when IsTrigger(motion.Axis) =>
            new TriggerInput(motion.Axis),
        _ => null,
    };

    /// <summary>
    /// Returns the input that a <c>GUIDEInput</c> reads, ignoring its modifier keys, or null if it reads something else,
    /// such as a stick.
    /// </summary>
    internal static ControlInput? From(GodotObject guideInput) => GuideAddon.ClassOf(guideInput) switch
    {
        "GUIDEInputKey" => new KeyInput(guideInput.Get("key").As<Key>()),
        "GUIDEInputJoyButton" => new ButtonInput(guideInput.Get("button").As<JoyButton>()),
        "GUIDEInputJoyDirection" when guideInput.Get("axis").As<JoyAxis>() is var axis && IsTrigger(axis) =>
            new TriggerInput(axis),
        _ => null,
    };

    /// <summary>Returns a new <c>GUIDEInput</c> that reads this input on any gamepad, or on the keyboard.</summary>
    internal GodotObject ToGuideInput()
    {
        GodotObject guideInput;
        switch (this)
        {
            case KeyInput input:
                guideInput = GuideAddon.New("inputs/guide_input_key.gd");
                guideInput.Set("key", (long)input.Key);
                return guideInput;
            case ButtonInput input:
                guideInput = GuideAddon.New("inputs/guide_input_joy_button.gd");
                guideInput.Set("button", (long)input.Button);
                return guideInput;
            case TriggerInput input:
                guideInput = GuideAddon.New("inputs/guide_input_joy_direction.gd");
                guideInput.Set("axis", (long)input.Axis);
                guideInput.Set("actuation_threshold", TriggerThreshold);
                return guideInput;
            default:
                throw new InvalidOperationException($"G.U.I.D.E has no input for {GetType()}.");
        }
    }

    private static bool IsTrigger(JoyAxis axis) => axis is JoyAxis.TriggerLeft or JoyAxis.TriggerRight;
}
