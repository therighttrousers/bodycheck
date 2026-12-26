using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// An <see cref="OptionButton"/> whose list also closes when the player clicks outside it. Use it for every drop-down in
/// the game's viewport, where Godot's own doesn't close. A subclass that overrides <see cref="_Ready"/> must call the
/// base method.
/// </summary>
[GlobalClass]
public partial class DropDown : OptionButton
{
    public override void _Ready()
    {
        // Godot closes a pop-up when the window behind it regains the focus, such as on a click outside the pop-up. But the
        // menu is in a SubViewport, which isn't a Window, so the list only loses the focus. Hiding it is deferred, as
        // Godot's own closing is, because the viewport is still changing the focus.
        PopupMenu list = GetPopup();
        list.FocusExited += () => list.CallDeferred(Window.MethodName.Hide);
    }
}
