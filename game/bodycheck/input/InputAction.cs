using System.Collections.Generic;
using System.Linq;

using Godot;

namespace BodyCheck.Input;

/// <summary>
/// One action of an <see cref="InputContext"/>, as it stands on the current physics tick. Get one from
/// <see cref="InputContext.Action"/>, and read it in a physics tick: <see cref="GameInput"/> updates it at the start of
/// each tick, so it holds the same values for the whole tick.
/// </summary>
/// <remarks>
/// A button reads as released while its context is disabled. When the context is enabled, a button that is already
/// pressed reads as released until it is released, so that a press made in another mode doesn't act in this one. An
/// axis has no such rule, so a direction that is held when its context is enabled counts at once.
/// </remarks>
public sealed class InputAction
{
    /// <summary>The <c>GUIDEMappingContext</c> that contains the action.</summary>
    private readonly Resource _context;
    /// <summary>The <c>GUIDEActionMapping</c>, which binds the default inputs to the action.</summary>
    private readonly GodotObject _mapping;
    /// <summary>The <c>GUIDEAction</c> that G.U.I.D.E evaluates.</summary>
    private readonly GodotObject _action;
    /// <summary>
    /// Whether the button must be released before it reads as pressed. It is set when the context is enabled, and it is
    /// cleared on the first tick that the button isn't pressed.
    /// </summary>
    private bool _awaitingRelease;

    internal InputAction(Resource context, GodotObject mapping)
    {
        _context = context;
        _mapping = mapping;
        _action = mapping.Get("action").AsGodotObject();
        Name = _action.Get("name").AsString();
        // G.U.I.D.E's value type 0 is a button, which it calls BOOL.
        IsButton = _action.Get("action_value_type").AsInt32() == 0;
    }

    /// <summary>The action's name in its context's resource.</summary>
    public string Name { get; }

    /// <summary>Whether the action is a button, which is pressed or not, rather than an axis.</summary>
    public bool IsButton { get; }

    /// <summary>
    /// The <c>GUIDEInput</c>s that are bound to the action, in the order of its context's resource. An input that the
    /// player has remapped takes the place of the default.
    /// </summary>
    internal IEnumerable<GodotObject> Inputs => Bindings.Select(binding => binding.Input);

    /// <summary>The <see cref="Inputs"/>, each with its <c>GUIDEInputMapping</c>.</summary>
    private IEnumerable<(GodotObject Mapping, GodotObject Input)> Bindings =>
        _mapping.Get("input_mappings").AsGodotArray<GodotObject>().Select((mapping, index) =>
            (mapping, Remapping.InputAt(_context, _action, index, mapping.Get("input").AsGodotObject())));

    /// <summary>
    /// The size of the dead zone of each stick axis and trigger that is bound to the action, from 0 to 1.
    /// </summary>
    internal IEnumerable<(JoyAxis Axis, float Size)> DeadZones
    {
        get
        {
            foreach ((GodotObject mapping, GodotObject input) in Bindings)
            {
                // A direction has a threshold of its own. An axis has a dead zone only if a modifier gives it one.
                switch (GuideAddon.ClassOf(input))
                {
                    case "GUIDEInputJoyDirection":
                        yield return (input.Get("axis").As<JoyAxis>(), input.Get("actuation_threshold").AsSingle());
                        break;
                    case "GUIDEInputJoyAxis1D":
                        yield return (
                            input.Get("axis").As<JoyAxis>(),
                            mapping.Get("modifiers").AsGodotArray<GodotObject>()
                                .Where(modifier => GuideAddon.ClassOf(modifier) == "GUIDEModifierDeadzone")
                                .Select(modifier => modifier.Get("lower_threshold").AsSingle())
                                .FirstOrDefault());
                        break;
                }
            }
        }
    }

    /// <summary>Whether the button is pressed. For an axis, whether its value is not zero.</summary>
    public bool Held { get; private set; }

    /// <summary>Whether <see cref="Held"/> became true on this tick.</summary>
    public bool JustPressed { get; private set; }

    /// <summary>Whether <see cref="Held"/> became false on this tick.</summary>
    public bool JustReleased { get; private set; }

    /// <summary>
    /// The axis's value, from -1 to 1 when one input is used, and 0 when nothing is pressed. Inputs that are used
    /// together add up, so clamp the value where that matters. For a button, it is 1 while <see cref="Held"/>, and 0
    /// otherwise.
    /// </summary>
    public float Value { get; private set; }

    /// <summary>Makes a pressed button read as released until it is released. Does nothing for an axis.</summary>
    internal void AwaitRelease() => _awaitingRelease = IsButton;

    /// <summary>
    /// Makes a button that was just pressed read as if it hadn't been, until it is released and pressed again.
    /// </summary>
    internal void IgnorePress()
    {
        AwaitRelease();
        Held = false;
        JustPressed = false;
        Value = 0;
    }

    /// <summary>Reads the action's value from G.U.I.D.E, which has just evaluated it.</summary>
    /// <param name="enabled">
    /// Whether the action's context is enabled. A disabled context's actions read as zero.
    /// </param>
    internal void Update(bool enabled)
    {
        bool wasHeld = Held;
        if (IsButton)
        {
            bool pressed = enabled && _action.Get("value_bool").AsBool();
            if (!pressed)
            {
                _awaitingRelease = false;
            }
            Held = pressed && !_awaitingRelease;
            Value = Held ? 1 : 0;
        }
        else
        {
            Value = enabled ? _action.Get("value_axis_1d").AsSingle() : 0;
            Held = Value != 0;
        }
        JustPressed = Held && !wasHeld;
        JustReleased = !Held && wasHeld;
    }
}
