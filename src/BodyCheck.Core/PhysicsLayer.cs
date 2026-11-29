namespace BodyCheck.Core;

/// <summary>
/// The physics layers that bodies and areas belong to, and that they collide with. The values are bit flags, so a mask
/// combines layers with <c>|</c>. The underlying type is <c>uint</c> to match Godot's collision layer properties. Keep
/// the layers in sync with the layer names in project.godot. A test checks them.
/// </summary>
[Flags]
public enum PhysicsLayer : uint
{
    None = 0,

    /// <summary>The walls, floors and tiles of a level, which don't move.</summary>
    Static = 1 << 0,

    /// <summary>A liquid, such as water.</summary>
    Liquid = 1 << 1,

    /// <summary>An area that detects bodies that enter it, such as a trigger.</summary>
    Trigger = 1 << 2,

    /// <summary>A movable body, such as a block.</summary>
    Prop = 1 << 3,

    /// <summary>The bodies of characters, such as the player and robots, and of platforms and doors.</summary>
    Character = 1 << 4,

    /// <summary>The invisible stops that limit how far a door moves. Only doors collide with this layer.</summary>
    DoorStop = 1 << 5,

    /// <summary>
    /// The layers that entity bodies are on. A body that should collide with entities includes these in its mask.
    /// </summary>
    EntityCollisionMask = Prop | Character,

    /// <summary>The layers that a body collides with by default: the static world and the entities.</summary>
    DefaultCollisionMask = Static | EntityCollisionMask,
}
