using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A toggle that switches the game's window between fullscreen and windowed. It shows the window's mode each time it is
/// shown. The mode is the window's own, so it lasts until the game quits, and it isn't saved. The toggle is disabled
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
            TooltipText = "The editor's Game tab can't go fullscreen. Run the game on its own to use this.";
        }
        Toggled += SetFullscreen;
        VisibilityChanged += ShowWindowMode;
        ShowWindowMode();
    }

    /// <summary>Sets the toggle from the window's mode, without setting the mode again.</summary>
    private void ShowWindowMode()
    {
        SetPressedNoSignal(GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen);
    }

    // The menu is in a SubViewport, which isn't a Window, so GetWindow returns the game's window.
    private void SetFullscreen(bool fullscreen) =>
        GetWindow().Mode = fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
}
