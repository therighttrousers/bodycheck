using BodyCheck.Core;
using BodyCheck.Input;
using BodyCheck.Look;
using BodyCheck.Menus;

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The title screen, which is the game's main scene. It shows the title's art, and the <see cref="MainMenu"/> over it,
/// at the game's resolution, so that the resolution doesn't change when the player starts a game. The colour pass
/// recolours the art but not the menu. Start switches to the <see cref="Play"/> scene, and Quit, or closing the window,
/// quits the game.
/// </summary>
public partial class Title : Node
{
    private const string TitleArtPath = "res://assets/title/title_art.tscn";
    private const string MainMenuPath = "res://assets/menus/main_menu.tscn";
    private const string PlayPath = "res://scenes/play.tscn";

    public override void _Ready()
    {
        // The scene that this one replaced, such as the play scene, leaves garbage whose finalizers could race the
        // loading of the menu.
        Finalizers.RunPending();
        // The input comes first, so that the menu can read it.
        var input = new GameInput();
        AddChild(input);
        input.Menu.Enabled = true;

        var view = new LowResViewportContainer { Resolution = Constants.Resolution };
        AddChild(view);
        // The art is a control on the viewport's default canvas layer, which is the world's (CanvasRole.World), so the
        // colour pass recolours it. The menu is on the interface's layer, above the colour pass.
        view.Viewport.AddChild(GD.Load<PackedScene>(TitleArtPath).Instantiate());
        view.Viewport.AddChild(new ColorPass());
        var menu = GD.Load<PackedScene>(MainMenuPath).Instantiate<MainMenu>();
        // Godot removes the current scene from the tree at once, so a change while the viewport is still passing on
        // the press would leave the viewport handling input outside the tree. Deferred, it happens after the input.
        menu.StartPressed += () => Callable.From(() => GetTree().ChangeSceneToFile(PlayPath)).CallDeferred();
        menu.QuitPressed += Quit;
        view.Viewport.AddChild(menu);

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
