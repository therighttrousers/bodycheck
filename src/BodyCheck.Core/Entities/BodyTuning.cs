using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The physical properties of a body: its size, mass, friction, collision layers, whether it can be carried, and
/// whether the player can phase through it. Start from a preset, such as <see cref="Player"/>, or copy one with
/// <c>with</c>. A function that reads a feature reads it when used, so a change applies at once. Mass and engine
/// friction are the exception: the engine stores them, so they apply at the next tick.
/// </summary>
public sealed record BodyTuning
{
    /// <summary>Insets a platform's box by about a pixel, so that it doesn't catch on the tiles it meets.</summary>
    private static readonly Vector2 PlatformMargin = new(1.5f / Constants.TilePixels, 1f / Constants.TilePixels);

    /// <summary>Half the size of the body's box, in tiles. Should be positive.</summary>
    public required Vector2 HalfSize { get; init; }

    /// <summary>
    /// Half the depth of the body's box along Z, in tiles. The default fits inside one strip. Use
    /// <see cref="BothStripsHalfDepth"/> for a body that spans both.
    /// </summary>
    public float HalfDepth { get; init; } = 0.4f;

    /// <summary>
    /// The Z that the world places the body at: the middle of a strip, or <see cref="Constants.StripBoundaryZ"/> for a
    /// body that spans both.
    /// </summary>
    public float StartZ { get; init; } = Constants.ForegroundZ;

    /// <summary>
    /// The half depth of a body that spans both strips. At <see cref="Constants.StripBoundaryZ"/>, its front and back
    /// align with those of bodies with the default depth in each strip.
    /// </summary>
    private const float BothStripsHalfDepth = 0.9f;

    /// <summary>
    /// The point of the box where the visual's origin sits, as a fraction of the box's full size from its centre.
    /// (0, -0.5) is the bottom centre. The world also places the body by this point, at the same point of its map box,
    /// which is usually larger than the body.
    /// </summary>
    public Vector2 Anchor { get; init; } = new(0, -0.5f);

    /// <summary>
    /// The body's mass, which the world reads when the features change, before any entity steps. Supply a function that
    /// returns a positive mass. Callers should read <see cref="RigidBody3D.Mass"/> instead of calling this.
    /// </summary>
    public required Func<float> Mass { get; init; }

    /// <summary>
    /// The linear drag coefficient. The drag force is minus <c>Drag</c> times the velocity. Should be zero or positive.
    /// </summary>
    public float Drag { get; init; } = 0.375f;

    /// <summary>
    /// The layer the body is on, which should be a single bit in <see cref="PhysicsLayer.EntityCollisionMask"/>. Other
    /// bodies' masks decide whether they collide with it.
    /// </summary>
    public required PhysicsLayer CollisionLayer { get; init; }

    /// <summary>The layers the body collides with.</summary>
    public PhysicsLayer CollisionMask { get; init; } = PhysicsLayer.DefaultCollisionMask;

    /// <summary>
    /// The friction of the body's physics material. Where two bodies touch, the engine uses the smaller coefficient,
    /// unless one is rough. A <see cref="PlayerEntity"/> uses <see cref="GroundFriction"/> while it stands on the
    /// ground, and this otherwise.
    /// </summary>
    public Func<float> EngineFriction { get; init; } = () => 0;

    /// <summary>
    /// The rough friction that a <see cref="PlayerEntity"/> uses while it stands on the ground and doesn't slip, or
    /// null to use <see cref="EngineFriction"/>.
    /// </summary>
    public Func<float>? GroundFriction { get; init; }

    /// <summary>
    /// The most force with which this body steadies what it carries, or null if it steadies none. It is a motor's
    /// limit, not a fixed force. The motor matches a carried body's centre to this body's speed, like a hand behind the
    /// head, so that friction at its base needn't, and it doesn't tip. See docs/designs/movement.md#carrying.
    /// </summary>
    public Func<float>? CarrySteadying { get; init; }

    /// <summary>
    /// The most torque with which this body levels what it carries, or null if it levels none. It acts only while this
    /// body steadies what it carries. See docs/designs/movement.md#carrying.
    /// </summary>
    public Func<float>? CarryTorque { get; init; }

    /// <summary>
    /// Whether this body can be carried: whether the body it rests on steadies it, and counts it as carried. Set this
    /// to false, such as for the player, to stop that. Friction acts between the two bodies either way.
    /// </summary>
    public bool CanBeCarried { get; init; } = true;

    /// <summary>
    /// Whether the player can phase through this body, which makes it a phase's target. Set this to false for a body
    /// the player can't phase through, such as a door.
    /// </summary>
    public bool CanBePhased { get; init; } = true;

    /// <summary>Whether the body is locked against moving along X, so that it stays in place on that axis.</summary>
    public bool AxisLockLinearX { get; init; }
    /// <summary>Whether the body is locked against moving along Y, so that it stays in place on that axis.</summary>
    public bool AxisLockLinearY { get; init; }
    /// <summary>
    /// Whether the body is locked against turning about Z, so that it stays upright. Set this to false to let it tilt.
    /// </summary>
    public bool AxisLockAngularZ { get; init; } = true;

