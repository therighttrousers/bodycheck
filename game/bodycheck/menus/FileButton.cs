using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The button for a save slot that contains a save, which is the root of <c>assets/menus/file_button.tscn</c>. Set its
/// text after it enters the tree.
/// </summary>
/// <remarks>
/// The scene must contain labels with the unique names <c>LocationLabel</c>, <c>LastPlayedLabel</c> and
/// <c>DurationLabel</c>. The rest of its layout is free to change.
/// </remarks>
public partial class FileButton : Button
{
    private Label _location = null!;
    private Label _lastPlayed = null!;
    private Label _duration = null!;

    public override void _Ready()
    {
        _location = GetNode<Label>("%LocationLabel");
        _lastPlayed = GetNode<Label>("%LastPlayedLabel");
        _duration = GetNode<Label>("%DurationLabel");
        // The labels show a save's data, which isn't text to translate.
        _location.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _lastPlayed.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _duration.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
    }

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
