using BodyCheck.Core;
using BodyCheck.Core.Tasks;
using BodyCheck.Input;
using BodyCheck.Look;
using BodyCheck.Menus;

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The title screen, which is the game's main scene. It shows the title's art, and the <see cref="MainMenu"/> over it,
/// at the game's resolution, so that the resolution doesn't change when the player starts a game. The colour pass
/// recolours the art but not the menu. Start plays <see cref="SignalFault.Death"/> on the monitor's signal, and
/// switches to the <see cref="Play"/> scene once the fault has latched on its line. Quit, or closing the window, quits
/// the game.
/// </summary>
public partial class Title : Node
{
    private const string TitleArtPath = "res://assets/title/title_art.tscn";
    private const string MainMenuPath = "res://assets/menus/main_menu.tscn";
    private const string PlayPath = "res://scenes/play.tscn";

    private readonly RealTimeScheduler _scheduler = new();
    private readonly LowResViewportContainer _view = new() { Resolution = Constants.Resolution };
    private MonitorSignal _monitorSignal = null!;

    public override void _Ready()
    {
        // The scene that this one replaced, such as the play scene, leaves garbage whose finalizers could race the
        // loading of the menu.
        Finalizers.RunPending();
        // The input comes first, so that the menu can read it.
        var input = new GameInput();
        AddChild(input);
        input.Menu.Enabled = true;

        AddChild(_scheduler);

        AddChild(_view);
        // The art is a control on the viewport's default canvas layer, which is the world's (CanvasRole.World), so the
        // colour pass recolours it. The menu is on the interface's layer, above the colour pass.
        _view.Viewport.AddChild(GD.Load<PackedScene>(TitleArtPath).Instantiate());
        _view.Viewport.AddChild(new ColorPass());
        var menu = GD.Load<PackedScene>(MainMenuPath).Instantiate<MainMenu>();
        menu.StartPressed += () => _ = Start(_scheduler.Tick);
        menu.QuitPressed += Quit;
        _view.Viewport.AddChild(menu);

        _monitorSignal = new MonitorSignal(_view);
        AddChild(_monitorSignal);

        // Closing the window quits through Quit, as the menu does.
        GetTree().AutoAcceptQuit = false;
    }

    /// <summary>Plays the death's fault, and switches to the play scene once the fault has latched on its line.</summary>
    private async TickTask Start(ITick tick)
    {
        // The menu takes no more presses, so the player can't start twice or open Options during the fault.
        _view.Viewport.GuiDisableInput = true;
        await _monitorSignal.Play(tick, SignalFault.Death);
        // Godot removes the current scene from the tree at once, so a change while the viewport is still passing on
        // the press would leave the viewport handling input outside the tree. The task resumes on a later frame, after
        // the press has been handled.
        GetTree().ChangeSceneToFile(PlayPath);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Quit();
        }
    }

    /// <summary>Quits the game, from the menu or when the window is closed.</summary>
    private void Quit()
    {
        Finalizers.RunPending();
        GetTree().Quit();
    }
}
