using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Input;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The suite tests <see cref="GameInput"/> with real key events, which pass through G.U.I.D.E as the game's do.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GameInputTest
{
    /// <summary>The keys that the tests press, which teardown releases.</summary>
    private static readonly Key[] Keys = [Key.C, Key.Left, Key.Right, Key.Ctrl, Key.F5, Key.Space, Key.Enter, Key.Up];

    private GameInput _input = null!;
    private Button? _button;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task SetUp()
    {
        _input = new GameInput();
        Tree.Root.AddChild(_input);
        await Ticks(2);
    }

    /// <summary>Releases every key, and frees the input and the button, so that one test doesn't affect the next.</summary>
    [AfterTest]
    public async Task TearDown()
    {
        foreach (Key key in Keys)
        {
            Release(key);
        }
        await Ticks(2);
        _button?.Free();
        _button = null;
        _input.Free();
    }

    private static void Press(Key key, bool ctrl = false, bool alt = false, bool echo = false) =>
        Godot.Input.ParseInputEvent(new InputEventKey
        {
            PhysicalKeycode = key,
            Keycode = key,
            Pressed = true,
            CtrlPressed = ctrl,
            AltPressed = alt,
            Echo = echo,
        });

    private static void Release(Key key) =>
        Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });

    private static async Task Ticks(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>Whether <paramref name="action"/> is just pressed on any of the next <paramref name="count"/> ticks.</summary>
    private static async Task<bool> PressedWithin(InputAction action, int count)
    {
        bool pressed = false;
        for (int i = 0; i < count; i++)
        {
            await Ticks(1);
            pressed |= action.JustPressed;
        }
        return pressed;
    }

    [TestCase]
    public async Task The_player_input_reads_the_held_inputs_with_each_axis_clamped()
    {
        Node guide = Tree.Root.GetNode("GUIDE");
        GodotObject state = guide.Get("_input_state").AsGodotObject();
        int device = state.Call("connect_virtual_stick", 0).AsInt32();
        try
        {
            _input.Play.Enabled = true;
            // The key and the D-pad add up to -2.
            Press(Key.Left);
            guide.Call("inject_input", new InputEventJoypadButton
            {
                Device = device,
                ButtonIndex = JoyButton.DpadLeft,
                Pressed = true,
            });
            Press(Key.C);
            await Ticks(3);

            AssertThat(_input.Play.Action("move_x").Value).IsEqual(-2f);
            AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(XAxis: -1, JumpHeld: true));
        }
        finally
        {
            state.Call("disconnect_virtual_stick", device);
        }
    }

    [TestCase]
    public async Task Interact_is_not_up()
    {
        _input.Play.Enabled = true;
        Press(Key.Up);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(YAxis: 1));

        Release(Key.Up);
        Press(Key.Space);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(InteractHeld: true));
    }

    /// <summary>
    /// The gamepad isn't connected, so its family is unknown and its icons are an Xbox controller's. A stick within its
    /// dead zone, which is 0.2, doesn't count as using the gamepad, and nor does a stick that isn't bound to anything.
    /// </summary>
    [TestCase]
    public async Task An_actions_icon_is_for_the_device_used_last()
    {
        const int device = 99;
        InputIcons table = GD.Load<InputIcons>(InputIcons.Path);
        InputAction interact = _input.Play.Action("interact");
        Press(Key.C);
        await Ticks(2);
        int changes = 0;
        _input.Icons.Changed += () => changes++;

        static void Move(JoyAxis axis, float value) => Godot.Input.ParseInputEvent(
            new InputEventJoypadMotion { Device = device, Axis = axis, AxisValue = value });
        Move(JoyAxis.LeftX, 0.15f);
        Move(JoyAxis.RightX, 1);
        await Ticks(2);
        AssertThat(changes).IsEqual(0);
        AssertObject(_input.Icons.Of(interact)).IsSame(table.Keys[Key.Space]);

        Godot.Input.ParseInputEvent(new InputEventJoypadButton { Device = device, ButtonIndex = JoyButton.B, Pressed = true });
        Godot.Input.ParseInputEvent(new InputEventJoypadButton { Device = device, ButtonIndex = JoyButton.B, Pressed = false });
        await Ticks(2);
        AssertThat(changes).IsEqual(1);
        AssertObject(_input.Icons.Of(interact)).IsSame(table.Microsoft.Buttons[JoyButton.Y]);
        AssertObject(_input.Icons.Of(_input.Play.Action("spawn"))).IsSame(table.Microsoft.PositiveAxes[JoyAxis.TriggerRight]);
        AssertObject(_input.Icons.Of(_input.Dialogue.Action("advance"))).IsSame(table.Microsoft.Buttons[JoyButton.A]);

        Press(Key.C);
        await Ticks(2);
        AssertObject(_input.Icons.Of(interact)).IsSame(table.Keys[Key.Space]);

        Move(JoyAxis.LeftX, 0.25f);
        await Ticks(2);
        AssertObject(_input.Icons.Of(interact)).IsSame(table.Microsoft.Buttons[JoyButton.Y]);
        // The device used last outlives this test, so go back to the keyboard.
        Move(JoyAxis.LeftX, 0);
        Press(Key.C);
        await Ticks(2);
    }

    [TestCase]
    public async Task A_disabled_context_reads_as_no_input()
    {
        Press(Key.Right);
        Press(Key.C);
        await Ticks(3);

        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput());
    }

    [TestCase]
    public async Task Once_reading_stops_a_context_enabled_later_reads_as_no_input()
    {
        _input.StopReading();
        _input.Play.Enabled = true;
        Press(Key.Right);
        Press(Key.C);
        await Ticks(3);

        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput());
    }

    [TestCase]
    public async Task A_button_held_when_its_context_is_enabled_reads_as_released_until_it_is_released()
    {
        InputAction jump = _input.Play.Action("jump");
        Press(Key.C);
        await Ticks(3);
        _input.Play.Enabled = true;
        AssertThat(await PressedWithin(jump, 3)).IsFalse();
        AssertThat(jump.Held).IsFalse();

        Release(Key.C);
        await Ticks(3);
        Press(Key.C);
        AssertThat(await PressedWithin(jump, 3)).IsTrue();
        AssertThat(jump.Held).IsTrue();
    }

    [TestCase]
    public async Task An_axis_held_when_its_context_is_enabled_counts_at_once()
    {
        Press(Key.Right);
        await Ticks(3);
        _input.Play.Enabled = true;
        await Ticks(3);

        AssertThat(_input.PlayerInput.XAxis).IsEqual(1f);
    }

    [TestCase]
    public async Task A_hotkey_does_not_count_with_another_modifier()
    {
        Press(Key.Ctrl);
        Press(Key.F5, ctrl: true);
        Task<bool> reload = PressedWithin(_input.Debug.Action("reload"), 4);
        bool newGame = await PressedWithin(_input.Debug.Action("new_game"), 4);

        AssertThat(newGame).IsTrue();
        AssertThat(await reload).IsFalse();
    }

    [TestCase]
    public async Task Only_the_menu_presses_a_focused_button()
    {
        int presses = 0;
        _button = new Button();
        _button.Pressed += () => presses++;
        Tree.Root.AddChild(_button);
        _button.GrabFocus();

        // Space has no Godot action of its own, so the button doesn't react to it while the menu is disabled.
        Press(Key.Space);
        await Ticks(3);
        Release(Key.Space);
        await Ticks(3);
        AssertThat(presses).IsEqual(0);

        _input.Menu.Enabled = true;
        await Ticks(2);
        Press(Key.Space);
        await Ticks(3);
        Release(Key.Space);
        await Ticks(3);
        AssertThat(presses).IsEqual(1);
    }

    [TestCase]
    public async Task The_fullscreen_shortcut_does_not_press_a_focused_button()
    {
        Window.ModeEnum mode = Tree.Root.Mode;
        int presses = 0;
        _button = new Button();
        _button.Pressed += () => presses++;
        Tree.Root.AddChild(_button);
        _button.GrabFocus();
        _input.Menu.Enabled = true;
        await Ticks(2);

        Press(Key.Enter, alt: true);
        await Ticks(3);
        // Alt is released first, so Enter repeats without it.
        Press(Key.Enter, echo: true);
        await Ticks(3);
        Release(Key.Enter);
        await Ticks(3);
        AssertThat(presses).IsEqual(0);

        Press(Key.Enter);
        await Ticks(3);
        Release(Key.Enter);
        await Ticks(3);
        AssertThat(presses).IsEqual(1);
        Tree.Root.Mode = mode;
    }

    /// <summary>
    /// Nintendo's A, which accepts, is at the right, where other platforms' controllers have the button that cancels.
    /// The types are G.U.I.D.E's <c>ControllerType</c>: unknown, Microsoft, Nintendo, Sony and Steam Deck.
    /// </summary>
    [TestCase(0, JoyButton.A, JoyButton.B)]
    [TestCase(1, JoyButton.A, JoyButton.B)]
    [TestCase(2, JoyButton.B, JoyButton.A)]
    [TestCase(3, JoyButton.A, JoyButton.B)]
    [TestCase(4, JoyButton.A, JoyButton.B)]
    public void The_interfaces_buttons_follow_the_controllers_platform(int type, JoyButton accept, JoyButton cancel)
    {
        var script = GD.Load<GDScript>("res://bodycheck/input/ui_joy_button.gd");
        AssertThat(script.Call("button_for", 0, type).As<JoyButton>()).IsEqual(accept);
        AssertThat(script.Call("button_for", 1, type).As<JoyButton>()).IsEqual(cancel);
    }

    /// <summary>
    /// G.U.I.D.E ignores a gamepad that isn't connected, so this connects one of its virtual gamepads, whose type is
    /// unknown.
    /// </summary>
    [TestCase]
    public async Task A_gamepads_buttons_accept_and_cancel()
    {
        Node guide = Tree.Root.GetNode("GUIDE");
        GodotObject state = guide.Get("_input_state").AsGodotObject();
        int device = state.Call("connect_virtual_stick", 0).AsInt32();
        void Send(JoyButton button, bool pressed) =>
            guide.Call("inject_input", new InputEventJoypadButton { Device = device, ButtonIndex = button, Pressed = pressed });
        try
        {
            _input.Menu.Enabled = true;
            _input.Dialogue.Enabled = true;
            await Ticks(2);

            Send(JoyButton.A, true);
            await Ticks(2);
            AssertThat(_input.Menu.Action("ui_accept").Held).IsTrue();
            AssertThat(_input.Menu.Action("ui_cancel").Held).IsFalse();
            Send(JoyButton.A, false);
            await Ticks(2);
            AssertThat(_input.Menu.Action("ui_accept").Held).IsFalse();

            Send(JoyButton.B, true);
            await Ticks(2);
            AssertThat(_input.Menu.Action("ui_accept").Held).IsFalse();
            AssertThat(_input.Menu.Action("ui_cancel").Held).IsTrue();

            // The menu's accept would block the dialogue's advance, since they share a button.
            Send(JoyButton.B, false);
            _input.Menu.Enabled = false;
            await Ticks(2);
            Send(JoyButton.A, true);
            await Ticks(2);
            AssertThat(_input.Dialogue.Action("advance").Held).IsTrue();
        }
        finally
        {
            state.Call("disconnect_virtual_stick", device);
        }
    }

    [TestCase]
    public void Leaving_the_tree_restores_the_ui_actions()
    {
        var space = new InputEventKey { Keycode = Key.Space };
        AssertThat(InputMap.ActionHasEvent("ui_accept", space)).IsFalse();

        Tree.Root.RemoveChild(_input);
        AssertThat(InputMap.ActionHasEvent("ui_accept", space)).IsTrue();
        Tree.Root.AddChild(_input);
    }
}
