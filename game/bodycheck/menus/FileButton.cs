using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The container for a save slot button that represents an existing save file, which is the root of
/// <c>assets/menus/file_button.tscn</c>. Set its text after it enters the tree.
/// </summary>
/// <remarks>
/// The scene must contain controls with the unique names <c>StartButton</c>, <c>LocationLabel</c>,
/// <c>LastPlayedLabel</c>, <c>DurationLabel</c>, and <c>DeleteButton</c>. The rest of its layout is free to change.
/// </remarks>
public partial class FileButton : FileButtonBase
{
    private Label _location = null!;
    private Label _lastPlayed = null!;
    private Label _duration = null!;

    public override void _Ready()
    {
        base._Ready();
        _location = GetNode<Label>("%LocationLabel");
        _lastPlayed = GetNode<Label>("%LastPlayedLabel");
        _duration = GetNode<Label>("%DurationLabel");
        DeleteButton = GetNode<Button>("%DeleteButton");
        // The labels show a save's data, which isn't text to translate.
        _location.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _lastPlayed.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _duration.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
    }

    /// <summary>The button that's meant to delete the slot's save file.</summary>
    public Button DeleteButton { get; private set; } = null!;

    /// <summary>Where the save was made.</summary>
    public string Location
    {
        get => _location.Text;
        set => _location.Text = value;
    }

    /// <summary>When the save was last played.</summary>
    public string LastPlayed
    {
        get => _lastPlayed.Text;
        set => _lastPlayed.Text = value;
    }

    /// <summary>How long the save has been played.</summary>
    public string Duration
    {
        get => _duration.Text;
        set => _duration.Text = value;
    }
}
