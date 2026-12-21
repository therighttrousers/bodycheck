namespace BodyCheck.Menus;

/// <summary>
/// The container for a save slot button that represents a not-yet-created save file, which is the root of
/// <c>assets/menus/file_new_button.tscn</c>. This is currently a placeholder for something with more elaborate look
/// and behavior; for example, we might add an "undo file delete" button.
/// </summary>
/// <remarks>
/// The scene must contain a control with the unique name <c>StartButton</c>. The rest of its layout is free to change.
/// </remarks>
public partial class FileNewButton : FileButtonBase
{
    public override void _Ready()
    {
        base._Ready();
    }
}
