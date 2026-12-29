using System;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Simulation;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Input;

/// <summary>
/// The game's input. Every key, button and stick is read through G.U.I.D.E, in the contexts that this node owns. Add
/// one to the tree before anything that reads input, and enable the contexts that the game's mode needs.
/// <see cref="Modes"/> and <see cref="Debug"/> start enabled. Read the actions in a physics tick.
/// </summary>
/// <remarks>
/// <para>
/// Each physics tick, before the mode manager's and the world's, the node runs G.U.I.D.E's evaluation and then updates
/// every action, so that each tick reads its input as a whole, and the player's controller reads input from this tick,
/// not from the last frame. G.U.I.D.E's own per-frame evaluation is turned off while the node is in the tree.
/// </para>
/// <para>
/// Godot's controls react to the <see cref="Menu"/> context's actions, which are sent to them as Godot's <c>ui_*</c>
/// actions. While the node is in the tree, those Godot actions have no keys or buttons of their own, so that a control
/// doesn't react to a key and to the action that G.U.I.D.E sends for it. The mouse still reaches controls directly.
/// Leaving the tree restores G.U.I.D.E's own evaluation and the input map, and disables every context.
/// </para>
/// <para>
/// Godot's shortcut for fullscreen, Alt+Enter, only toggles fullscreen: neither a context nor a control receives it.
/// </para>
/// </remarks>
public partial class GameInput : Node
{
    /// <summary>The directory of the contexts' resources.</summary>
    private const string ContextsDirectory = "res://assets/input";

    /// <summary>
    /// The Godot actions that Godot's controls use to move focus and to press, which only the menu sends.
    /// </summary>
    private static readonly string[] UiActions =
    [
        "ui_accept", "ui_select", "ui_cancel", "ui_focus_next", "ui_focus_prev",
        "ui_up", "ui_down", "ui_left", "ui_right",
    ];

    /// <summary>The G.U.I.D.E autoload.</summary>
    private readonly Node _guide;
    /// <summary>
    /// Handles G.U.I.D.E's <c>input_mappings_changed</c>. Disconnecting needs the callable that was connected.
    /// </summary>
    private readonly Callable _bindingsChanged;
    /// <summary>Whether <see cref="StopReading"/> hasn't been called.</summary>
    private bool _reading = true;
    /// <summary>What <see cref="ListenForInput"/> was given, or null while it isn't listening.</summary>
    private (InputDevice Device, Action<ControlInput?> Heard)? _listener;

    /// <summary>Loads the contexts, all disabled. G.U.I.D.E's autoload must be in the tree.</summary>
    public GameInput()
    {
        _guide = GuideAddon.Autoload;
        Modes = Load("modes");
        Debug = Load("debug");
        Play = Load("play");
        Dialogue = Load("dialogue");
        Menu = Load("menu", emitsGodotActions: true);
        Icons = new ActionIcons(Contexts);
        _bindingsChanged = Callable.From(Icons.UpdateBindings);
    }

    /// <summary>The icons of the inputs bound to the actions, on the device that the player used last.</summary>
    public ActionIcons Icons { get; }

    /// <summary>
    /// The inputs for the game's modes: <c>menu</c>, which opens the menu, and <c>map</c>, which opens and closes the
    /// map. The menu closes with its own <c>ui_cancel</c>, which has the same inputs as <c>menu</c>, among others.
    /// </summary>
    public InputContext Modes { get; }

    /// <summary>The debugging and playtesting keys, each of which matches only without other modifiers.</summary>
    public InputContext Debug { get; }

    /// <summary>The player's input: <c>move_x</c>, <c>move_y</c>, <c>jump</c>, <c>phase</c>, <c>spawn</c>,
    /// <c>cross</c>, <c>interact</c> and <c>look_y</c>.</summary>
    public InputContext Play { get; }

    /// <summary>The dialogue's input: <c>advance</c>, <c>choose_up</c> and <c>choose_down</c>.</summary>
    public InputContext Dialogue { get; }

    /// <summary>
    /// The menu's input, whose actions are named after the Godot actions that they are sent as: <c>ui_accept</c>,
    /// <c>ui_cancel</c>, <c>ui_up</c>, <c>ui_down</c>, <c>ui_left</c> and <c>ui_right</c>. Godot doesn't match them against
    /// a button's <c>Shortcut</c>, so handle <c>ui_cancel</c> in <c>_UnhandledInput</c> instead.
    /// </summary>
    public InputContext Menu { get; }

