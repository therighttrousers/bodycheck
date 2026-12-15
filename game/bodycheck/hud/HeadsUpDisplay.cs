using Godot;

namespace BodyCheck.Hud;

/// <summary>
/// The heads-up display: the fixed elements drawn over the world while the game is played, such as the save indicator
/// and the health bar.
/// It is the root of <c>assets/hud/hud.tscn</c>. Add an instance to the game's viewport, and call its methods when
/// what it shows happens. Its elements are in <see cref="HudLayer"/>s, which
/// decide whether the colour pass dithers them. How each element appears and disappears is an animation of
/// <see cref="Animations"/>, so an artist can change it in the editor.
/// </summary>
[GlobalClass]
public partial class HeadsUpDisplay : Node
{
    /// <summary>The animation that <see cref="ShowSaved"/> plays.</summary>
    public const string SavedAnimation = "saved";

    /// <summary>
    /// The animations of the HUD's elements. It must have an animation named <see cref="SavedAnimation"/>.
    /// </summary>
    [Export]
    public AnimationPlayer Animations { get; set; } = null!;

    /// <summary>
    /// The elements that the HUD hides when it is ready. The scene's <c>RESET</c> animation shows every element, so an
    /// artist can see them while laying them out, and the animation that shows an element in play makes it visible.
    /// </summary>
    [Export]
    public Godot.Collections.Array<CanvasItem> HideOnStart { get; set; } = [];

    /// <summary>The bar that <see cref="ShowHealth"/> updates.</summary>
    [Export]
    public HealthBar HealthBar { get; set; } = null!;

    public override void _Ready()
    {
        foreach (CanvasItem item in HideOnStart)
        {
            item.Visible = false;
        }
    }

    /// <summary>Shows that the game has been saved, by playing <see cref="SavedAnimation"/> from its start.</summary>
    public void ShowSaved()
    {
        // Play alone doesn't restart an animation that is already playing.
        Animations.Stop();
        Animations.Play(SavedAnimation);
    }

    /// <summary>
    /// Shows the player's health, <paramref name="health"/> units out of <paramref name="maxHealth"/>, and how many
    /// sources of continuous damage are on the player. Call it every frame: it redraws only when what it shows changes.
    /// </summary>
    public void ShowHealth(int health, int maxHealth, int continuousDamageSources) =>
        HealthBar.SetHealth(health, maxHealth, continuousDamageSources);
}
