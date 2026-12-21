using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Music;

/// <summary>
/// Chooses the music, and has a <see cref="MusicPlayer"/> play it. It is an autoload, so the music outlasts changes of
/// scene, and <see cref="Current"/> is the only instance. It plays the newest of <see cref="Cues"/>. With none, while
/// it follows a world, it plays the music of the area that the camera is in, and while it follows no world, it is
/// silent.
/// </summary>
/// <remarks>
/// <para>
/// The director states only which music should play, as a <see cref="MusicCue"/>, and the player decides how to change
/// to it. The area's music fades out the music before it, and plays at the <see cref="Room.MusicVolume"/> of the room
/// with the most weight at the centre of the play view. The player moves the volume to each new level over
/// <see cref="MusicPlayer.FadeTime"/>, so a jump of the camera, such as to a save point after a death, doesn't step it.
/// </para>
/// <para>
/// The design is in <c>docs/designs/music.md</c>.
/// </para>
/// </remarks>
public partial class MusicDirector : Node
{
    /// <summary>The autoload's instance.</summary>
    public static MusicDirector Current { get; private set; } = null!;

    private MusicPlayer Player { get; } = new();

    /// <summary>The event cues, which take precedence over the area's music. Give them to the scripts.</summary>
    public MusicCues Cues { get; } = new();

    // The world being followed, and the centre of the play view.
    private WorldNode? _world;
    private Func<Vector2> _viewCentre = () => Vector2.Zero;
    private ActiveArea _activeArea = new();
    // Each area's stream, loaded the first time the area is near the camera in the world being followed.
    private readonly Dictionary<Area, AudioStream?> _areaStreams = [];
    // The area's cue, which is replaced only when its stream or volume changes, so that it compares by reference as an
    // event cue does.
    private MusicCue? _areaCue = null;

    // The cue applied last.
    private MusicCue? _applied = null;

    public override void _EnterTree() => Current = this;

    public override void _Ready()
    {
        // The music plays on, muffled, while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        AddChild(Player);
        Cues.Changed += Choose;
    }

    /// <summary>
    /// Follows <paramref name="world"/>, so that its rooms and the event cues choose the music. Call it each time a
    /// world is built. The music that is playing continues until the world has started, so that a script that the
    /// world's start sets off cues its music first. If the music chosen then is what is playing, it continues, so a
    /// death doesn't restart it.
    /// </summary>
    /// <param name="world">The world, which has started once <see cref="WorldNode.Started"/> is true.</param>
    /// <param name="viewCentre">The centre of the play view, in the world's coordinates, which chooses the rooms.</param>
    public void Follow(WorldNode world, Func<Vector2> viewCentre)
    {
        _world = world;
        _viewCentre = viewCentre;
        _activeArea = new ActiveArea();
        _areaStreams.Clear();
        _areaCue = null;
    }

    /// <summary>
    /// Stops following a world, so that the area's music fades out. Call it when the play scene leaves, before the
    /// world's scripts are stopped, so that their cues give way to silence and not to the area's music.
    /// </summary>
    public void Unfollow()
    {
        _world = null;
        _areaStreams.Clear();
        _areaCue = null;
    }

    public override void _Process(double ignoredDelta)
    {
        Choose();
    }

    /// <summary>Chooses the cue to play, and applies it if it has changed.</summary>
    private void Choose()
    {
        // Until a world that is followed has started, the music that plays continues, so that a death doesn't change
        // it, and a script that the world's start sets off cues its music first.
        if (_world is { Started: false })
        {
            return;
        }
        if (_world is not null)
        {
            var weights = _world.World.RoomWeights(_viewCentre());
            _activeArea.Update(weights);
            var stream = AreaStream(_activeArea.Current!.Value);
            var volume = weights.MaxBy(near => near.Weight).Room.MusicVolume;
            if (_areaCue?.Stream != stream || _areaCue?.Volume != volume)
            {
                _areaCue = new MusicCue(stream, null, MusicChange.FadeOut, volume);
            }
        }
        var desired = Cues.Top ?? _areaCue;
        if (desired != _applied)
        {
            _applied = desired;
            Player.Change(desired ?? new(null));
        }
    }

    private AudioStream? AreaStream(Area area)
    {
        if (!_areaStreams.TryGetValue(area, out AudioStream? stream))
        {
            stream = AreaMusic.StreamOf(area);
            _areaStreams[area] = stream;
        }
        return stream;
    }
}
