using Godot;

namespace BodyCheck.Hud;

/// <summary>
/// The player's health, drawn as a row of segments in a frame, with one segment per unit of maximum health. A lit
/// segment is a unit that the player has, and an unlit segment is a unit that the player has lost. It is the root of
/// <c>assets/hud/health_bar.tscn</c>, where an artist lays it out for 4 units of health. Each kind of segment is a
/// texture that a <see cref="TextureRect"/> tiles, so a segment is as wide as its texture. The frame is a nine-patch,
/// so it stretches around the segments. As the maximum changes, the bar grows or shrinks to the right, and the frame's
/// margins around the segments stay as the artist laid them out. Call <see cref="SetHealth"/> to change what it shows.
/// </summary>
[GlobalClass]
public partial class HealthBar : Control
{
    // How much wider the frame is than the segments, as laid out in the scene.
    private float _frameMargins;

    private int _health = -1;
    private int _maxHealth = -1;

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
    /// changed. Calling it with what it already shows costs nothing, so it can be called every frame.
    /// </summary>
    public void SetHealth(int health, int maxHealth)
    {
        if (health == _health && maxHealth == _maxHealth)
        {
            return;
        }
        _health = health;
        _maxHealth = maxHealth;
        float segmentWidth = UnlitSegments.Texture.GetWidth();
        UnlitSegments.Size = new Vector2(maxHealth * segmentWidth, UnlitSegments.Size.Y);
        LitSegments.Size = new Vector2(health * segmentWidth, LitSegments.Size.Y);
        Frame.Size = new Vector2(UnlitSegments.Size.X + _frameMargins, Frame.Size.Y);
        CustomMinimumSize = Frame.Size;
    }
}
