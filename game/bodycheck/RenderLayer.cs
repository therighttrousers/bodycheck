using System;

namespace BodyCheck;

/// <summary>
/// The render layers of what is drawn in 3D. The values are bit flags, matching Godot's <c>VisualInstance3D.Layers</c>,
/// <c>Camera3D.CullMask</c> and <c>Light3D.ShadowCasterMask</c>. They reduce the drawing load when showing the map
/// (which is just the game, zoomed out), and let a light exclude the front tiles from its shadows. Keep the layers in
/// sync with the layer names in project.godot. A test checks them.
/// </summary>
[Flags]
public enum RenderLayer : uint
{
    None = 0,

    /// <summary>Godot's own default layer, for what only the play view draws.</summary>
    Default = 1 << 0,

    /// <summary>What the map draws. Put something on this layer only if the map should show it.</summary>
    InMap = 1 << 1,

    /// <summary>What only the map draws, such as the shroud. The play camera leaves this layer out.</summary>
    MapOnly = 1 << 2,

    /// <summary>The front tiles, which the map and the play view both draw.</summary>
    FrontTiles = 1 << 3,
}
