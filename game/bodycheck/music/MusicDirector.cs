using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// Chooses and plays the music. It is an autoload, so the music outlasts changes of scene, and <see cref="Current"/>
/// is the only instance. While it follows a world, it plays the newest of <see cref="Cues"/>, or with none, the music
/// of the area that the camera is in. While it follows no world, it is silent.
/// </summary>
/// <remarks>
/// <para>
/// The director states only where the music should go: a stream, and optionally a clip in it. A change to a clip of
/// the stream that is playing switches clips within the stream, so the stream's own transitions apply. If the clip
/// that is playing, or the clip that a switch is waiting to reach, already advances to the new clip by auto-advance,
/// the director lets it get there instead of switching. A change to another stream, or to or from silence, fades or
/// cuts, as the cue's <see cref="MusicChange"/> says. The area's music fades, except as <see cref="Follow"/>'s
/// first change says. At most two streams play at once.
/// </para>
/// <para>
/// The area's music plays at the sum of each room's weight times its <see cref="Room.MusicVolume"/>, over the rooms
/// whose area plays the same stream, so that the volume follows the camera smoothly, and a silent room never makes its
/// area's music louder. After a world is followed, the volume moves to the new camera position's over
/// <see cref="FadeTime"/>, so that a jump of the camera, such as to a save point after a death, doesn't step it. Event
/// cues play at full volume.
/// </para>
/// <para>
/// The design is in <c>docs/designs/music.md</c>.
/// </para>
/// </remarks>
public partial class MusicDirector : Node
{
    /// <summary>How long, in real seconds, a fade in, a fade out or a crossfade takes.</summary>
    public const double FadeTime = 1;

    /// <summary>The autoload's instance.</summary>
    public static MusicDirector Current { get; private set; } = null!;

    /// <summary>The event cues, which take precedence over the area's music. Give them to the scripts.</summary>
    public MusicCues Cues { get; } = new();

    private readonly Voice[] _voices = [new(), new()];
    // The voice that plays the chosen music, and the voice that fades out the music chosen before it.
    private Voice? _active;
    private Voice? _fading;

    // The world being followed, and the centre of the play view.
    private WorldNode? _world;
    private Func<Vector2> _viewCentre = () => Vector2.Zero;
    // How the area's music changes in the next choice for the world being followed, and in every later choice.
    private MusicChange _areaChange = MusicChange.Fade;
    // How far the voices that played when the world was followed have moved from their old level to their new one,
    // from 0 to 1.
    private float _ramp = 1;
    private ActiveArea _activeArea = new();
    // Each area's stream, loaded the first time the area is near the camera in the world being followed.
    private readonly Dictionary<Area, AudioStream?> _areaStreams = [];
    // The rooms' weights at the centre of the play view in the last frame that the world was followed.
    private IReadOnlyList<(Room Room, float Weight)> _weights = [];

    // The cue applied last, and whether it was an event cue.
    private MusicCue? _applied;
    private bool _appliedIsEvent;
    private ulong _lastMicroseconds;

    public override void _EnterTree() => Current = this;

    public override void _Ready()
    {
        // The music plays on, muffled, while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        foreach (Voice voice in _voices)
        {
            AddChild(voice.Player);
        }
        _lastMicroseconds = Time.GetTicksUsec();
        Cues.Changed += Choose;
    }

    /// <summary>
    /// Follows <paramref name="world"/>, so that its rooms and the event cues choose the music. Call it each time a
    /// world is built. The music that is playing continues until the world has started, so that a script that the
    /// world's start sets off cues its music first. If the music chosen then is what is playing, it continues, so a
    /// death doesn't restart it, and its volume moves to the new camera position's over <see cref="FadeTime"/>.
    /// </summary>
    /// <param name="world">The world, which has started once <see cref="WorldNode.Started"/> is true.</param>
    /// <param name="viewCentre">The centre of the play view, in the world's coordinates, which chooses the rooms.</param>
    /// <param name="firstChange">
    /// How the director changes to the area's music if the first music it chooses for the world is the area's. Pass
    /// <see cref="MusicChange.Cut"/> for the first world of a session, so that its music doesn't fade in.
    /// </param>
    public void Follow(WorldNode world, Func<Vector2> viewCentre, MusicChange firstChange)
    {
        _world = world;
        _viewCentre = viewCentre;
        _areaChange = firstChange;
        _activeArea = new ActiveArea();
        _areaStreams.Clear();
        _ramp = 0;
        foreach (Voice voice in _voices)
        {
            voice.LevelBefore = voice.Level;
            voice.Ramping = true;
        }
    }

    /// <summary>Stops following a world, so that the music fades out. Call it when the play scene leaves.</summary>
    public void Unfollow()
    {
        _world = null;
        _areaStreams.Clear();
    }

    public override void _Process(double delta)
    {
        // Fades run on real time, so that the slowdown for a phase doesn't slow them.
        ulong now = Time.GetTicksUsec();
        float step = (float)((now - _lastMicroseconds) / 1e6 / FadeTime);
        _lastMicroseconds = now;
        Choose();
        Fade(step);
    }

