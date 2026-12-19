using System;
using System.Collections.Generic;

using Godot;

namespace BodyCheck.Music;

/// <summary>How the director changes from one stream to another.</summary>
public enum MusicChange
{
    /// <summary>
    /// The new stream fades in and the old one fades out, each over <see cref="MusicDirector.FadeTime"/>. From or to
    /// silence, this fades in or out. Between two streams, it is a crossfade.
    /// </summary>
    Fade,
    /// <summary>The old stream stops and the new one starts at full volume, both at once.</summary>
    Cut,
}

/// <summary>
/// Music for the director to play: a stream, and optionally the name of a clip in it. A cue with no stream is silence.
/// </summary>
/// <param name="Stream">The stream, or null for silence.</param>
/// <param name="Clip">
/// The name of a clip in <paramref name="Stream"/>, which must then be an <see cref="AudioStreamInteractive"/>, or null
/// for the stream's own <see cref="AudioStreamInteractive.InitialClip"/>.
/// </param>
/// <param name="Change">
/// How the director changes to this cue's stream from another. A change of clip within one stream ignores it, because
/// the stream's own transitions apply.
/// </param>
/// <param name="Serial">
/// Tells cues that name the same music apart, so that cueing the same clip again is a change. Each push or change of
/// an event cue gets a new serial. An area's cue has serial 0.
/// </param>
public readonly record struct MusicCue(AudioStream? Stream, StringName? Clip, MusicChange Change, int Serial);

/// <summary>
/// The event cues, which scripts push to play music for an event. The newest cue plays, instead of the area's music,
/// until it is disposed of. Use one in a <c>using</c> declaration, so that the event's music ends when the script
/// does, even if it is cancelled.
/// </summary>
public sealed class MusicCues
{
    private readonly List<Handle> _handles = [];
    private int _nextSerial = 1;

    /// <summary>
    /// Raised when a cue is pushed, changed or disposed of, so that the director applies the change at once. A script
    /// that changes its cue and then ends in the same tick still has its change played.
    /// </summary>
    public event Action? Changed;

    /// <summary>The newest cue, or null if no event cue is pushed.</summary>
    public MusicCue? Top => _handles.Count > 0 ? _handles[^1].Cue : null;

    /// <summary>
    /// Pushes a cue for <paramref name="stream"/>, starting at <paramref name="clip"/>, which plays until the returned
    /// handle is disposed of, or a newer cue is pushed. Pass a null stream for silence.
    /// </summary>
    /// <param name="stream">The stream, or null for silence.</param>
    /// <param name="clip">
    /// The name of a clip in <paramref name="stream"/>, which must then be an <see cref="AudioStreamInteractive"/>, or
    /// null for the stream's initial clip.
    /// </param>
    /// <param name="change">How the director changes to <paramref name="stream"/> from the music that plays.</param>
    public Handle Push(AudioStream? stream, StringName? clip = null, MusicChange change = MusicChange.Fade)
    {
        var handle = new Handle(this, new MusicCue(stream, clip, change, _nextSerial++));
        _handles.Add(handle);
        Changed?.Invoke();
        return handle;
    }

    /// <summary>A pushed cue. Change it as the event goes on, and dispose of it when the event ends.</summary>
    public sealed class Handle : IDisposable
    {
        private readonly MusicCues _owner;

        internal Handle(MusicCues owner, MusicCue cue)
        {
            _owner = owner;
            Cue = cue;
        }

        /// <summary>The cue that this handle pushed, as last changed.</summary>
        public MusicCue Cue { get; private set; }

        /// <summary>
        /// Replaces this handle's cue with <paramref name="stream"/> at <paramref name="clip"/>, changed to as
        /// <paramref name="change"/> says, as <see cref="Push"/> would. Cueing the same clip again is a change, so the
        /// director switches to it again. Does nothing once the handle is disposed of.
        /// </summary>
        public void Change(AudioStream? stream, StringName? clip = null, MusicChange change = MusicChange.Fade)
        {
            if (_owner._handles.Contains(this))
            {
                Cue = new MusicCue(stream, clip, change, _owner._nextSerial++);
                _owner.Changed?.Invoke();
            }
        }

        /// <summary>Removes this handle's cue, so that the next newest cue, or the area's music, plays.</summary>
        public void Dispose()
        {
            if (_owner._handles.Remove(this))
            {
                _owner.Changed?.Invoke();
            }
        }
    }
}
