using System.Collections.Generic;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// Plays music cues: it changes to each cue that it receives, by switching clips within a stream, or by fading or
/// cutting to another stream. Use it for deciding how music changes, not which music plays.
/// </summary>
/// <remarks>
/// <para>
/// The player has two voices, each a stream, a player for it, and a target volume. One voice is audible, and the other
/// is silent. The silent voice continues to play the stream that was audible last, at volume 0, so that if its stream
/// and clip are cued again, the music continues from where it was instead of starting again.
/// </para>
/// <para>
/// These are always true:
/// <list type="bullet">
/// <item>The audible voice plays, though its volume is 0 while its target volume is or was 0.</item>
/// <item>The silent voice plays at volume 0, except that it is paused if it was given another stream to change to.</item>
/// </list>
/// </para>
/// <para>
/// A stream that isn't an <see cref="AudioStreamInteractive"/> counts as one with a single clip, at index 0, which is
/// its initial clip. A clip name that the stream doesn't have reports an error and plays the stream's initial clip.
/// Silence is a stream too: an empty stream, which stops as soon as it starts.
/// </para>
/// </remarks>
public partial class MusicPlayer : Node
{
    /// <summary>How long, in real seconds, it takes to fade volume from 0 to 1 or from 1 to 0.</summary>
    public const double FadeTime = 1;

    // The change to the silent voice that is in progress, or null if none is.
    private MusicChange? _change;
    private Voice _audible = new();
    private Voice _silent = new();
    private ulong _lastMicroseconds;

    private static readonly AudioStream SilentStream = new AudioStreamWav();

    public override void _Ready()
    {
        AddChild(_audible);
        AddChild(_silent);
        _lastMicroseconds = Time.GetTicksUsec();
    }

    public override void _Process(double ignoredDelta)
    {
        // Run fades on real time so they'll be unaffected by timescale.
        ulong now = Time.GetTicksUsec();
        float step = (float)((now - _lastMicroseconds) / 1e6 / FadeTime);
        _lastMicroseconds = now;

        if (_change is not MusicChange change)
        {
            _audible.Volume = Mathf.MoveToward(_audible.Volume, _audible.TargetVolume, step);
        }
        else
        {
            _audible.Volume = change.HasFlag(MusicChange.FadeOut) ? Mathf.MoveToward(_audible.Volume, 0, step) : 0;
            if (_audible.Volume == 0)
            {
                _change = null;
                (_audible, _silent) = (_silent, _audible);
                if (!change.HasFlag(MusicChange.FadeIn))
                {
                    _audible.Volume = _audible.TargetVolume;
                }
            }
        }
        _audible.Unpause();
    }

    /// <summary>
    /// Changes to <paramref name="cue"/>. A cue for the audible voice's stream switches to its clip, and moves the
    /// volume to its volume over <see cref="FadeTime"/>. A cue for another stream changes to it as its
    /// <see cref="MusicCue.Change"/> states, except that music that the silent voice is still playing always fades in.
    /// Calling it again in the same frame with an equivalent cue changes nothing.
    /// </summary>
    public void Change(MusicCue cue)
    {
        AudioStream stream = cue.Stream ?? SilentStream;
        int clip = ClipIndex(stream, cue.ClipName);

        if (_audible.IsPlayingStream(stream))
        {
            // Stop changing, set target volume, and switch to the cued clip.
            _change = null;
            _audible.TargetVolume = cue.Volume;
            _audible.SwitchToClip(clip);
        }
        else if (_silent.IsPlayingStream(stream) && _silent.WillPlayClip(clip))
        {
            // Always fade in to music that's already playing silently.
            _change = cue.Change | MusicChange.FadeIn;
            _silent.TargetVolume = cue.Volume;
        }
        else
        {
            // Replace the current change and prep the silent voice for changing to the new stream and clip.
            _change = cue.Change;
            _silent.TargetVolume = cue.Volume;
            _silent.StartPaused(stream, clip);
        }
    }

    private static int ClipIndex(AudioStream stream, StringName? clipName)
    {
        if (stream is not AudioStreamInteractive interactive)
        {
            if (clipName is not null)
            {
                GD.PushError($"{stream.ResourcePath} has no clips, so it has no clip named {clipName}.");
            }
            return 0;
        }
        if (clipName is null)
        {
            return interactive.InitialClip;
        }
        for (int i = 0; i < interactive.ClipCount; i++)
        {
            if (interactive.GetClipName(i) == clipName)
            {
                return i;
            }
        }
        GD.PushError($"{interactive.ResourcePath} has no clip named {clipName}; using InitialClip.");
        return interactive.InitialClip;
    }

    /// <summary>
    /// Computes every clip reachable from <paramref name="start"/> via auto-advance, including itself.
    /// </summary>
    private static List<int> ReachableFrom(AudioStreamInteractive stream, int start)
    {
        List<int> path = [start];
        int clip = start;
        while (clip >= 0 && clip < stream.ClipCount &&
            stream.GetClipAutoAdvance(clip) == AudioStreamInteractive.AutoAdvanceMode.Enabled)
        {
            clip = stream.GetClipAutoAdvanceNextClip(clip);
            if (path.Contains(clip))
            {
                break;
            }
            path.Add(clip);
        }
        return path;
    }

