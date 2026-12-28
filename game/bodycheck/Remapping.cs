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
/// G.U.I.D.E stores the bindings, as changes to those in the input contexts' resources, so a change applies at once. Call
/// <c>UserState.RequestSave</c> after a change that the player makes.
/// </remarks>
public static class Remapping
{
    /// <summary>The contexts that contain the actions that the player can remap.</summary>
    private static readonly string[] ContextPaths = ["res://assets/input/play.tres", "res://assets/input/modes.tres"];

    /// <summary>
    /// Returns the input of <paramref name="device"/> that is bound to <paramref name="action"/>. For a direction on a
    /// gamepad, that is its button or trigger, not the <see cref="MoveStick"/>.
    /// </summary>
    public static ControlInput InputOf(RemappableAction action, InputDevice device) =>
        ControlInput.From(InputAt(Find(action, device)))!;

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
                Set(Find(other, device), previous);
            }
        }
        Set(Find(action, device), input);
        Apply();
    }

    /// <summary>The stick that moves the player, as well as the inputs that are bound to the directions.</summary>
    public static Stick MoveStick
    {
        get => InputAt(FindStick("move_x")).Get("axis").As<JoyAxis>() == JoyAxis.RightX ? Stick.Right : Stick.Left;
        set
        {
            bool right = value == Stick.Right;
            SetAxis(FindStick("move_x"), right ? JoyAxis.RightX : JoyAxis.LeftX);
            SetAxis(FindStick("move_y"), right ? JoyAxis.RightY : JoyAxis.LeftY);
            Apply();
        }
    }

    /// <summary>
    /// Restores the default binding of every action on <paramref name="device"/>, and for a gamepad, the default stick.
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
            if (input != ControlInput.From(Find(action, device).Default))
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
            Binding binding = Find(action, device);
            Set(binding, ControlInput.From(binding.Default)!);
        }
        // Binding them in turn restores any set of changes exactly. A bind changes only its own action and the one that
        // it swaps with, and an action that is already bound isn't swapped, because the names are unique.
        foreach ((RemappableAction action, string name) in changes)
        {
            Bind(action, ControlInput.Parse(device, name)!);
        }
        Apply();
    }

    /// <summary>
    /// Returns the <c>GUIDEInput</c> that is bound at <paramref name="index"/> in an action's list in a context: the
    /// player's, or <paramref name="defaultInput"/> if the player hasn't changed it.
    /// </summary>
    internal static GodotObject InputAt(Resource context, GodotObject action, int index, GodotObject defaultInput) =>
        Changes.TryGetValue(context, out Variant actions)
        && actions.AsGodotDictionary().TryGetValue(action, out Variant inputs)
        && inputs.AsGodotDictionary().TryGetValue(index, out Variant input)
            ? input.AsGodotObject()
            : defaultInput;

    /// <summary>
    /// One place in the contexts' resources where an input is bound, which is how G.U.I.D.E identifies a binding.
    /// </summary>
    /// <param name="Context">The <c>GUIDEMappingContext</c>.</param>
    /// <param name="Action">The <c>GUIDEAction</c>.</param>
    /// <param name="Index">The input's index in the action's list.</param>
    /// <param name="Default">The <c>GUIDEInput</c> in the resource.</param>
    private readonly record struct Binding(Resource Context, GodotObject Action, int Index, GodotObject Default);

    private static GodotObject InputAt(Binding binding) =>
        InputAt(binding.Context, binding.Action, binding.Index, binding.Default);

    /// <summary>
    /// The inputs that aren't the resources': a dictionary from each context to one from each action to one from each
    /// index to its <c>GUIDEInput</c>. Call <see cref="Apply"/> after changing them.
    /// </summary>
    private static Godot.Collections.Dictionary Changes
    {
        get
        {
            // set_remapping_config fails until the autoload is ready, and the user's settings are restored before that.
            // So this sets the variable that it sets, and Apply does the rest of its work.
            Node guide = GuideAddon.Autoload;
            if (guide.Get("_active_remapping_config").AsGodotObject() is not GodotObject config)
            {
                config = GuideAddon.New("remapping/guide_remapping_config.gd");
                guide.Set("_active_remapping_config", config);
            }
            return config.Get("remapped_inputs").AsGodotDictionary();
        }
    }

    /// <summary>Makes G.U.I.D.E read the changed bindings, in the contexts that are enabled.</summary>
    private static void Apply()
    {
        // G.U.I.D.E keeps an enabled context's bindings if they equal the resource's, even if a remapping changes them,
        // so each context must be disabled. Enabling them in the same order preserves which one takes precedence.
        Node guide = GuideAddon.Autoload;
        Godot.Collections.Array contexts = guide.Call("get_enabled_mapping_contexts").AsGodotArray();
        foreach (Variant context in contexts)
        {
            guide.Call("disable_mapping_context", context);
        }
        foreach (Variant context in contexts)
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
        Set(binding, guideInput);
    }

    private static void SetAxis(Binding binding, JoyAxis axis)
    {
        GodotObject guideInput = GuideAddon.New("inputs/guide_input_joy_axis_1d.gd");
        guideInput.Set("axis", (long)axis);
        Set(binding, guideInput);
    }

    private static void Set(Binding binding, GodotObject guideInput)
    {
        static Godot.Collections.Dictionary Child(Godot.Collections.Dictionary parent, GodotObject key)
        {
            if (!parent.ContainsKey(key))
            {
                parent[key] = new Godot.Collections.Dictionary();
            }
            return parent[key].AsGodotDictionary();
        }
        Child(Child(Changes, binding.Context), binding.Action)[binding.Index] = guideInput;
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
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
        };
        return Bindings(name).Where(binding => ControlInput.From(binding.Default)?.Device == device).ElementAt(index);
    }

    /// <summary>Returns where the stick is bound to an axis of movement.</summary>
    private static Binding FindStick(string action) =>
        Bindings(action).Single(binding => GuideAddon.ClassOf(binding.Default) == "GUIDEInputJoyAxis1D");

    /// <summary>Returns every binding of the action named <paramref name="action"/>, in its context's order.</summary>
    private static IEnumerable<Binding> Bindings(string action) =>
        from path in ContextPaths
        let context = GD.Load<Resource>(path)
        from mapping in context.Get("mappings").AsGodotArray<GodotObject>()
        let guideAction = mapping.Get("action").AsGodotObject()
        where guideAction.Get("name").AsString() == action
        from binding in mapping.Get("input_mappings").AsGodotArray<GodotObject>()
            .Select((input, index) => new Binding(context, guideAction, index, input.Get("input").AsGodotObject()))
        select binding;
}
