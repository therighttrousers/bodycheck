using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>A platform that a <c>PlatformController</c> moves along a path. Bodies on it move with it.</summary>
public partial class PlatformEntity : Entity
{
    #region Properties for AnimationTree advancement expressions
    /// <summary>
    /// How hard the platform works against what pushes it, from 0 to 1. A load and an obstacle push it, as does being
    /// off its line. Moving along its line doesn't count, nor does a load carrying it the way it goes. The controller
    /// sets it, smoothing it over time. The animation reads it.
    /// </summary>
    public float Strain { get; set; }
    #endregion

    /// <summary>
    /// Creates a platform. Supply a tuning from <see cref="BodyTuning.Platform(Vector2I)"/>, which sizes the platform
    /// to its map.
    /// </summary>
    public PlatformEntity(string id, BodyTuning tuning, Node3D? visual = null)
        : base(id, tuning, visual)
    {
    }
}
