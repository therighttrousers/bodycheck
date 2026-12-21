using System;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The pause menu, which is the root of <c>assets/menus/pause_menu.tscn</c>. Its main page offers Resume, Options and
/// Return to Title, and Options opens an <see cref="OptionsMenu"/> in place of the main page. Add the scene to the
/// game's viewport, and show the menu only in the menu mode. Each time the menu is shown, it starts on its main page
/// with Resume focused.
/// </summary>
/// <remarks>
/// The scene must contain controls with the unique names <c>Main</c>, <c>Options</c> and <c>ReturnToTitle</c>, a
/// <see cref="CancelButton"/> with the unique name <c>Resume</c>, and an <see cref="OptionsMenu"/> with the unique name
/// <c>OptionsMenu</c>. The rest of its layout is free to change.
/// </remarks>
public partial class PauseMenu : CanvasLayer
{
    private Control _main = null!;
    private Button _resume = null!;
    private Button _options = null!;
    private OptionsMenu _optionsMenu = null!;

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
        _optionsMenu = GetNode<OptionsMenu>("%OptionsMenu");

        _resume.Pressed += () => ResumePressed?.Invoke();
        _options.Pressed += OpenOptions;
        GetNode<Button>("%ReturnToTitle").Pressed += () => ReturnToTitlePressed?.Invoke();
        _optionsMenu.Closed += CloseOptions;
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
}
