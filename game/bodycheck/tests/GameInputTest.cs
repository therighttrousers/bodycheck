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
    private static readonly Key[] Keys =
    [
        Key.C, Key.Left, Key.Right, Key.Ctrl, Key.F5, Key.Space, Key.Enter, Key.Up, Key.X, Key.K, Key.Tab, Key.F13,
        Key.Escape,
    ];

    private GameInput _input = null!;
    private Button? _button;
    /// <summary>The device ID of the virtual gamepad that every test has.</summary>
    private int _gamepad;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private static GodotObject GuideState => GuideAddon.Autoload.Get("_input_state").AsGodotObject();

    [BeforeTest]
    public async Task SetUp()
    {
        _gamepad = GuideState.Call("connect_virtual_stick", 0).AsInt32();
        _input = new GameInput();
        Tree.Root.AddChild(_input);
        await Ticks(2);
    }

    /// <summary>
    /// Releases every key, disconnects the gamepad, restores the bindings, and frees the input and the button, so that
    /// one test doesn't affect the next.
    /// </summary>
    [AfterTest]
    public async Task TearDown()
    {
        foreach (Key key in Keys)
        {
            Release(key);
        }
        await Ticks(2);
        GuideState.Call("disconnect_virtual_stick", _gamepad);
        Remapping.RestoreDefaults(InputDevice.Keyboard);
        Remapping.RestoreDefaults(InputDevice.Gamepad);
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

    /// <summary>Presses or releases a button of the virtual gamepad.</summary>
    private void Send(JoyButton button, bool pressed) => GuideAddon.Autoload.Call(
        "inject_input", new InputEventJoypadButton { Device = _gamepad, ButtonIndex = button, Pressed = pressed });

    /// <summary>Moves a stick of the virtual gamepad.</summary>
    private void Move(JoyAxis axis, float value) => GuideAddon.Autoload.Call(
        "inject_input", new InputEventJoypadMotion { Device = _gamepad, Axis = axis, AxisValue = value });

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
        _input.Play.Enabled = true;
        // The key and the D-pad add up to -2.
        Press(Key.Left);
        Send(JoyButton.DpadLeft, true);
        Press(Key.C);
        await Ticks(3);

        AssertThat(_input.Play.Action("move_x").Value).IsEqual(-2f);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(XAxis: -1, JumpHeld: true));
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
    /// dead zone, which is 0.2, doesn't count as using the gamepad.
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
        Move(JoyAxis.RightX, 0.15f);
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

    /// <summary>C is jump's key, which does nothing in the menu or the dialogue.</summary>
    [TestCase(Key.Space, true)]
    [TestCase(Key.Enter, true)]
    [TestCase(Key.C, false)]
    public async Task Space_and_enter_accept_and_jump_does_not(Key key, bool accepts)
    {
        // The two contexts share their keys, so the menu's action would block the dialogue's.
        foreach ((InputContext context, string action) in new[] { (_input.Menu, "ui_accept"), (_input.Dialogue, "advance") })
        {
            context.Enabled = true;
            await Ticks(2);
            Press(key);
            AssertThat(await PressedWithin(context.Action(action), 3)).IsEqual(accepts);
            Release(key);
            context.Enabled = false;
            await Ticks(2);
        }
    }

    [TestCase(JoyAxis.LeftX, JoyAxis.LeftY)]
    [TestCase(JoyAxis.RightX, JoyAxis.RightY)]
    public async Task Either_stick_moves_the_selection(JoyAxis x, JoyAxis y)
    {
        // Up is negative on a stick.
        (InputContext Context, string Action, JoyAxis Axis, float Value)[] directions =
        [
            (_input.Menu, "ui_left", x, -1),
            (_input.Menu, "ui_right", x, 1),
            (_input.Menu, "ui_up", y, -1),
            (_input.Menu, "ui_down", y, 1),
            (_input.Dialogue, "choose_up", y, -1),
            (_input.Dialogue, "choose_down", y, 1),
        ];
        foreach ((InputContext context, string action, JoyAxis axis, float value) in directions)
        {
            context.Enabled = true;
            await Ticks(2);
            Move(axis, value);
            AssertThat(await PressedWithin(context.Action(action), 3)).OverrideFailureMessage(action).IsTrue();
            Move(axis, 0);
            context.Enabled = false;
            await Ticks(2);
        }
    }

    [TestCase]
    public async Task Binding_another_actions_key_swaps_the_two()
    {
        _input.Play.Enabled = true;
        Remapping.Bind(RemappableAction.Jump, new ControlInput.KeyInput(Key.X));
        AssertThat(Remapping.InputOf(RemappableAction.Phase, InputDevice.Keyboard))
            .IsEqual(new ControlInput.KeyInput(Key.C));

        Press(Key.X);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(JumpHeld: true));
        AssertObject(_input.Icons.Of(_input.Play.Action("jump")))
            .IsSame(GD.Load<InputIcons>(InputIcons.Path).Keys[Key.X]);
        Release(Key.X);
        Press(Key.C);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(PhaseHeld: true));
    }

    [TestCase]
    public async Task A_remapped_direction_moves_the_same_way()
    {
        _input.Play.Enabled = true;
        Remapping.Bind(RemappableAction.MoveLeft, new ControlInput.KeyInput(Key.K));
        Press(Key.K);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(XAxis: -1));
    }

    [TestCase]
    public async Task The_chosen_stick_moves_the_player_and_the_other_does_not()
    {
        _input.Play.Enabled = true;
        Remapping.MoveStick = Stick.Right;
        Move(JoyAxis.LeftX, 1);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput());

        Move(JoyAxis.RightX, -1);
        await Ticks(3);
        AssertThat(_input.PlayerInput.XAxis).IsEqual(-1f);
        Move(JoyAxis.RightX, 0);
        // Up is negative on a stick, and positive for the player.
        Move(JoyAxis.RightY, -1);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(YAxis: 1));
    }

    [TestCase]
    public async Task The_stick_that_does_not_move_the_player_looks()
    {
        _input.Play.Enabled = true;
        // Changing the stick and changing it back must leave the sticks as they were.
        foreach (Stick moveStick in new[] { Stick.Left, Stick.Right, Stick.Left })
        {
            Remapping.MoveStick = moveStick;
            JoyAxis lookAxis = Remapping.LookStick == Stick.Right ? JoyAxis.RightY : JoyAxis.LeftY;
            AssertThat(Remapping.LookStick).IsNotEqual(moveStick);
            Move(lookAxis, -1);
            await Ticks(3);
            AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(LookYAxis: 1));
            Move(lookAxis, 0);
            await Ticks(3);
        }
    }

    /// <summary>Left-handed players can put their abilities on the D-pad, because the stick still moves them.</summary>
    [TestCase]
    public async Task Binding_an_ability_to_the_d_pad_swaps_it_with_a_direction()
    {
        _input.Play.Enabled = true;
        Remapping.Bind(RemappableAction.Jump, new ControlInput.ButtonInput(JoyButton.DpadDown));
        // A button that is pressed as the context is enabled reads as released.
        await Ticks(2);
        Send(JoyButton.DpadDown, true);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(JumpHeld: true));
        Send(JoyButton.DpadDown, false);
        Send(JoyButton.A, true);
        await Ticks(3);
        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(YAxis: -1));
    }

    [TestCase]
    public void Restoring_one_devices_defaults_leaves_the_others_bindings()
    {
        var key = new ControlInput.KeyInput(Key.K);
        var button = new ControlInput.ButtonInput(JoyButton.DpadUp);
        Remapping.Bind(RemappableAction.Jump, key);
        Remapping.Bind(RemappableAction.Jump, button);
        Remapping.MoveStick = Stick.Right;

        Remapping.RestoreDefaults(InputDevice.Keyboard);
        AssertThat(Remapping.InputOf(RemappableAction.Jump, InputDevice.Keyboard))
            .IsEqual(new ControlInput.KeyInput(Key.C));
        AssertThat(Remapping.InputOf(RemappableAction.Jump, InputDevice.Gamepad)).IsEqual(button);
        AssertThat(Remapping.MoveStick).IsEqual(Stick.Right);

        Remapping.Bind(RemappableAction.Jump, key);
        Remapping.RestoreDefaults(InputDevice.Gamepad);
        AssertThat(Remapping.InputOf(RemappableAction.Jump, InputDevice.Keyboard)).IsEqual(key);
        AssertThat(Remapping.GetChanges(InputDevice.Gamepad).Count).IsEqual(0);
        AssertThat(Remapping.MoveStick).IsEqual(Stick.Left);
    }

    /// <summary>
    /// The modes context is always enabled, and G.U.I.D.E doesn't apply a remapping to an enabled context by itself.
    /// </summary>
    [TestCase]
    public async Task Remapping_the_map_applies_at_once_and_restoring_the_defaults_undoes_it()
    {
        InputAction map = _input.Modes.Action("map");
        Remapping.Bind(RemappableAction.Map, new ControlInput.KeyInput(Key.K));
        Press(Key.K);
        AssertThat(await PressedWithin(map, 3)).IsTrue();
        Press(Key.Tab);
        AssertThat(await PressedWithin(map, 3)).IsFalse();
        Release(Key.K);
        Release(Key.Tab);
        await Ticks(2);

        Remapping.RestoreDefaults(InputDevice.Keyboard);
        Press(Key.Tab);
        AssertThat(await PressedWithin(map, 3)).IsTrue();
    }

    /// <summary>
    /// The menu's button that accepts isn't one of G.U.I.D.E's own inputs, so G.U.I.D.E can't tell that they are shared.
    /// </summary>
    [TestCase]
    public async Task An_input_that_the_menu_uses_does_not_open_the_map_from_the_menu()
    {
        InputAction map = _input.Modes.Action("map");
        Remapping.Bind(RemappableAction.Map, new ControlInput.ButtonInput(JoyButton.A));
        _input.Menu.Enabled = true;
        await Ticks(2);
        Send(JoyButton.A, true);
        AssertThat(await PressedWithin(map, 3)).IsFalse();
        Send(JoyButton.A, false);
        _input.Menu.Enabled = false;
        await Ticks(2);
        Send(JoyButton.A, true);
        AssertThat(await PressedWithin(map, 3)).IsTrue();
    }

    /// <summary>F13 has no icon, F5 is a debugging key, and the gamepad's button isn't on the keyboard.</summary>
    [TestCase]
    public async Task Listening_hears_the_first_key_that_can_be_chosen_which_does_nothing_else()
    {
        _input.Menu.Enabled = true;
        await Ticks(2);
        ControlInput? heard = null;
        int calls = 0;
        _input.ListenForInput(InputDevice.Keyboard, input =>
        {
            heard = input;
            calls++;
        });
        Press(Key.F13);
        Press(Key.F5);
        Godot.Input.ParseInputEvent(new InputEventJoypadButton { Device = 99, ButtonIndex = JoyButton.B, Pressed = true });
        await Ticks(3);
        AssertThat(calls).IsEqual(0);

        Press(Key.Enter);
        AssertThat(await PressedWithin(_input.Menu.Action("ui_accept"), 4)).IsFalse();
        AssertThat(heard).IsEqual(new ControlInput.KeyInput(Key.Enter));
        Release(Key.Enter);
        await Ticks(3);

        Press(Key.Enter);
        AssertThat(await PressedWithin(_input.Menu.Action("ui_accept"), 4)).IsTrue();
        AssertThat(calls).IsEqual(1);
    }

    [TestCase]
    public async Task Escape_cancels_listening_and_does_not_close_the_menu()
    {
        ControlInput? heard = new ControlInput.KeyInput(Key.C);
        _input.ListenForInput(InputDevice.Gamepad, input => heard = input);
        await Ticks(2);
        Press(Key.Escape);
        AssertThat(await PressedWithin(_input.Modes.Action("menu"), 4)).IsFalse();
        AssertThat(heard).IsNull();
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
