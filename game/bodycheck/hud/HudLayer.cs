using Godot;

namespace BodyCheck.Hud;

/// <summary>
/// A canvas layer of the <see cref="HeadsUpDisplay"/>, which contains some of its elements. Set
/// <see cref="Dithered"/> for elements that belong to the game's image, such as 3D models, which are drawn in a
/// <c>SubViewportContainer</c>. Leave it unset for 2D elements, such as pixel art and text, whose colours the dither
/// would change. The layer sets its own <c>Layer</c> when it is ready, so a value set in the editor is replaced.
/// </summary>
[GlobalClass]
public partial class HudLayer : CanvasLayer
{
    /// <summary>
    /// Whether the colour pass recolours this layer, and dithers it when dither is on. A dithered layer is drawn with
    /// the world's image, below the colour pass, and an undithered one with the interface, above it.
    /// </summary>
    [Export]
    public bool Dithered { get; set; }

    public override void _Ready() => Layer = (int)(Dithered ? CanvasRole.World : CanvasRole.Interface);
}