    /// <summary>The tuning for the player's body, which walks on the ground and can't be carried by others.</summary>
    public static BodyTuning Player { get; } = new()
    {
        HalfSize = new(0.4f, 0.9f),
        Mass = () => Features.Current.PlayerMass,
        CollisionLayer = PhysicsLayer.Character,
        CanBeCarried = false,
        GroundFriction = () => Features.Current.PlayerGroundFriction,
        CarrySteadying = () => Features.Current.PlayerCarrySteadying,
        CarryTorque = () => Features.Current.PlayerCarryTorque,
    };

    /// <summary>
    /// The tuning for a robot's body, which walks and can be carried. It doesn't steady what it carries.
    /// </summary>
    public static BodyTuning Robot { get; } = new()
    {
        HalfSize = new(0.4f, 0.9f),
        Mass = () => Features.Current.RobotMass,
        EngineFriction = () => Features.Current.RobotEngineFriction,
        CollisionLayer = PhysicsLayer.Character,
    };

    /// <summary>
    /// The tuning for a platform that covers <paramref name="mapSize"/> tiles. It is smaller than its map box by
    /// <see cref="PlatformMargin"/> on each side, and its mass scales with the map's width. It can't be carried, so
    /// that the player can't wear a platform that comes down on its head. It spans both strips.
    /// </summary>
    /// <param name="mapSize">The map's size in tiles. Should be positive.</param>
    public static BodyTuning Platform(Vector2I mapSize) => new()
    {
        HalfSize = (Vector2)mapSize / 2f - PlatformMargin,
        HalfDepth = BothStripsHalfDepth,
        StartZ = Constants.StripBoundaryZ,
        Anchor = Vector2.Zero,
        Mass = () => mapSize.X * Features.Current.PlatformMassPerTile,
        EngineFriction = () => Features.Current.PlatformEngineFriction,
        CollisionLayer = PhysicsLayer.Character,
        CanBeCarried = false,
    };

    /// <summary>The tuning for the block that the player spawns. It is a unit box that can tilt.</summary>
    public static BodyTuning PlayerBlock { get; } = new()
    {
        HalfSize = new(0.5f, 0.5f),
        Mass = () => Features.Current.PlayerBlockMass,
        EngineFriction = () => Features.Current.PlayerBlockEngineFriction,
        CollisionLayer = PhysicsLayer.Prop,
        AxisLockAngularZ = false,
    };

    /// <summary>
    /// The tuning for a vertical door that covers <paramref name="mapSize"/> tiles. The door is locked on X, so that
    /// nothing pushes it sideways. Its mask leaves out tiles, so that it can hide in them, and includes the door stops.
    /// It can't be carried, so that the player can't carry a door, and can't be phased. It spans both strips.
    /// </summary>
    /// <param name="mapSize">The door's size in tiles. Should be positive.</param>
    public static BodyTuning VerticalDoor(Vector2I mapSize) => new()
    {
        HalfSize = (Vector2)mapSize / 2f,
        HalfDepth = BothStripsHalfDepth,
        StartZ = Constants.StripBoundaryZ,
        Anchor = Vector2.Zero,
        Mass = () => mapSize.X * mapSize.Y * Features.Current.DoorMassPerTile,
        CollisionLayer = PhysicsLayer.Character,
        CollisionMask = PhysicsLayer.EntityCollisionMask | PhysicsLayer.DoorStop,
        CanBeCarried = false,
        CanBePhased = false,
        AxisLockLinearX = true,
    };

    /// <summary>
    /// The tuning for a block in the level, other than the player's own block. It is a unit box that can tilt.
    /// </summary>
    public static BodyTuning Block { get; } = new()
    {
        HalfSize = new(0.5f, 0.5f),
        Mass = () => Features.Current.BlockMass,
        EngineFriction = () => Features.Current.BlockEngineFriction,
        CollisionLayer = PhysicsLayer.Prop,
        AxisLockAngularZ = false,
    };

    /// <summary>
    /// A lampfly. It is in the background strip, so a player in the foreground passes in front of it.
    /// </summary>
    public static BodyTuning Lampfly { get; } = new()
    {
        HalfSize = new(0.4f, 0.35f),
        Mass = () => Features.Current.LampflyMass,
        EngineFriction = () => Features.Current.LampflyEngineFriction,
        StartZ = Constants.BackgroundZ,
        CollisionLayer = PhysicsLayer.Prop,
    };

    /// <summary>
    /// A background prop that fills a box of <paramref name="mapSize"/> tiles in the background strip. It is solid
    /// there, and can't be carried or phased. Freeze it, so that it stays where it is.
    /// </summary>
    public static BodyTuning BackgroundProp(Vector2I mapSize) => new()
    {
        HalfSize = (Vector2)mapSize / 2f,
        Anchor = Vector2.Zero,
        Mass = () => 1,
        StartZ = Constants.BackgroundZ,
        CollisionLayer = PhysicsLayer.Prop,
        CanBeCarried = false,
        CanBePhased = false,
    };

    /// <summary>
    /// A power cell, whose box fits its model. It collides with nothing, so that it can be inside its dock. Freeze it,
    /// so that it stays where it is.
    /// </summary>
    public static BodyTuning PowerCell { get; } = new()
    {
        HalfSize = new(0.125f, 0.125f),
        HalfDepth = 0.125f,
        Anchor = Vector2.Zero,
        Mass = () => 1,
        StartZ = Constants.BackgroundZ,
        CollisionLayer = PhysicsLayer.None,
        CollisionMask = PhysicsLayer.None,
        CanBeCarried = false,
        CanBePhased = false,
    };
}
