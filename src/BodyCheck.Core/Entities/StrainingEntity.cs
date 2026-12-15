using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>A <see cref="SwitchEntity"/> that can show strain.</summary>
public partial class StrainingEntity(string id, BodyTuning tuning, Node3D? visual = null)
    : SwitchEntity(id, tuning, visual)
{
    #region Properties for AnimationTree advancement expressions
    /// <summary>How hard the entity is working, from 0 to 1.</summary>
    public float Strain { get; set; }
    #endregion
}
