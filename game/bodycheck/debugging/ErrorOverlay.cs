using System.Collections.Generic;

using Godot;

namespace BodyCheck.Debugging;

/// <summary>
/// Shows the errors from the last time the game read its levels and configuration files, in a panel along the bottom
/// of the screen. It is hidden when there are no errors.
/// </summary>
/// <remarks>
/// The errors don't stop the game from loading. The game keeps playing with the last good worlds or the current
/// configuration, so a mistake in a file doesn't stop play. Like <see cref="DebugOverlay"/>, it belongs in the window's
/// own viewport, so it is drawn at the window's full resolution.
/// </remarks>
public partial class ErrorOverlay : CanvasLayer
{
    /// <summary>The label that shows the errors, wrapped at word boundaries to the panel's width.</summary>
    private readonly Label _label = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>Creates the overlay, hidden.</summary>
    public ErrorOverlay()
    {
        Visible = false;
        // Draw above the default canvas layer, which is 1, so that the errors are not covered.
        Layer = 2;

        _label.AddThemeColorOverride("font_color", new Color(1, 0.45f, 0.4f));
        _label.AddThemeFontSizeOverride("font_size", 16);

        // Pass mouse clicks through the panel to the game.
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.75f),
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        });
        panel.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        // Grow upwards from the bottom edge, so that the panel stays on screen as the text grows.
        panel.GrowVertical = Control.GrowDirection.Begin;
        panel.AddChild(_label);
        AddChild(panel);
    }

    /// <summary>
    /// Shows <paramref name="errors"/>, one per line, in place of any shown before. Hides the overlay if there are
    /// none.
    /// </summary>
    /// <param name="errors">The messages to show. Supply an empty list to hide the overlay.</param>
    public void ShowErrors(IReadOnlyList<string> errors)
    {
        _label.Text = string.Join("\n", errors);
        Visible = errors.Count > 0;
    }
}
