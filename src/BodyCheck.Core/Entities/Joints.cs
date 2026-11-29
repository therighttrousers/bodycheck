using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>Makes the joints that connect bodies, such as a walker's grip on the ground.</summary>
internal static class Joints
{
    /// <summary>
    /// Returns a joint with no limits, so that only its motors move the bodies it connects. Call <see cref="Anchor"/>
    /// to connect it before enabling a motor.
    /// </summary>
    public static Generic6DofJoint3D FreeJoint()
    {
        var joint = new Generic6DofJoint3D { ExcludeNodesFromCollision = false };
        foreach (var flag in (ReadOnlySpan<Generic6DofJoint3D.Flag>)
            [Generic6DofJoint3D.Flag.EnableLinearLimit, Generic6DofJoint3D.Flag.EnableAngularLimit])
        {
            joint.SetFlagX(flag, false);
            joint.SetFlagY(flag, false);
            joint.SetFlagZ(flag, false);
        }
        return joint;
    }

    /// <summary>
    /// Moves <paramref name="joint"/> to <paramref name="point"/>, a global position, and connects it to
    /// <paramref name="nodeA"/> and <paramref name="nodeB"/>. Pass null for the world, as for tiles: the joint still
    /// acts against it. The nodes must be in the joint's scene tree.
    /// </summary>
    public static void Anchor(Generic6DofJoint3D joint, Node3D? nodeA, Node3D? nodeB, Vector3 point)
    {
        // Godot fixes the joint's place in each body when a node path changes, from where the joint is, so the joint
        // moves first.
        joint.GlobalTransform = new Transform3D(Basis.Identity, point);
        // Both paths are cleared before being set, so that each call rebuilds the joint even when neither node has
        // changed.
        joint.NodeA = new NodePath();
        joint.NodeB = new NodePath();
        if (nodeA is not null) joint.NodeA = joint.GetPathTo(nodeA);
        if (nodeB is not null) joint.NodeB = joint.GetPathTo(nodeB);
    }
}
