using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

using BodyCheck.Core;

using Godot;

namespace BodyCheck;

/// <summary>
/// Something that the player does with one key, and with one button or trigger, both of which the player can choose. By
/// default, the four directions are the gamepad's D-pad. The <see cref="Remapping.MoveStick"/> moves the player too.
/// </summary>
/// <remarks>The names are in the user's file, so never rename one after a release, or remove one.</remarks>
[JsonConverter(typeof(StrictEnumConverter<RemappableAction>))]
public enum RemappableAction
{
    MoveLeft,
    MoveRight,
    MoveUp,
    MoveDown,
    Jump,
    Phase,
    Spawn,
    Cross,
    Interact,
    Map,
}

/// <summary>One of a gamepad's analog sticks.</summary>
/// <remarks>The names are in the user's file, so never rename one after a release.</remarks>
[JsonConverter(typeof(StrictEnumConverter<Stick>))]
public enum Stick
{
    Left,
    Right,
}

/// <summary>
/// Reads and changes which inputs the player has bound to the actions. Use it wherever a binding is shown, changed,
/// saved or restored. No two actions share an input of the same device, and every action always has one.
/// </summary>
/// <remarks>
/// The bindings are in the input contexts' loaded resources, so a change applies to whatever reads those. Call
/// <c>UserState.RequestSave</c> after a change that the player makes.
/// </remarks>
public static class Remapping
{
    /// <summary>
    /// The contexts that contain the actions that the player can remap. They must stay referenced, because an unloaded
    /// resource loses the player's bindings.
    /// </summary>
    private static readonly Resource[] Contexts =
        [GD.Load<Resource>("res://assets/input/play.tres"), GD.Load<Resource>("res://assets/input/modes.tres")];

    /// <summary>The binding of each action on each device.</summary>
    private static readonly Dictionary<(RemappableAction Action, InputDevice Device), Binding> Bindings = (
        from action in Enum.GetValues<RemappableAction>()
        from device in Enum.GetValues<InputDevice>()
        select (action, device)).ToDictionary(key => key, key => Find(key.action, key.device));

    private static readonly Binding MoveStickX = FindStick("move_x");
    private static readonly Binding MoveStickY = FindStick("move_y");
    private static readonly Binding LookStickY = FindStick("look_y");

    /// <summary>
    /// Returns the input of <paramref name="device"/> that is bound to <paramref name="action"/>. For a direction on a
    /// gamepad, that is its button or trigger, not the <see cref="MoveStick"/>.
    /// </summary>
    public static ControlInput InputOf(RemappableAction action, InputDevice device) =>
        ControlInput.From(Bindings[(action, device)].Input)!;

    /// <summary>
    /// Binds <paramref name="input"/> to <paramref name="action"/>, in place of the action's input of the same device.
    /// If the input is another action's, the two actions swap inputs.
    /// </summary>
    public static void Bind(RemappableAction action, ControlInput input)
    {
        InputDevice device = input.Device;
        ControlInput previous = InputOf(action, device);
        foreach (RemappableAction other in Enum.GetValues<RemappableAction>())
        {
            if (other != action && InputOf(other, device) == input)
            {
                Set(Bindings[(other, device)], previous);
            }
        }
        Set(Bindings[(action, device)], input);
        Apply();
    }

    /// <summary>
    /// The stick that moves the player, as well as the inputs that are bound to the directions. Changing it also changes
    /// <see cref="LookStick"/>, which is always the other stick.
    /// </summary>
    public static Stick MoveStick
    {
        get => MoveStickX.Input.Get("axis").As<JoyAxis>() == JoyAxis.RightX ? Stick.Right : Stick.Left;
        set
        {
            bool right = value == Stick.Right;
            SetAxis(MoveStickX, right ? JoyAxis.RightX : JoyAxis.LeftX);
            SetAxis(MoveStickY, right ? JoyAxis.RightY : JoyAxis.LeftY);
            SetAxis(LookStickY, right ? JoyAxis.LeftY : JoyAxis.RightY);
            Apply();
        }
    }

    /// <summary>The stick that looks up and down, which is the one that doesn't move the player.</summary>
    public static Stick LookStick => MoveStick == Stick.Left ? Stick.Right : Stick.Left;

    /// <summary>
    /// Restores the default binding of every action on <paramref name="device"/>, and for a gamepad, the default sticks.
    /// </summary>
    public static void RestoreDefaults(InputDevice device)
    {
        SetChanges(device, []);
        if (device == InputDevice.Gamepad)
        {
            MoveStick = Stick.Left;
        }
    }

    /// <summary>
    /// Returns the name of the input of <paramref name="device"/> that is bound to each action, for the actions whose
    /// input isn't the default. <see cref="SetChanges"/> restores them.
    /// </summary>
    public static Dictionary<RemappableAction, string> GetChanges(InputDevice device)
    {
        var changes = new Dictionary<RemappableAction, string>();
        foreach (RemappableAction action in Enum.GetValues<RemappableAction>())
        {
            ControlInput input = InputOf(action, device);
            if (input != ControlInput.From(Bindings[(action, device)].Default))
            {
                changes[action] = input.Name;
            }
        }
        return changes;
    }

