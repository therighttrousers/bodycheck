using System.Collections.Generic;
using System.Linq;

using Godot;

namespace BodyCheck.Input;

/// <summary>
/// A set of actions that are enabled and disabled together, such as the player's or the menu's. Each is a G.U.I.D.E
/// mapping context, a resource in <c>game/assets/input/</c> that binds keys, buttons and sticks to its actions.
/// <see cref="GameInput"/> owns the game's contexts.
/// </summary>
public sealed class InputContext
{
    /// <summary>The G.U.I.D.E autoload, which enables and disables contexts.</summary>
    private readonly Node _guide;
    /// <summary>The <c>GUIDEMappingContext</c> resource.</summary>
    private readonly Resource _context;
    private readonly Dictionary<string, InputAction> _actions;
    private bool _enabled;

    /// <param name="guide">The G.U.I.D.E autoload.</param>
    /// <param name="path">The context's resource path.</param>
    /// <param name="emitsGodotActions">
    /// Whether each action's presses and releases are also sent to Godot as the Godot action of the same name, as the
    /// menu's are, so that Godot's controls react to them.
    /// </param>
    internal InputContext(Node guide, string path, bool emitsGodotActions = false)
    {
        _guide = guide;
        _context = GD.Load<Resource>(path);
        EmitsGodotActions = emitsGodotActions;
        _actions = _context.Get("mappings").AsGodotArray<GodotObject>()
            .Select(mapping => new InputAction(mapping.Get("action").AsGodotObject()))
            .ToDictionary(action => action.Name);
    }

    /// <summary>Whether each action's presses and releases are also sent to Godot as Godot actions.</summary>
    public bool EmitsGodotActions { get; }

    /// <summary>The context's actions.</summary>
    public IEnumerable<InputAction> Actions => _actions.Values;

    /// <summary>
    /// Whether the context's actions are read. A disabled context's actions read as released and zero. Enabling the
    /// context makes each button that is already pressed read as released until it is released. Setting the value that
    /// it already has changes nothing.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (value == _enabled)
            {
                return;
            }
            _enabled = value;
            if (value)
            {
                _guide.Call("enable_mapping_context", _context);
                foreach (InputAction action in _actions.Values)
                {
                    action.AwaitRelease();
                }
            }
            else
            {
                _guide.Call("disable_mapping_context", _context);
            }
        }
    }

    /// <summary>Returns the action named <paramref name="name"/>.</summary>
    /// <exception cref="KeyNotFoundException">The context has no action of that name.</exception>
    public InputAction Action(string name) =>
        _actions.TryGetValue(name, out InputAction? action)
            ? action
            : throw new KeyNotFoundException($"The input context {_context.ResourcePath} has no action named {name}.");

    /// <summary>
    /// Reads every action's value from G.U.I.D.E, which has just evaluated them, and sends their presses and releases
    /// to Godot if <see cref="EmitsGodotActions"/>.
    /// </summary>
    /// <param name="reading">
    /// Whether input is read at all. If false, the actions read as they do while the context is disabled.
    /// </param>
    internal void Update(bool reading)
    {
        foreach (InputAction action in _actions.Values)
        {
            action.Update(_enabled && reading);
            if (EmitsGodotActions && (action.JustPressed || action.JustReleased))
            {
                Godot.Input.ParseInputEvent(new InputEventAction
                {
                    Action = action.Name,
                    Pressed = action.JustPressed,
                    Strength = action.Value,
                });
            }
        }
    }
}
