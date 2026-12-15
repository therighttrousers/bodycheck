using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The stages of a robot's laser: Off when it has no target, then Aiming, Locked and Firing. See
/// docs/designs/characters.md for the firing timeline.
/// </summary>
public enum LaserStage
{
    /// <summary>The laser isn't shown. The robot has no target, or is cooling down.</summary>
    Off,

    /// <summary>The robot has seen its target, and is aiming at it.</summary>
    Aiming,

    /// <summary>The laser's aim is fixed before it fires.</summary>
    Locked,

    /// <summary>
    /// The laser is firing where it was aimed when it locked. The beam no longer follows the target, and it damages
    /// what it hits.
    /// </summary>
    Firing,
}

/// <summary>
/// A robot's laser on one tick. <c>Origin</c> is where the beam starts, and <c>End</c> is where it stops: the first
/// thing it hits, or the end of its range. Both are in world coordinates. <c>Hit</c> is the entity that the beam stops
/// at, or null when it stops at a tile, at the end of its range, or the laser is off. <c>Progress</c> is how far
/// through the current stage the laser is, as a fraction of the stage's duration.
/// </summary>
public readonly record struct Laser(LaserStage Stage, float Progress, Vector3 Origin, Vector3 End, Entity? Hit);

/// <summary>
/// A robot's body: a walker with a laser. Its controller sets <see cref="RobotEntity.Laser"/> each tick, so that the
/// visual can draw it.
/// </summary>
public partial class RobotEntity : WalkerEntity
{
    /// <summary>
    /// The height of the laser above the robot's centre, in tiles, when its visual has no LaserOrigin node.
    /// </summary>
    private const float DefaultLaserHeight = 0.8f;

    private readonly float _laserHeight = DefaultLaserHeight;
    /// <summary>
    /// How far in front of the robot's position the laser starts, from the LaserOrigin node in the visual.
    /// </summary>
    private readonly float _laserForward;

    /// <summary>
    /// Creates a robot's body. If the visual has a LaserOrigin node, the laser starts from it. The node may be anywhere
    /// in the visual, and it is read in the model's rest pose, facing the camera, with any bone it hangs from at rest.
    /// Otherwise the laser starts a fixed height above the robot's centre.
    /// </summary>
    public RobotEntity(string id, BodyTuning tuning, Node3D? visual = null)
        : base(id, tuning, visual)
    {
        // The origin is read at its rest pose, so that the laser's start doesn't move with the animation.
        if (visual is not null && RestPosition(visual, "LaserOrigin") is Vector3 origin)
        {
            _laserHeight = origin.Y + AnchorOffset.Y;
            // The model faces +Z at rest, which turns to +X when the robot faces right, so Z is the forward distance.
            _laserForward = origin.Z;
        }
    }

    /// <summary>
    /// Returns where the laser starts, for a robot at its current position. Receives the robot's facing: -1 or 1 for
    /// left or right, or 0 when it faces the camera. Call this each tick, since the robot moves.
    /// </summary>
    public Vector3 LaserOrigin(float facing) => Position + new Vector3(facing * _laserForward, _laserHeight, 0);

    /// <summary>
    /// Returns the position of the node called <paramref name="name"/> in the space of <paramref name="visual"/>, or
    /// null if there is none. Bones count at their rest pose, not their animated pose.
    /// </summary>
    private static Vector3? RestPosition(Node3D visual, string name)
    {
        if (visual.FindChild(name, recursive: true, owned: false) is not Node3D node)
        {
            return null;
        }
        Transform3D toVisual = Transform3D.Identity;
        for (Node3D n = node; n != visual; n = n.GetParent<Node3D>())
        {
            // A bone attachment's transform follows the animation, so the skeleton's rest pose is used for it.
            Transform3D local = n is BoneAttachment3D bone && bone.GetParent() is Skeleton3D skeleton
                ? skeleton.GetBoneGlobalRest(bone.BoneIdx)
                : n.Transform;
            toVisual = local * toVisual;
        }
        return toVisual.Origin;
    }

    /// <summary>The laser after the robot's last tick. <c>RobotController</c> sets it each tick.</summary>
    public Laser Laser { get; set; }
}
