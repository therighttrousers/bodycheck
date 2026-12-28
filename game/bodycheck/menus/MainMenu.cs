using System;

using BodyCheck.Input;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The main menu, which is the root of <c>assets/menus/main_menu.tscn</c>. Its main page shows the game's title, and
/// offers Start, Options and Quit. Start opens a <see cref="FileSelectMenu"/>, and Options an <see cref="OptionsMenu"/>,
/// in place of the main page. Set <see cref="Input"/>, and add the scene to a viewport of the game's resolution. The menu
/// starts on its main page with Start focused.
/// </summary>
/// <remarks>
/// The scene must contain controls with the unique names <c>Main</c>, <c>Start</c>, <c>Options</c> and <c>Quit</c>, a
/// <see cref="FileSelectMenu"/> with the unique name <c>FileSelectMenu</c>, and an <see cref="OptionsMenu"/> with the
/// unique name <c>OptionsMenu</c>. The rest of its layout is free to change.
/// </remarks>
public partial class MainMenu : CanvasLayer
{
    private Control _main = null!;
    private Button _start = null!;
    private Button _options = null!;
    private FileSelectMenu _fileSelectMenu = null!;
    private OptionsMenu _optionsMenu = null!;

    /// <summary>
    /// The game's input, whose bindings the options change. Set it before adding the menu to the tree. It must last as
    /// long as the menu.
    /// </summary>
    public GameInput Input { get; set; } = null!;

    /// <summary>
    /// Raised with the save slot when the player chooses one in the file select menu. The menu doesn't start the game
    /// itself.
    /// </summary>
    public event Action<int>? GameStarted;

    /// <summary>Raised when the player presses Quit. The menu doesn't quit the game itself.</summary>
    public event Action? QuitPressed;

    /// <summary>Raised when a submenu opens, so that the menu's owner can play <see cref="MenuStyle"/>'s effect.</summary>
    public event Action? SubmenuOpening;

    /// <summary>Raised when a submenu closes, so that the menu's owner can play <see cref="MenuStyle"/>'s effect.</summary>
    public event Action? SubmenuClosing;

    public override void _Ready()
    {
        Layer = (int)CanvasRole.Interface;

        _main = GetNode<Control>("%Main");

        _start = GetNode<Button>("%Start");
        _options = GetNode<Button>("%Options");
        Button quit = GetNode<Button>("%Quit");

        _start.Pressed += OpenFileSelect;
        _fileSelectMenu = GetNode<FileSelectMenu>("%FileSelectMenu");
        _fileSelectMenu.GameStarted += slot => GameStarted?.Invoke(slot);
        _fileSelectMenu.ClosePressed += CloseFileSelect;
        _fileSelectMenu.Visible = false;

        _options.Pressed += OpenOptions;
        _optionsMenu = GetNode<OptionsMenu>("%OptionsMenu");
        _optionsMenu.UseInput(Input);
        _optionsMenu.Closed += CloseOptions;
        _optionsMenu.Visible = false;

        quit.Pressed += () => QuitPressed?.Invoke();

        _start.GrabFocus();
    }

    private void OpenFileSelect()
    {
        SubmenuOpening?.Invoke();
        _main.Visible = false;
        _fileSelectMenu.Open();
    }

    private void CloseFileSelect()
    {
        SubmenuClosing?.Invoke();
        _fileSelectMenu.Visible = false;
        _main.Visible = true;
        _start.GrabFocus();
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