    /// <summary>Chooses the cue to play, and applies it if it has changed.</summary>
    private void Choose()
    {
        MusicCue desired;
        bool isEvent;
        if (_world is null)
        {
            desired = default;
            isEvent = false;
        }
        else if (!_world.Started)
        {
            return;
        }
        else
        {
            _weights = _world.World.RoomWeights(_viewCentre());
            _activeArea.Update(_weights);
            if (Cues.Top is MusicCue top)
            {
                (desired, isEvent) = (top, true);
            }
            else
            {
                (desired, isEvent) = (new MusicCue(AreaStream(_activeArea.Current!.Value), null, MusicChange.Fade, 0), false);
            }
        }
        _appliedIsEvent = isEvent;
        MusicChange areaChange = _areaChange;
        _areaChange = MusicChange.Fade;
        if (desired != _applied)
        {
            _applied = desired;
            Apply(isEvent ? desired : desired with { Change = areaChange }, isEvent);
        }
    }

    /// <summary>
    /// Makes <paramref name="cue"/> the music that plays: switches clips if its stream is playing, and otherwise starts
    /// its stream and fades out or stops the stream that was playing, as the cue's <see cref="MusicChange"/> says.
    /// </summary>
    private void Apply(MusicCue cue, bool isEvent)
    {
        bool cut = cue.Change == MusicChange.Cut;
        if (cue.Stream is null)
        {
            Demote(cut);
            return;
        }
        if (_active?.Source == cue.Stream)
        {
            Switch(_active, cue);
            return;
        }
        if (_fading?.Source == cue.Stream)
        {
            // The music that was fading out is chosen again, so it fades back in from where it is, or with a cut,
            // returns to full volume at once.
            (_active, _fading) = (_fading, _active);
            if (cut)
            {
                _fading?.Stop();
                _fading = null;
                _active!.Envelope = 1;
            }
            Switch(_active!, cue);
            return;
        }
        if (ClipIndex(cue) is not int clip)
        {
            Demote(cut);
            return;
        }
        _fading?.Stop();
        _fading = _active;
        if (cut)
        {
            _fading?.Stop();
            _fading = null;
        }
        _active = _voices.First(voice => voice != _fading);
        _active.Start(cue.Stream, clip, cut ? 1 : 0, isEvent ? 1 : 0);
    }

    /// <summary>Fades out or stops the music that plays, so that nothing plays.</summary>
    /// <param name="cut">Whether to stop the music at once instead of fading it out.</param>
    private void Demote(bool cut)
    {
        if (_active is null)
        {
            return;
        }
        _fading?.Stop();
        _fading = cut ? null : _active;
        if (cut)
        {
            _active.Stop();
        }
        _active = null;
    }

    /// <summary>
    /// Switches <paramref name="voice"/> to the clip of <paramref name="cue"/>, unless the stream already advances to
    /// it by auto-advance.
    /// </summary>
    private static void Switch(Voice voice, MusicCue cue)
    {
        if (voice.Source is not AudioStreamInteractive stream
            || ClipIndex(cue) is not int target
            || voice.Player.GetStreamPlayback() is not AudioStreamPlaybackInteractive playback)
        {
            return;
        }
        int current = playback.GetCurrentClipIndex();
        if (WillReach(stream, voice.RequestedClip, current, target))
        {
            return;
        }
        if (!HasTransition(stream, current, target))
        {
            GD.PushWarning($"{stream.ResourcePath} has no transition from {stream.GetClipName(current)} to "
                + $"{stream.GetClipName(target)}, so the switch between them is Godot's default.");
        }
        playback.SwitchToClip(target);
        voice.RequestedClip = target;
    }

    /// <summary>
    /// Returns whether a stream that was last asked to play <paramref name="requested"/>, and now plays
    /// <paramref name="current"/>, will reach <paramref name="target"/> by auto-advance alone. The clips after
    /// <paramref name="requested"/> are those it auto-advances to, in order, so the stream will still play those from
    /// <paramref name="current"/> on, or all of them if it hasn't reached any yet.
    /// </summary>
    internal static bool WillReach(AudioStreamInteractive stream, int requested, int current, int target)
    {
        List<int> path = [requested];
        int clip = requested;
        while (clip >= 0 && clip < stream.ClipCount
            && stream.GetClipAutoAdvance(clip) == AudioStreamInteractive.AutoAdvanceMode.Enabled)
        {
            clip = stream.GetClipAutoAdvanceNextClip(clip);
            if (path.Contains(clip))
            {
                break;
            }
            path.Add(clip);
        }
        int at = path.IndexOf(current);
        return path.Skip(Math.Max(at, 0)).Contains(target);
    }

    /// <summary>Returns whether the stream defines a transition from one clip to another, directly or for any clip.</summary>
    private static bool HasTransition(AudioStreamInteractive stream, int from, int to)
    {
        const int any = (int)AudioStreamInteractive.ClipAny;
        return stream.HasTransition(from, to) || stream.HasTransition(from, any) || stream.HasTransition(any, to)
            || stream.HasTransition(any, any);
    }

