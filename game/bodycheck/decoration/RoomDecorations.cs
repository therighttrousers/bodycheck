using Godot;

namespace BodyCheck.Decoration;

/// <summary>
/// The decorators that the asset library runs on each room of an environment. This node only contains them, so nothing
/// runs while it is in the tree. Add one to the scene as a child named <c>Decorations</c> of the scene's root node,
/// where the asset library reads it from.
/// </summary>
[GlobalClass]
public partial class RoomDecorations : Node
{
    /// <summary>The decorators to run, in order, on each room. None may be null.</summary>
    [Export] public Godot.Collections.Array<RoomDecorator> Decorators { get; set; } = [];
}
