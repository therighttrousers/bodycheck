using System;

using Godot;

namespace BodyCheck.Overlays;

/// <summary>
/// Black bars across the top and bottom of the game's viewport, shown when a cutscene takes away the player's control.
/// Set <see cref="Shown"/> to slide the bars in or out. The bars are part of the game's image, and the other overlays
/// draw over them.
/// </summary>
public partial class Letterbox : CanvasLayer
{
    /// <summary>The height of each bar, in pixels of the game's viewport, when fully slid in.</summary>
    private const int BarHeight = 24;

    /// <summary>How long, in real seconds, a bar takes to slide fully in or out.</summary>
    private const float SlideTime = 0.25f;

    /// <summary>The bar along the top edge. It ignores the mouse, so it never blocks clicks on the game.</summary>
    private readonly ColorRect _top = new() { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
    /// <summary>The bar along the bottom edge. It ignores the mouse, like the top bar.</summary>
    private readonly ColorRect _bottom = new() { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };

    /// <summary>How far the bars have slid in: 0 when hidden, 1 when fully shown.</summary>
    private float _amount;

    /// <summary>Creates the bars hidden, so they appear only once <see cref="Shown"/> is set.</summary>
    public Letterbox()
    {
        Layer = 0; // Below the colour pass, which is on 1.

        _top.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        AddChild(_top);

        _bottom.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        // Grow upwards, so the bar stays against the bottom edge when its height changes.
        _bottom.GrowVertical = Control.GrowDirection.Begin;
        AddChild(_bottom);

        SetBarHeights();
    }

    /// <summary>
    /// Whether the bars should be shown. Set this to slide the bars in (true) or out (false). It starts false.
    /// </summary>
    public bool Shown { get; set; }

    /// <summary>Moves the bars towards <see cref="Shown"/> by the time that has passed this frame.</summary>
    public override void _Process(double delta)
    {
        // Divide out the time scale, so the bars slide at real-time speed when the game is slowed or sped up.
        float realDt = (float)(delta / Engine.TimeScale);
        float amount = Mathf.MoveToward(_amount, Shown ? 1 : 0, realDt / SlideTime);
        if (amount != _amount)
        {
            _amount = amount;
            SetBarHeights();
        }
    }

    /// <summary>
    /// Sets each bar's height from the slide amount. Hides both bars when they have no height, so that they draw
    /// nothing.
    /// </summary>
    private void SetBarHeights()
    {
        // Round to whole pixels, so the bars' edges stay sharp.
        int height = (int)MathF.Round(BarHeight * _amount);
        _top.OffsetBottom = height;
        _bottom.OffsetTop = -height;
        _top.Visible = _bottom.Visible = height > 0;
    }
}
