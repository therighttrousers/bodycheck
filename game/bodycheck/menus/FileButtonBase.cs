using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The container for any kind of save slot button.
/// </summary>
/// <remarks>
/// The corresponding scene must contain a button with the unique name <c>StartButton</c>.
/// </remarks>
public abstract partial class FileButtonBase : Control
{
    public override void _Ready()
    {
        StartButton = GetNode<Button>("%StartButton");
    }

    /// <summary>The button that's meant to start the game using the slot's save file.</summary>
    public Button StartButton { get; private set; } = null!;
}
