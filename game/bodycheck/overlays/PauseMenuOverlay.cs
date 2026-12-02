using System;

using BodyCheck.Core;

using Godot;

namespace BodyCheck.Overlays;

/// <summary>
/// The pause menu, shown while the game is in the menu mode. It is a placeholder that shows only a label, centred in
/// the game's viewport whatever its size. It draws on a layer above the colour pass. The scene that adds it sets its
/// visibility.
/// </summary>
public partial class PauseMenuOverlay : CanvasLayer
{
    /// <summary>
    /// Builds the menu's layout: a panel, centred in the game's viewport, with a label. The menu starts visible, so the
    /// scene hides it until it is needed.
    /// </summary>
    public PauseMenuOverlay()
    {
        Layer = 2; // Above the colour pass, so the dither leaves it alone.

        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.5f, 0.5f, 0.4f, 0.6f),
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
            AntiAliasing = false,
        });
        center.AddChild(panel);

        var label = new Label()
        {
            Text = "Paused (menu placeholder)",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        panel.AddChild(label);
    }

    /// <summary>Keeps the menu processing while the game is paused.</summary>
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }
}