    /// <summary>
    /// Returns true iff <paramref name="target"/> is reachable via auto-advance in <paramref name="stream"/>, if
    /// <paramref name="requested"/> is the last requested clip and <paramref name="current"/> is the current clip.
    /// This accounts for when <paramref name="target"/> has already been played and might be played again via an
    /// auto-advance loop, and for when <paramref name="requested"/> has changed but the interactive player is still
    /// transitioning to it.
    /// </summary>
    internal static bool WillReach(AudioStreamInteractive stream, int requested, int current, int target)
    {
        // Cases:
        // 1. The requested clip hasn't changed. If so, then current is in requested's closure.
        // 2. The requested clip has changed, but current is still in requested's closure.
        // 3. The requested clip has changed in a way that means current wouldn't have been reached from it.
        //
        // For case (1) and (2), compute target's reachability starting from current, in case target has already been
        // played. For case (3), compute target's reachability starting from requested, because it's the next clip the
        // player will play.
        var closure = ReachableFrom(stream, requested);
        closure = closure.Contains(current) ? ReachableFrom(stream, current) : closure;
        return closure.Contains(target);
    }

    /// <summary>Returns whether the stream defines a transition from one clip to another, directly or for any clip.</summary>
    private static bool HasTransition(AudioStreamInteractive stream, int from, int to)
    {
        const int any = (int)AudioStreamInteractive.ClipAny;
        return stream.HasTransition(from, to) || stream.HasTransition(from, any) || stream.HasTransition(any, to)
            || stream.HasTransition(any, any);
    }

    /// <summary>A stream, a player that plays it on the <c>Music</c> bus, and the volume that it should reach.</summary>
    private sealed partial class Voice : Node
    {
        /// <summary>The player, on the <c>Music</c> bus.</summary>
        private AudioStreamPlayer Player { get; } = new() { Bus = "Music" };

        /// <summary>The stream that was cued, which the player may play a copy of.</summary>
        private AudioStream _source = SilentStream;

        /// <summary>The last clip that was requested.</summary>
        private int _requestedClip;

        /// <summary>The volume that the voice should reach while it is audible.</summary>
        public float TargetVolume { get; set; }

        /// <summary>The player's linear volume.</summary>
        public float Volume { get => Player.VolumeLinear; set => Player.VolumeLinear = value; }

        public override void _Ready()
        {
            Player.VolumeLinear = TargetVolume;
            AddChild(Player);
        }

        /// <summary>
        /// Starts playing <paramref name="clip"/> of <paramref name="stream"/>, paused at its start. The clip must be
        /// in the stream. Calling it again in the same frame with the same stream and clip changes nothing.
        /// </summary>
        public void StartPaused(AudioStream stream, int clip)
        {
            _source = stream;
            _requestedClip = clip;
            // A playback starts at its stream's initial clip, so a copy of the stream starts at another clip.
            if (stream is AudioStreamInteractive interactive && clip != interactive.InitialClip)
            {
                var copy = (AudioStreamInteractive)interactive.Duplicate();
                copy.InitialClip = clip;
                Player.Stream = copy;
            }
            else
            {
                Player.Stream = stream;
            }
            Player.Play();
            Player.StreamPaused = true;
        }

        /// <summary>
        /// Switches to <paramref name="clip"/> of the stream, through the stream's transitions, unless the clip that
        /// plays, or the clip requested last, already reaches it by auto-advance. The clip must be in the stream.
        /// Calling it again in the same frame with the same clip changes nothing.
        /// </summary>
        public void SwitchToClip(int clip)
        {
            int current = GetCurrentClipIndex();
            if (_source is not AudioStreamInteractive interactive ||
                Player.GetStreamPlayback() is not AudioStreamPlaybackInteractive playback)
            {
                // Nothing to do because already playing the clip (by assumption, clip == 0).
                return;
            }
            if (WillReach(interactive, _requestedClip, current, clip))
            {
                return;
            }
            if (!HasTransition(interactive, current, clip))
            {
                GD.PushWarning($"{interactive.ResourcePath} has no transition from {interactive.GetClipName(current)} to "
                    + $"{interactive.GetClipName(clip)}, so the switch is immediate.");
            }
            playback.SwitchToClip(clip);
            _requestedClip = clip;
        }

        /// <summary>Lets the player play, if it was paused.</summary>
        public void Unpause()
        {
            Player.StreamPaused = false;
        }

        /// <summary>Returns whether <paramref name="stream"/> is the stream that was cued for this voice.</summary>
        public bool IsPlayingStream(AudioStream stream)
        {
            return _source == stream;
        }

        /// <summary>Returns whether the voice plays <paramref name="clip"/> now or will reach it by auto-advance.</summary>
        public bool WillPlayClip(int clip)
        {
            return _source is AudioStreamInteractive interactive
                ? WillReach(interactive, _requestedClip, GetCurrentClipIndex(), clip)
                : GetCurrentClipIndex() == clip;
        }

        private int GetCurrentClipIndex()
        {
            // Godot reports a paused player as not playing, and the silent stream stops as soon as it starts. Neither
            // has moved past the clip requested last.
            return !Player.Playing
                ? _requestedClip
                : Player.GetStreamPlayback() is AudioStreamPlaybackInteractive playback
                ? playback.GetCurrentClipIndex()
                : 0;
        }
    }
}
