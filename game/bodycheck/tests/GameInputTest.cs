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
    private static readonly Key[] Keys = [Key.J, Key.D, Key.A, Key.Left, Key.Ctrl, Key.F5, Key.Space, Key.Enter];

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
    public async Task The_player_input_reads_the_held_keys_with_each_axis_clamped()
    {
        _input.Play.Enabled = true;
        Press(Key.A);
        Press(Key.Left);
        Press(Key.J);
        await Ticks(3);

        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput(XAxis: -1, JumpHeld: true));
    }

    [TestCase]
    public async Task A_disabled_context_reads_as_no_input()
    {
        Press(Key.D);
        Press(Key.J);
        await Ticks(3);

        AssertThat(_input.PlayerInput).IsEqual(new PlayerInput());
    }

    [TestCase]
    public async Task A_button_held_when_its_context_is_enabled_reads_as_released_until_it_is_released()
    {
        InputAction jump = _input.Play.Action("jump");
        Press(Key.J);
        await Ticks(3);
        _input.Play.Enabled = true;
        AssertThat(await PressedWithin(jump, 3)).IsFalse();
        AssertThat(jump.Held).IsFalse();

        Release(Key.J);
        await Ticks(3);
        Press(Key.J);
        AssertThat(await PressedWithin(jump, 3)).IsTrue();
        AssertThat(jump.Held).IsTrue();
    }

    [TestCase]
    public async Task An_axis_held_when_its_context_is_enabled_counts_at_once()
    {
        Press(Key.D);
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
