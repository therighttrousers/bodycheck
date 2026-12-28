using System;

using BodyCheck.Input;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The pause menu, which is the root of <c>assets/menus/pause_menu.tscn</c>. Its main page offers Resume, Options,
/// Developer and Return to Title. Options opens an <see cref="OptionsMenu"/> in place of the main page, and Developer a
/// <see cref="DeveloperMenu"/>. Set <see cref="GameStateSource"/> and <see cref="Input"/>, add the scene to the game's
/// viewport, and show the menu only in the menu mode. Each time the menu is shown, it starts on its main page with
/// Resume focused. <c>ui_cancel</c> leaves the current screen, which on the main page is the same as pressing Resume.
/// </summary>
/// <remarks>
/// The scene must contain controls with the unique names <c>Main</c>, <c>Options</c>, <c>Developer</c> and
/// <c>ReturnToTitle</c>, a <see cref="CancelButton"/> with the unique name <c>Resume</c>, an <see cref="OptionsMenu"/>
/// with the unique name <c>OptionsMenu</c>, and a <see cref="DeveloperMenu"/> with the unique name
/// <c>DeveloperMenu</c>. The rest of its layout is free to change.
/// </remarks>
public partial class PauseMenu : CanvasLayer
{
    private Control _main = null!;
    private Button _resume = null!;
    private Button _options = null!;
    private Button _developer = null!;
    private OptionsMenu _optionsMenu = null!;
    private DeveloperMenu _developerMenu = null!;

    /// <summary>
    /// Supplies the state of the game being played, for the developer menu. Set it before adding the menu to the tree.
    /// </summary>
    public Func<GameState> GameStateSource { get; set; } = null!;

    /// <summary>
    /// The game's input, whose bindings the options change. Set it before adding the menu to the tree. It must last as
    /// long as the menu.
    /// </summary>
    public GameInput Input { get; set; } = null!;

    /// <summary>Raised when the player presses Resume. The menu doesn't close itself.</summary>
    public event Action? ResumePressed;

    /// <summary>Raised when the player presses Return to Title. The menu doesn't leave the game itself.</summary>
    public event Action? ReturnToTitlePressed;

    /// <summary>Raised when a submenu opens, so that the menu's owner can play <see cref="MenuStyle"/>'s effect.</summary>
    public event Action? SubmenuOpening;

    /// <summary>Raised when a submenu closes, so that the menu's owner can play <see cref="MenuStyle"/>'s effect.</summary>
    public event Action? SubmenuClosing;

    public override void _Ready()
    {
        Layer = (int)CanvasRole.Interface;
        // Runs while the game is paused, which is the only time the menu is shown.
        ProcessMode = ProcessModeEnum.Always;

        _main = GetNode<Control>("%Main");
        _resume = GetNode<CancelButton>("%Resume");
        _options = GetNode<Button>("%Options");
        _developer = GetNode<Button>("%Developer");
        _optionsMenu = GetNode<OptionsMenu>("%OptionsMenu");
        _developerMenu = GetNode<DeveloperMenu>("%DeveloperMenu");

        _resume.Pressed += () => ResumePressed?.Invoke();
        _options.Pressed += OpenOptions;
        _developer.Pressed += OpenDeveloper;
        GetNode<Button>("%ReturnToTitle").Pressed += () => ReturnToTitlePressed?.Invoke();
        _optionsMenu.UseInput(Input);
        _optionsMenu.Closed += CloseOptions;
        _developerMenu.GameStateSource = GameStateSource;
        _developerMenu.Closed += CloseDeveloper;
        VisibilityChanged += OnVisibilityChanged;
        OnVisibilityChanged();
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            return;
        }
        _optionsMenu.Visible = false;
        _developerMenu.Visible = false;
        _main.Visible = true;
        _resume.GrabFocus();
    }

    private void OpenOptions()
    {
        SubmenuOpening?.Invoke();
        _main.Visible = false;
        _optionsMenu.Open();
    }

    private void CloseOptions()
    {
        SubmenuClosing?.Invoke();
        _optionsMenu.Visible = false;
        _main.Visible = true;
        _options.GrabFocus();
    }

    private void OpenDeveloper()
    {
        SubmenuOpening?.Invoke();
        _main.Visible = false;
        _developerMenu.Open();
    }

    private void CloseDeveloper()
    {
        SubmenuClosing?.Invoke();
        _developerMenu.Visible = false;
        _main.Visible = true;
        _developer.GrabFocus();
    }
}
