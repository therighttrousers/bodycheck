using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>An entity that can be turned on and off and show strain.</summary>
public partial class StrainingEntity(string id, BodyTuning tuning, Node3D? visual = null) : Entity(id, tuning, visual)
{
    #region Properties for AnimationTree advancement expressions
    /// <summary>Whether the entity has been turned on.</summary>
    public bool IsOn { get; set; }
    /// <summary>How hard the entity is working, from 0 to 1.</summary>
    public float Strain { get; set; }
    #endregion
}
