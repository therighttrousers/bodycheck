namespace BodyCheck;

/// <summary>
/// The canvas layers of a viewport, by the role of what is drawn on them, from bottom to top. Set a
/// <c>CanvasLayer</c>'s <c>Layer</c> to the value for its role, and it draws in the right order among the others,
/// whichever of them the viewport contains.
/// </summary>
public enum CanvasRole
{
    /// <summary>
    /// A pass that changes only the image of the 3D world, such as the warping of space, and none of the 2D nodes, which
    /// are drawn over it.
    /// </summary>
    WorldPostProcess = -1,

    /// <summary>
    /// Godot's default canvas layer, which contains the 2D nodes that are not in a canvas layer of their own. It is
    /// for the world's image and what belongs to it, such as the letterbox, which <see cref="PostProcess"/> changes
    /// along with the world.
    /// </summary>
    World = 0,

    /// <summary>A pass that changes everything drawn below it, such as the colour pass.</summary>
    PostProcess = 1,

    /// <summary>The game's interface, such as dialogue and menus, which no <see cref="PostProcess"/> changes.</summary>
    Interface = 2,

    /// <summary>
    /// What covers the rest of the <see cref="Interface"/> until the player answers it, such as a confirmation. It needs
    /// a layer of its own, because Godot doesn't draw a canvas layer above its parent's if both have the same number.
    /// </summary>
    Modal = 3,

    /// <summary>Debugging information and errors, which nothing covers.</summary>
    Debug = 4,
}
