using System;

using Godot;

namespace BodyCheck.Hud;

/// <summary>
/// The player's health, drawn as a row of segments in a frame, with one segment per unit of maximum health. A lit
/// segment is a unit that the player has, and an unlit segment is a unit that the player has lost. It is the root of
/// <c>assets/hud/health_bar.tscn</c>, where an artist lays it out for 4 units of health. Each kind of segment is a
/// texture that a <see cref="TextureRect"/> tiles, so a segment is as wide as its texture. The frame is a nine-patch,
/// so it stretches around the segments. As the maximum changes, the bar grows or shrinks to the right, and the frame's
/// margins around the segments stay as the artist laid them out. Under continuous damage, the rightmost lit segments
/// flicker together, in real time, one for each source of the damage, to show the units that the damage will take next. Call <see cref="SetHealth"/> to change what
/// it shows.
/// </summary>
[GlobalClass]
public partial class HealthBar : Control
{
    /// <summary>How long the flickering segment stays lit, and then unlit, in milliseconds of real time.</summary>
    private const ulong FlickerHalfPeriod = 62;

    // How much wider the frame is than the segments, as laid out in the scene.
    private float _frameMargins;

    private int _health = -1;
    private int _maxHealth = -1;
    private int _flickering;
    private int _litShown = -1;

    /// <summary>
    /// The frame, drawn by a progress bar's under texture with nine-patch stretch, and only by that texture.
    /// </summary>
    [Export]
    public TextureProgressBar Frame { get; set; } = null!;

    /// <summary>The unlit segments, tiled. Its texture is one segment wide, including the gap to the next segment.</summary>
    [Export]
    public TextureRect UnlitSegments { get; set; } = null!;

    /// <summary>
    /// The lit segments, tiled over the unlit ones from the same left edge. Its texture is as wide as the unlit
    /// segments' texture.
    /// </summary>
    [Export]
    public TextureRect LitSegments { get; set; } = null!;

    public override void _Ready() => _frameMargins = Frame.Size.X - UnlitSegments.Size.X;

    /// <summary>
    /// Shows <paramref name="health"/> lit segments out of <paramref name="maxHealth"/>, resizing the bar if the maximum
    /// changed. The rightmost <paramref name="continuousDamageSources"/> lit segments flicker, or all of them if there are
    /// fewer. Calling it with what it already shows costs nothing, so it can be called every frame.
    /// </summary>
    public void SetHealth(int health, int maxHealth, int continuousDamageSources)
    {
        _health = health;
        _flickering = continuousDamageSources;
        if (maxHealth != _maxHealth)
        {
            _maxHealth = maxHealth;
            UnlitSegments.Size = new Vector2(maxHealth * SegmentWidth, UnlitSegments.Size.Y);
            Frame.Size = new Vector2(UnlitSegments.Size.X + _frameMargins, Frame.Size.Y);
            CustomMinimumSize = Frame.Size;
        }
        ShowLitSegments();
    }

    public override void _Process(double delta)
    {
        if (_flickering > 0)
        {
            ShowLitSegments();
        }
    }

    private float SegmentWidth => UnlitSegments.Texture.GetWidth();

    /// <summary>Sets the width of the lit segments from the health, less the flickering segments while they are unlit.</summary>
    private void ShowLitSegments()
    {
        bool flickeredOff = Time.GetTicksMsec() / FlickerHalfPeriod % 2 == 1;
        int lit = Math.Max(0, _health - (flickeredOff ? _flickering : 0));
        if (lit == _litShown)
        {
            return;
        }
        _litShown = lit;
        LitSegments.Size = new Vector2(lit * SegmentWidth, LitSegments.Size.Y);
    }
}
