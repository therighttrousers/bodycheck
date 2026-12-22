using BodyCheck.Input;
using BodyCheck.Look;
using BodyCheck.Menus;
using BodyCheck.Music;
using BodyCheck.State;
using BodyCheck.Transitions;

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The title screen, which is the game's main scene. It shows the title's art, and the <see cref="MainMenu"/> over it,
/// at the game's resolution, so that the resolution doesn't change when the player starts a game. The colour pass
/// recolours the art but not the menu. The screen plays <see cref="SignalFault.Recovery"/> on the monitor's signal when
/// it starts, and the menu's faults when a submenu opens or closes. Choosing a save slot sets the slot in
/// <see cref="UserState"/> and switches to the <see cref="Play"/> scene, and Quit quits the game, both through a
/// <see cref="SceneExit"/>.
/// </summary>
public partial class Title : Node
{
    private const string TitleArtPath = "res://assets/title/title_art.tscn";
    private const string MainMenuPath = "res://assets/menus/main_menu.tscn";
    private const string PlayPath = "res://scenes/play.tscn";
    private const string MusicPath = "res://assets/music/placeholders/760595__namegirl__idm-drum-loop.ogg";

    private readonly GameInput _input = new();
    private readonly GameView _view = new();
    private readonly SceneExit _exit;

    public Title() => _exit = new SceneExit(_input, _view);

    public override void _Ready()
    {
        // The scene that this one replaced, such as the play scene, leaves garbage whose finalizers could race the
        // loading of the menu.
        Finalizers.RunPending();
        // The input comes first, so that the menu can read it.
        AddChild(_input);
        _input.Menu.Enabled = true;
        AddChild(_view);
        AddChild(_exit);

        // The art is a control on the viewport's default canvas layer, which is the world's (CanvasRole.World), so the
        // colour pass recolours it. The menu is on the interface's layer, above the colour pass.
        _view.Viewport.AddChild(GD.Load<PackedScene>(TitleArtPath).Instantiate());
        var menu = GD.Load<PackedScene>(MainMenuPath).Instantiate<MainMenu>();
        menu.GameStarted += Start;
        menu.QuitPressed += _exit.Quit;
        menu.SubmenuOpening += () => _view.MonitorSignal.Play(MenuStyle.SubmenuOpeningFault);
        menu.SubmenuClosing += () => _view.MonitorSignal.Play(MenuStyle.SubmenuClosingFault);
        _view.Viewport.AddChild(menu);

        // With no world followed, the director plays only the event cues, so the title's music is one. Disposing of it
        // fades it out.
        MusicCues.Handle music = MusicDirector.Current.Cues.Push(new(GD.Load<AudioStream>(MusicPath)));
        _exit.Leaving += music.Dispose;
        _exit.MinTime = MusicPlayer.FadeTime;

        _view.MonitorSignal.Play(SignalFault.Recovery);
    }

    /// <summary>
    /// Leaves for the play scene, which plays the save in <paramref name="slot"/>. Quitting meanwhile leaves the
    /// current save slot as it was.
    /// </summary>
    private void Start(int slot) => _exit.ChangeScene(PlayPath, () =>
    {
        UserState.Current.SaveSlot = slot;
        UserState.Current.RequestSave();
    });
}
