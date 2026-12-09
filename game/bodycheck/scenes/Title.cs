using BodyCheck.Core;
using BodyCheck.Input;
using BodyCheck.Look;
using BodyCheck.Menus;

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The title screen, which is the game's main scene. It shows the <see cref="MainMenu"/> at the game's resolution, so
/// that the resolution doesn't change when the player starts a game. Start switches to the <see cref="Play"/> scene,
/// and Quit, or closing the window, quits the game.
/// </summary>
public partial class Title : Node
{
    private const string MainMenuPath = "res://assets/menus/main_menu.tscn";
    private const string PlayPath = "res://scenes/play.tscn";

    public override void _Ready()
    {
        // The input comes first, so that the menu can read it.
        var input = new GameInput();
        AddChild(input);
        input.Menu.Enabled = true;

        var view = new WorldViewportContainer { Resolution = Constants.Resolution };
        AddChild(view);
        var menu = GD.Load<PackedScene>(MainMenuPath).Instantiate<MainMenu>();
        menu.StartPressed += () => GetTree().ChangeSceneToFile(PlayPath);
        menu.QuitPressed += Quit;
        view.World.AddChild(menu);

        // Closing the window quits through Quit, as the menu does.
        GetTree().AutoAcceptQuit = false;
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
