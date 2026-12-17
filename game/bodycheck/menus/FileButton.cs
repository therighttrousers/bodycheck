using Godot;

namespace BodyCheck.Menus;

public partial class FileButton : Button
{
    private Label _location = null!;
    private Label _lastPlayed = null!;
    private Label _duration = null!;

    public static FileButton CreateSceneInstance()
    {
        PackedScene scene = GD.Load<PackedScene>("res://assets/menus/file_button.tscn");
        return scene.Instantiate<FileButton>();
    }

    public override void _Ready()
    {
        _location = GetNode<Label>("%LocationLabel");
        _lastPlayed = GetNode<Label>("%LastPlayedLabel");
        _duration = GetNode<Label>("%DurationLabel");
    }

    public string Location
    {
        get => _location.Text;
        set => _location.Text = value;
    }

    public string LastPlayed
    {
        get => _lastPlayed.Text;
        set => _lastPlayed.Text = value;
    }

    public string Duration
    {
        get => _duration.Text;
        set => _duration.Text = value;
    }
}
