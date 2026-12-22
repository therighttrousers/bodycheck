using BodyCheck.Core;
using BodyCheck.Core.Tasks;
using BodyCheck.Input;
using BodyCheck.Look;
using BodyCheck.Menus;
using BodyCheck.Music;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Scenes;

/// <summary>
/// The title screen, which is the game's main scene. It shows the title's art, and the <see cref="MainMenu"/> over it,
/// at the game's resolution, so that the resolution doesn't change when the player starts a game. The colour pass
/// recolours the art but not the menu. The screen plays <see cref="SignalFault.Recovery"/> on the monitor's signal when
/// it starts, and the menu's faults when a submenu opens or closes. Choosing a save slot plays
/// <see cref="SignalFault.Death"/>, sets the slot in <see cref="UserState"/>, and switches to the <see cref="Play"/>
/// scene once the fault has latched on its line. Quit, or closing the window, plays the same fault and then quits the
/// game.
/// </summary>
public partial class Title : Node
{
    private const string TitleArtPath = "res://assets/title/title_art.tscn";
    private const string MainMenuPath = "res://assets/menus/main_menu.tscn";
    private const string PlayPath = "res://scenes/play.tscn";
    private const string MusicPath = "res://assets/music/placeholders/760595__namegirl__idm-drum-loop.ogg";

    private readonly RealTimeScheduler _scheduler = new();
    private readonly GameInput _input = new();
    private readonly LowResViewportContainer _view = new() { Resolution = Constants.Resolution };
    private MonitorSignal _monitorSignal = null!;
    private MusicCues.Handle _music = null!;
    /// <summary>Whether the game is quitting, which wins over starting.</summary>
    private bool _quitting;

    public override void _Ready()
    {
        // The scene that this one replaced, such as the play scene, leaves garbage whose finalizers could race the
        // loading of the menu.
        Finalizers.RunPending();
        // The input comes first, so that the menu can read it.
        AddChild(_input);
        EnableInput(reading: true);

        AddChild(_scheduler);

        AddChild(_view);
        // The art is a control on the viewport's default canvas layer, which is the world's (CanvasRole.World), so the
        // colour pass recolours it. The menu is on the interface's layer, above the colour pass.
        _view.Viewport.AddChild(GD.Load<PackedScene>(TitleArtPath).Instantiate());
        _view.Viewport.AddChild(new ColorPass());
        var menu = GD.Load<PackedScene>(MainMenuPath).Instantiate<MainMenu>();
        menu.GameStarted += slot => _ = Start(slot);
        menu.QuitPressed += () => _ = Quit();
        menu.SubmenuOpening += () => _monitorSignal.Play(MenuStyle.SubmenuOpeningFault);
        menu.SubmenuClosing += () => _monitorSignal.Play(MenuStyle.SubmenuClosingFault);
        _view.Viewport.AddChild(menu);

        _monitorSignal = new MonitorSignal(_view);
        AddChild(_monitorSignal);

        // Closing the window quits through Quit, as the menu does.
        GetTree().AutoAcceptQuit = false;

        // With no world followed, the director plays only the event cues, so the title's music is one.
        _music = MusicDirector.Current.Cues.Push(new(GD.Load<AudioStream>(MusicPath)));

        _monitorSignal.Play(SignalFault.Recovery);
    }

    /// <summary>
    /// Plays the death's fault, and once the fault has latched on its line, makes <paramref name="slot"/> the current
    /// save slot and switches to the play scene. Quitting during the fault cancels the switch.
    /// </summary>
    private async TickTask Start(int slot)
    {
        await PlayExitEffects();
        // Closing the window starts Quit even while input is off. Its fault replaces this one, which ends the wait.
        if (_quitting)
        {
            return;
        }
        UserState.Current.SaveSlot = slot;
        UserState.Current.RequestSave();
        // Godot removes the current scene from the tree at once, so a change while the viewport is still passing on
        // the press would leave the viewport handling input outside the tree. The task resumes on a later frame, after
        // the press has been handled.
        GetTree().ChangeSceneToFile(PlayPath);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            _ = Quit();
        }
    }

    /// <summary>
    /// Plays the death's fault, and quits the game once the fault has latched, from the menu or when the window is
    /// closed.
    /// </summary>
    private async TickTask Quit()
    {
        _quitting = true;
        await PlayExitEffects();
        Finalizers.RunPending();
        GetTree().Quit();
    }

    /// <summary>
    /// Fades out the title's music and plays the death's fault, with no input read, so that the menu takes no more
    /// presses while they play. Ends when both have finished. Input stays off afterwards, because these effects come
    /// only before leaving the scene.
    /// </summary>
    private async TickTask PlayExitEffects()
    {
        EnableInput(reading: false);
        _music.Dispose();
        double time = _scheduler.Tick.Time;
        await _monitorSignal.Play(_scheduler.Tick, SignalFault.Death);
        await _scheduler.Tick.While(() => _scheduler.Tick.Time < time + MusicPlayer.FadeTime);
    }

    /// <summary>
    /// Enables the menu's input context and lets the mouse reach the controls if <paramref name="reading"/> is true, and
    /// disables both if it is false. The title reads no other context.
    /// </summary>
    private void EnableInput(bool reading)
    {
        _input.Menu.Enabled = reading;
        // The mouse reaches the controls directly, not through a context.
        _view.Viewport.GuiDisableInput = !reading;
    }
}