    /// <summary>
    /// The player's input on this tick, from <see cref="Play"/>. It is no input while that context is disabled. Each
    /// axis is clamped to -1 to 1, because a key and the stick pressed together add up.
    /// </summary>
    public PlayerInput PlayerInput => new(
        Math.Clamp(Play.Action("move_x").Value, -1, 1),
        Math.Clamp(Play.Action("move_y").Value, -1, 1),
        Play.Action("jump").Held,
        Play.Action("phase").Held,
        Play.Action("spawn").Held,
        Play.Action("cross").Held,
        Play.Action("interact").Held,
        Math.Clamp(Play.Action("look_y").Value, -1, 1));

    /// <summary>
    /// Makes every action read as released and zero from the next tick on, for good, whichever contexts are enabled.
    /// Call it when the scene starts to leave, so that no press acts meanwhile. The mouse still reaches controls.
    /// </summary>
    public void StopReading() => _reading = false;

    /// <summary>
    /// Waits for the player to press an input of <paramref name="device"/> to bind to an action, and passes it to
    /// <paramref name="heard"/> once. It passes null if the player presses an input that opens the menu, on either
    /// device, which cancels. Every action reads as released meanwhile, and the input that ends the wait does nothing
    /// else.
    /// </summary>
    /// <remarks>
    /// It ignores an input that the player can't choose: one that has no icon, so that every prompt can show it, and one
    /// that the <see cref="Debug"/> context uses.
    /// </remarks>
    public void ListenForInput(InputDevice device, Action<ControlInput?> heard) => _listener = (device, heard);

    public override void _EnterTree()
    {
        ProcessMode = ProcessModeEnum.Always;
        // Before the mode manager's tick, which reads the menu and map keys, and so before the world's.
        ProcessPhysicsPriority = WorldNode.PhysicsPriority - 2;
        _guide.SetProcess(false);
        _guide.Connect("input_mappings_changed", _bindingsChanged);
        foreach (string action in UiActions)
        {
            InputMap.ActionEraseEvents(action);
        }
        Modes.Enabled = true;
        Debug.Enabled = true;
    }

    public override void _ExitTree()
    {
        _guide.Disconnect("input_mappings_changed", _bindingsChanged);
        foreach (InputContext context in Contexts)
        {
            context.Enabled = false;
        }
        _guide.SetProcess(true);
        InputMap.LoadFromProjectSettings();
    }

    public override void _Input(InputEvent @event)
    {
        Icons.Observe(@event);
        Hear(@event);
        // The window has already toggled fullscreen, but it passes the key on, and G.U.I.D.E would read it as Enter.
        bool toggledFullscreen = @event.IsActionPressed("ui_toggle_fullscreen", exactMatch: true);
        if (toggledFullscreen)
        {
            UserState.Current.RequestSave();
        }
        // Echoes of Enter are consumed too, because they would press Enter if the player released Alt first. G.U.I.D.E
        // has no use for echoes.
        if (toggledFullscreen || @event is InputEventKey { Echo: true, Keycode: Key.Enter })
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _guide.Call("_process", delta);
        bool reading = _reading && _listener is null;
        foreach (InputContext context in Contexts.Where(context => context != Modes))
        {
            context.Update(reading);
        }
        // The map's action is read in every mode, and the player can bind it to an input that the menu or the dialogue
        // uses. There, the input does only what their bindings say.
        if (Menu.Actions.Concat(Dialogue.Actions).Any(action => action.JustPressed))
        {
            Modes.Action("map").AwaitRelease();
        }
        Modes.Update(reading);
    }

    /// <summary>Ends <see cref="ListenForInput"/>'s wait if <paramref name="event"/> presses what it waits for.</summary>
    private void Hear(InputEvent @event)
    {
        if (_listener is not var (device, heard) || ControlInput.From(@event) is not ControlInput input)
        {
            return;
        }
        bool cancels = IsBound(input, Modes.Action("menu"));
        if (!cancels && (input.Device != device || !CanBeChosen(input)))
        {
            return;
        }
        _listener = null;
        // G.U.I.D.E receives the event after this, and the input is still pressed on the next tick.
        foreach (InputAction action in Contexts.SelectMany(context => context.Actions))
        {
            action.AwaitRelease();
        }
        heard(cancels ? null : input);
    }

    private bool CanBeChosen(ControlInput input) =>
        Icons.Of(input) is not null && !Debug.Actions.Any(action => IsBound(input, action));

    private static bool IsBound(ControlInput input, InputAction action) =>
        action.Inputs.Any(guideInput => ControlInput.From(guideInput) == input);

    private InputContext[] Contexts => [Modes, Debug, Play, Dialogue, Menu];

    private static InputContext Load(string name, bool emitsGodotActions = false) =>
        new($"{ContextsDirectory}/{name}.tres", emitsGodotActions);
}
