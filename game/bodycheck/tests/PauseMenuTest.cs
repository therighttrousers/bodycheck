using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Input;
using BodyCheck.Menus;
using BodyCheck.Modes;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests which screens of the <see cref="PauseMenu"/> its keys and buttons open and close, with the menu connected to
/// the <see cref="GameModeManager"/> as the game connects them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PauseMenuTest
{
    private GameInput _input = null!;
    private GameModeManager _manager = null!;
    private PauseMenu _menu = null!;
    /// <summary>The device ID of a virtual gamepad.</summary>
    private int _gamepad;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private static GodotObject GuideState => GuideAddon.Autoload.Get("_input_state").AsGodotObject();

    [BeforeTest]
    public async Task SetUp()
    {
        _gamepad = GuideState.Call("connect_virtual_stick", 0).AsInt32();
        _input = new GameInput();
        Tree.Root.AddChild(_input);
        _manager = new GameModeManager { Input = _input.Modes };
        Tree.Root.AddChild(_manager);
        var state = new GameState();
        _menu = GD.Load<PackedScene>("res://assets/menus/pause_menu.tscn").Instantiate<PauseMenu>();
        _menu.Visible = false;
        _menu.GameStateSource = () => state;
        _menu.Input = _input;
        _menu.ResumePressed += _manager.CloseMenu;
        Tree.Root.AddChild(_menu);
        _manager.GameModeChanged += () =>
        {
            _menu.Visible = _manager.GameMode == GameMode.Menu;
            _input.Menu.Enabled = _manager.GameMode == GameMode.Menu;
        };
        await Ticks(2);
    }

    [AfterTest]
    public void TearDown()
    {
        GuideState.Call("disconnect_virtual_stick", _gamepad);
        _menu.Free();
        _manager.Free();
        _input.Free();
    }

    private static async Task Ticks(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static async Task Tap(Key key)
    {
        foreach (bool pressed in new[] { true, false })
        {
            Godot.Input.ParseInputEvent(
                new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            await Ticks(4);
        }
    }

    private async Task Tap(JoyButton button)
    {
        foreach (bool pressed in new[] { true, false })
        {
            GuideAddon.Autoload.Call("inject_input",
                new InputEventJoypadButton { Device = _gamepad, ButtonIndex = button, Pressed = pressed });
            await Ticks(4);
        }
    }

    private bool IsShown(string name) => _menu.GetNode<Control>($"%{name}").IsVisibleInTree();

    [TestCase("Options", "OptionsMenu", false)]
    [TestCase("Options", "OptionsMenu", true)]
    [TestCase("Developer", "DeveloperMenu", false)]
    [TestCase("Developer", "DeveloperMenu", true)]
    public async Task Escape_and_start_close_one_screen_at_a_time(string button, string screen, bool gamepad)
    {
        Task TapMenu() => gamepad ? Tap(JoyButton.Start) : Tap(Key.Escape);

        await TapMenu();
        AssertThat(IsShown("Main")).IsTrue();
        _menu.GetNode<Button>($"%{button}").EmitSignal(BaseButton.SignalName.Pressed);
        AssertThat(IsShown(screen)).IsTrue();

        await TapMenu();
        AssertThat(IsShown(screen)).IsFalse();
        AssertThat(IsShown("Main")).IsTrue();
        AssertThat(_manager.GameMode).IsEqual(GameMode.Menu);

        await TapMenu();
        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);
    }

    [TestCase]
    public async Task Escape_opens_the_menu_over_the_map_and_tab_does_nothing_in_it()
    {
        await Tap(Key.Tab);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Map);
        await Tap(Key.Escape);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Menu);

        await Tap(Key.Tab);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Menu);

        await Tap(Key.Escape);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Map);
        await Tap(Key.Tab);
        AssertThat(_manager.GameMode).IsEqual(GameMode.EndingMap);
    }
}
