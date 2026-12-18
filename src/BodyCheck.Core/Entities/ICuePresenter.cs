namespace BodyCheck.Core.Entities;

/// <summary>
/// A node in an entity's visual that presents the entity's cues, such as by playing a sound. Implement it on a node's
/// script and put the node anywhere under the visual's root. The <see cref="Entity"/> finds the node when it is
/// created, and calls <see cref="Present"/> with each cue that it raises, for as long as it owns the visual.
/// </summary>
public interface ICuePresenter
{
    /// <summary>
    /// Presents <paramref name="cue"/>, on the tick that its moment occurs. Ignore a cue that this node has nothing for.
    /// </summary>
    void Present(EntityCue cue);
}
