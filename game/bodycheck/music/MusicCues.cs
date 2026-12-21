using System;
using System.Collections.Generic;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// How one stream changes to another: whether the old stream fades out or stops at once, and whether the new one fades
/// in or starts at its full volume. Each fade lasts up to <see cref="MusicPlayer.FadeTime"/>, and the new stream starts
/// only when the old one is silent, so two streams never play together.
/// </summary>
[Flags]
public enum MusicChange
{
    /// <summary>The old stream stops, and the new one starts at its full volume.</summary>
    Cut = 0b00,
    /// <summary>The old stream fades out, and the new one then starts at its full volume.</summary>
    FadeOut = 0b01,
    /// <summary>The old stream stops, and the new one fades in.</summary>
    FadeIn = 0b10,
    /// <summary>The old stream fades out, and the new one then fades in.</summary>
    FadeOutIn = 0b11,
}

/// <summary>
/// Music to play: a stream, optionally the name of a clip in it, and how loud. A cue with no stream is silence.
/// </summary>
/// <remarks>
/// Cues compare by reference, so each new cue is a change, even one that names the music that plays. The player
/// changes nothing for a cue for the clip that plays, or one that the clip reaches by auto-advance.
/// </remarks>
/// <param name="stream">The stream, or null for silence.</param>
/// <param name="clipName">
/// The name of a clip in <paramref name="stream"/>, which must then be an <see cref="AudioStreamInteractive"/>, or null
/// for the stream's own <see cref="AudioStreamInteractive.InitialClip"/>.
/// </param>
/// <param name="change">
/// How the player changes to this cue's stream from another. A change of clip within one stream ignores it, because
/// the stream's own transitions apply.
/// </param>
/// <param name="volume">
/// The linear volume to play the music at, from 0 to 1. A cue with no stream has volume 0, so that a fade out from its
/// silence later is immediate.
/// </param>
public class MusicCue(
    AudioStream? stream,
    StringName? clipName = null,
    MusicChange change = MusicChange.FadeOut,
    float volume = 1)
{
    /// <summary>The stream, or null for silence.</summary>
    public AudioStream? Stream => stream;
    /// <summary>The name of a clip in <see cref="Stream"/>, or null for its initial clip.</summary>
    public StringName? ClipName => clipName;
    /// <summary>How the player changes to <see cref="Stream"/> from another stream.</summary>
    public MusicChange Change => change;
    /// <summary>The linear volume, which is 0 for silence.</summary>
    public float Volume { get; } = stream == null ? 0 : volume;
}

/// <summary>
/// The event cues, which scripts push to play music for an event. The newest cue plays, instead of the area's music,
/// until it is disposed of. Use one in a <c>using</c> declaration, so that the event's music ends when the script
/// does, even if it is cancelled.
/// </summary>
public sealed class MusicCues
{
    private readonly List<Handle> _handles = [];

    /// <summary>
    /// Raised when a cue is pushed, changed or disposed of, so that the director applies the change at once. A script
    /// that changes its cue and then ends in the same tick still has its change played.
    /// </summary>
    public event Action? Changed;

    /// <summary>The newest cue, or null if no event cue is pushed.</summary>
    public MusicCue? Top => _handles.Count > 0 ? _handles[^1].Cue : null;

    /// <summary>
    /// Pushes a cue, which plays until the returned handle is disposed of, or a newer cue is pushed.
    /// </summary>
    public Handle Push(MusicCue cue)
    {
        var handle = new Handle(this, cue);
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
        /// Replaces this handle's cue with <paramref name="cue"/>. Does nothing once the handle is disposed of.
        /// </summary>
        public void Change(MusicCue cue)
        {
            if (_owner._handles.Contains(this))
            {
                Cue = cue;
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
