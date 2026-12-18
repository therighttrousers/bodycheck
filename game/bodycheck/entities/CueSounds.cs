using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Entities;

/// <summary>
/// Plays a sound for each cue of the entity whose visual contains this node. Put it in an entity's visual, set its bus,
/// and map each cue to its sound in <see cref="Streams"/>. A cue missing from the map is silent. The sounds overlap, so
/// a cue doesn't cut off an earlier cue's sound. This node sets its own <c>Stream</c>, so leave that property empty.
/// </summary>
[GlobalClass]
public partial class CueSounds : AudioStreamPlayer3D, ICuePresenter
{
    /// <summary>The sound for each cue.</summary>
    [Export]
    public Godot.Collections.Dictionary<EntityCue, AudioStream> Streams { get; set; } = new();

    /// <summary>
    /// The volume of each cue's sound, in decibels, added to the node's own volume. A cue missing from the map plays at
    /// 0 dB.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<EntityCue, float> VolumesDb { get; set; } = new();

    /// <summary>Gives the node a stream that plays any number of sounds at once.</summary>
    public override void _Ready() => Stream = new AudioStreamPolyphonic();

    /// <summary>Plays the sound for <paramref name="cue"/>, if <see cref="Streams"/> has one.</summary>
    public void Present(EntityCue cue)
    {
        if (!Streams.TryGetValue(cue, out AudioStream? stream))
        {
            return;
        }
        // The polyphonic stream never ends, so it is started once, by the first cue that has a sound.
        if (!Playing)
        {
            Play();
        }
        VolumesDb.TryGetValue(cue, out float volumeDb);
        ((AudioStreamPlaybackPolyphonic)GetStreamPlayback()).PlayStream(stream, volumeDb: volumeDb);
    }
}
