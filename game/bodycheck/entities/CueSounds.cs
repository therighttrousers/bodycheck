using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Entities;

/// <summary>
/// Plays the sounds for the cues of the <see cref="Entity"/> above it in the scene tree. Each sound is a direct child
/// of this node: an <c>AudioStreamPlayer</c> or <c>AudioStreamPlayer3D</c> named after the <see cref="EntityCue"/> it
/// plays, such as <c>DoorOpened</c>. A child of another type, or a cue with no child, is silent.
/// </summary>
[GlobalClass]
public partial class CueSounds : Node3D
{
    /// <summary>
    /// The entity whose cues this node plays, or null when no <see cref="Entity"/> is above it in the tree.
    /// </summary>
    private Entity? _entity;

    /// <summary>
    /// Subscribes to the nearest entity above this node. This runs each time the node enters the tree, so the
    /// subscription follows the node in and out of the tree.
    /// </summary>
    public override void _EnterTree()
    {
        for (Node? node = GetParent(); node is not null; node = node.GetParent())
        {
            if (node is Entity entity)
            {
                _entity = entity;
                _entity.CueRaised += Play;
                return;
            }
        }
    }

    /// <summary>Unsubscribes, so the entity doesn't call this node after it leaves the tree.</summary>
    public override void _ExitTree()
    {
        if (_entity is not null)
        {
            _entity.CueRaised -= Play;
            _entity = null;
        }
    }

    /// <summary>Plays the sound for <paramref name="cue"/>, if this node has a player named for it.</summary>
    private void Play(EntityCue cue)
    {
        switch (GetNodeOrNull(cue.ToString()))
        {
            case AudioStreamPlayer player:
                player.Play();
                break;
            case AudioStreamPlayer3D player:
                player.Play();
                break;
        }
    }
}
