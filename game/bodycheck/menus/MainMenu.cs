using System;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The main menu, which is the root of <c>assets/menus/main_menu.tscn</c>. It shows the game's title, and its main page
/// offers Start, Options and Quit. Options opens an <see cref="OptionsMenu"/> in place of the main page. Add the scene
/// to a viewport of the game's resolution. The menu starts on its main page with Start focused.
/// </summary>
/// <remarks>
/// The scene must contain controls with the unique names <c>Main</c>, <c>Start</c>, <c>Options</c> and <c>Quit</c>,
/// and an <see cref="OptionsMenu"/> with the unique name <c>OptionsMenu</c>. The rest of its layout is free to change.
/// </remarks>
public partial class MainMenu : CanvasLayer
{
    private Control _main = null!;
    private Button _options = null!;
    private OptionsMenu _optionsMenu = null!;

    /// <summary>Raised when the player presses Start. The menu doesn't start the game itself.</summary>
    public event Action? StartPressed;

    /// <summary>Raised when the player presses Quit. The menu doesn't quit the game itself.</summary>
    public event Action? QuitPressed;

    public override void _Ready()
    {
        Layer = (int)CanvasRole.Interface;

        _main = GetNode<Control>("%Main");
        _options = GetNode<Button>("%Options");
        _optionsMenu = GetNode<OptionsMenu>("%OptionsMenu");

        Button start = GetNode<Button>("%Start");
        start.Pressed += () => StartPressed?.Invoke();
        _options.Pressed += OpenOptions;
        GetNode<Button>("%Quit").Pressed += () => QuitPressed?.Invoke();
        _optionsMenu.Closed += CloseOptions;

        _optionsMenu.Visible = false;
        start.GrabFocus();
    }

    private void OpenOptions()
    {
        _main.Visible = false;
        _optionsMenu.Open();
    }

    private void CloseOptions()
    {
        _optionsMenu.Visible = false;
        _main.Visible = true;
        _options.GrabFocus();
    }
}
