using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A toggle that switches the game's window between fullscreen and windowed. It shows the window's mode, also when
/// something else changes it, such as Alt+Enter. The mode is the window's own, so it lasts until the game quits, and it isn't saved. The toggle is disabled
/// while the game runs in the editor's Game tab, because Godot ignores changes to the mode of a window embedded there.
/// </summary>
[GlobalClass]
public partial class FullscreenToggle : CheckButton
{
    public override void _Ready()
    {
        if (Engine.IsEmbeddedInEditor())
        {
            Disabled = true;
            Text = "Fullscreen (disabled by editor)";
        }
        Toggled += SetFullscreen;
        VisibilityChanged += ShowWindowMode;
        ShowWindowMode();
    }

    // Changing the window's mode resizes it. The window outlives this toggle, so the toggle unsubscribes on leaving.
    public override void _EnterTree() => GetWindow().SizeChanged += ShowWindowMode;

    public override void _ExitTree() => GetWindow().SizeChanged -= ShowWindowMode;

    /// <summary>Sets the toggle from the window's mode, without setting the mode again.</summary>
    private void ShowWindowMode()
    {
        SetPressedNoSignal(GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen);
    }

    // The menu is in a SubViewport, which isn't a Window, so GetWindow returns the game's window.
    private void SetFullscreen(bool fullscreen) =>
        GetWindow().Mode = fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
}