    /// <summary>
    /// Whether <paramref name="changes"/> can be passed to <see cref="SetChanges"/>: each name is that of an input of
    /// <paramref name="device"/>.
    /// </summary>
    public static bool AreValid(InputDevice device, Dictionary<RemappableAction, string> changes) =>
        changes.Values.All(name => ControlInput.Parse(device, name) is not null);

    /// <summary>
    /// Restores the default bindings of <paramref name="device"/>, and then binds the inputs that
    /// <paramref name="changes"/> names. An action whose default has since become another action's input gets that
    /// action's input instead, so the inputs stay unique when a new version of the game changes the defaults.
    /// </summary>
    public static void SetChanges(InputDevice device, Dictionary<RemappableAction, string> changes)
    {
        foreach (RemappableAction action in Enum.GetValues<RemappableAction>())
        {
            Binding binding = Bindings[(action, device)];
            binding.Input = binding.Default;
        }
        // Binding them in turn restores any set of changes exactly. A bind changes only its own action and the one that
        // it swaps with, and an action that is already bound isn't swapped, because the names are unique.
        foreach ((RemappableAction action, string name) in changes)
        {
            Bind(action, ControlInput.Parse(device, name)!);
        }
        Apply();
    }

    /// <summary>A place in a context where an input is bound.</summary>
    /// <param name="Mapping">The <c>GUIDEInputMapping</c> in the context's resource.</param>
    /// <param name="Default">The <c>GUIDEInput</c> that the resource binds.</param>
    private sealed record Binding(GodotObject Mapping, GodotObject Default)
    {
        /// <summary>
        /// The <c>GUIDEInput</c> that is bound now. Set another to change it, and never change the object, because
        /// G.U.I.D.E also uses it. Call <see cref="Apply"/> after changing it.
        /// </summary>
        public GodotObject Input
        {
            get => Mapping.Get("input").AsGodotObject();
            set => Mapping.Set("input", value);
        }
    }

    /// <summary>Makes G.U.I.D.E read the changed bindings, in the contexts that are enabled.</summary>
    private static void Apply()
    {
        // Enabling an enabled context makes G.U.I.D.E compare its bindings with the resource's. Doing so in the same
        // order preserves which context takes precedence.
        Node guide = GuideAddon.Autoload;
        foreach (Variant context in guide.Call("get_enabled_mapping_contexts").AsGodotArray())
        {
            guide.Call("enable_mapping_context", context);
        }
    }

    private static void Set(Binding binding, ControlInput input)
    {
        GodotObject guideInput = input.ToGuideInput();
        if (input is ControlInput.KeyInput)
        {
            // Whether other modifiers may be pressed depends on the action, not on the key: Alt+Tab must not open the map.
            guideInput.Set("allow_additional_modifiers", binding.Default.Get("allow_additional_modifiers"));
        }
        binding.Input = guideInput;
    }

    private static void SetAxis(Binding binding, JoyAxis axis)
    {
        GodotObject guideInput = GuideAddon.New("inputs/guide_input_joy_axis_1d.gd");
        guideInput.Set("axis", (long)axis);
        binding.Input = guideInput;
    }

    /// <summary>Returns where the action's input of a device is bound.</summary>
    private static Binding Find(RemappableAction action, InputDevice device)
    {
        // The directions of an axis are its first and second keys, and its first and second buttons.
        (string name, int index) = action switch
        {
            RemappableAction.MoveLeft => ("move_x", 0),
            RemappableAction.MoveRight => ("move_x", 1),
            RemappableAction.MoveUp => ("move_y", 0),
            RemappableAction.MoveDown => ("move_y", 1),
            RemappableAction.Jump => ("jump", 0),
            RemappableAction.Phase => ("phase", 0),
            RemappableAction.Spawn => ("spawn", 0),
            RemappableAction.Cross => ("cross", 0),
            RemappableAction.Interact => ("interact", 0),
            RemappableAction.Map => ("map", 0),
        };
        return FindAll(name).Where(binding => ControlInput.From(binding.Default)?.Device == device).ElementAt(index);
    }

    /// <summary>Returns where a stick's axis is bound to the action named <paramref name="action"/>.</summary>
    private static Binding FindStick(string action) =>
        FindAll(action).Single(binding => GuideAddon.ClassOf(binding.Default) == "GUIDEInputJoyAxis1D");

    /// <summary>Returns every binding of the action named <paramref name="action"/>, in its context's order.</summary>
    private static IEnumerable<Binding> FindAll(string action) =>
        from context in Contexts
        from actionMapping in context.Get("mappings").AsGodotArray<GodotObject>()
        where actionMapping.Get("action").AsGodotObject().Get("name").AsString() == action
        from mapping in actionMapping.Get("input_mappings").AsGodotArray<GodotObject>()
        select new Binding(mapping, mapping.Get("input").AsGodotObject());
}