    /// <summary>
    /// Returns the index of the cue's clip, the stream's initial clip if the cue names none, or -1 for a stream that
    /// has no clips. Reports an error, and returns null, for a clip that the stream doesn't have.
    /// </summary>
    private static int? ClipIndex(MusicCue cue)
    {
        if (cue.Stream is not AudioStreamInteractive stream)
        {
            if (cue.Clip is not null)
            {
                GD.PushError($"{cue.Stream?.ResourcePath} has no clips, so it has no clip {cue.Clip}.");
                return null;
            }
            return -1;
        }
        if (cue.Clip is null)
        {
            return stream.InitialClip;
        }
        for (int i = 0; i < stream.ClipCount; i++)
        {
            if (stream.GetClipName(i) == cue.Clip)
            {
                return i;
            }
        }
        GD.PushError($"{stream.ResourcePath} has no clip {cue.Clip}.");
        return null;
    }

    /// <summary>Moves each voice's envelope toward its target, and sets each voice's volume.</summary>
    /// <param name="step">How far an envelope moves this frame, as a fraction of a whole fade.</param>
    private void Fade(float step)
    {
        // The voices' levels follow the camera once the world has started, and before that keep the old world's.
        bool following = _world is { Started: true };
        if (following)
        {
            _ramp = Mathf.MoveToward(_ramp, 1, step);
        }
        if (_active is not null)
        {
            _active.Envelope = Mathf.MoveToward(_active.Envelope, 1, step);
            _active.EventWeight = Mathf.MoveToward(_active.EventWeight, _appliedIsEvent ? 1 : 0, step);
        }
        if (_fading is not null)
        {
            _fading.Envelope = Mathf.MoveToward(_fading.Envelope, 0, step);
        }
        foreach (Voice voice in ((Voice?[])[_active, _fading]).OfType<Voice>())
        {
            if (following)
            {
                float level = Level(voice.Source);
                voice.Level = voice.Ramping ? Mathf.Lerp(voice.LevelBefore, level, _ramp) : level;
                voice.Ramping &= _ramp < 1;
            }
            voice.Player.VolumeLinear = voice.Envelope * Mathf.Lerp(voice.Level, 1, voice.EventWeight);
        }
        if (_fading is { Envelope: <= 0 })
        {
            _fading.Stop();
            _fading = null;
        }
    }

    /// <summary>
    /// Returns how loud the rooms near the camera play <paramref name="stream"/> as their area's music: the sum of each
    /// room's weight times its music volume, over the rooms whose area plays it.
    /// </summary>
    private float Level(AudioStream? stream) =>
        _weights.Where(near => AreaStream(near.Room.Area) == stream).Sum(near => near.Weight * near.Room.MusicVolume);

    private AudioStream? AreaStream(Area area)
    {
        if (!_areaStreams.TryGetValue(area, out AudioStream? stream))
        {
            stream = AreaMusic.StreamOf(area);
            _areaStreams[area] = stream;
        }
        return stream;
    }

    /// <summary>A player for one stream, with the state of its fade.</summary>
    private sealed class Voice
    {
        /// <summary>The player, on the <c>Music</c> bus.</summary>
        public AudioStreamPlayer Player { get; } = new() { Bus = "Music" };

        /// <summary>The stream that was cued, which the player may play a copy of.</summary>
        public AudioStream? Source { get; private set; }

        /// <summary>The clip that the stream was last asked to play, or -1.</summary>
        public int RequestedClip { get; set; } = -1;

        /// <summary>The voice's share of a fade between streams, from 0 to 1.</summary>
        public float Envelope { get; set; }

        /// <summary>
        /// How far the voice's volume has moved from its rooms' level to full volume, from 0 to 1, because an event
        /// cue plays its stream.
        /// </summary>
        public float EventWeight { get; set; }

        /// <summary>How loud the rooms near the camera play the voice's stream, when no event cue plays it.</summary>
        public float Level { get; set; }

        /// <summary>The voice's level when the world was last followed, which its level moves from.</summary>
        public float LevelBefore { get; set; }

        /// <summary>Whether the voice's level is moving from its old world's level to its new world's.</summary>
        public bool Ramping { get; set; }

        /// <summary>
        /// Plays <paramref name="stream"/> from <paramref name="clip"/>, or from its start for -1. An interactive stream
        /// is played from a copy whose initial clip is <paramref name="clip"/>, so that starting runs no transition.
        /// </summary>
        public void Start(AudioStream stream, int clip, float envelope, float eventWeight)
        {
            Source = stream;
            RequestedClip = clip;
            Ramping = false;
            Envelope = envelope;
            EventWeight = eventWeight;
            AudioStream played = stream;
            if (stream is AudioStreamInteractive interactive && clip != interactive.InitialClip)
            {
                var copy = (AudioStreamInteractive)interactive.Duplicate();
                copy.InitialClip = clip;
                played = copy;
            }
            Player.Stream = played;
            Player.VolumeLinear = 0;
            Player.Play();
        }

        /// <summary>Stops playing, and forgets the stream.</summary>
        public void Stop()
        {
            Player.Stop();
            Player.Stream = null;
            Source = null;
            RequestedClip = -1;
        }
    }
}
