using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>An entity that can be turned on and off.</summary>
public partial class SwitchEntity(string id, BodyTuning tuning, Node3D? visual = null) : Entity(id, tuning, visual)
{
    #region Properties for AnimationTree advancement expressions
    /// <summary>Whether the entity has been turned on.</summary>
    public bool IsOn { get; set; }
    #endregion
}
