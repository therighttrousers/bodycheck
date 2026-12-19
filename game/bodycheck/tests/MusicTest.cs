using BodyCheck.Core.WorldData;
using BodyCheck.Music;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class MusicTest
{
    private static readonly Room Outside = new Room("Outside", Vector2I.Zero, new TileGrid(1, 1), [],
        area: Area.Outside);
    private static readonly Room Entrance = new Room("Entrance", Vector2I.Zero, new TileGrid(1, 1), [],
        area: Area.Entrance);

    /// <summary>
    /// The first update chooses the heaviest area. Then another area must outweigh the active one by the margin.
    /// </summary>
    [TestCase]
    public void The_active_area_changes_only_when_another_outweighs_it_by_the_margin()
    {
        var active = new ActiveArea();

        AssertThat(active.Update([(Outside, 0.55f), (Entrance, 0.45f)])).IsTrue();
        AssertThat(active.Current).IsEqual(Area.Outside);
        // Entrance is heavier, but not by the margin.
        AssertThat(active.Update([(Outside, 0.45f), (Entrance, 0.55f)])).IsFalse();
        AssertThat(active.Current).IsEqual(Area.Outside);
        AssertThat(active.Update([(Outside, 0.35f), (Entrance, 0.65f)])).IsTrue();
        AssertThat(active.Current).IsEqual(Area.Entrance);
    }

    /// <summary>
    /// The clips are 0, which advances to 1, which advances to 2, which loops; and 3, which loops on its own.
    /// </summary>
    [TestCase(0, 0, 2, true)] // Asked for 0, playing 0, which advances to 2 through 1
    [TestCase(0, 3, 1, true)] // Asked for 0, still playing 3 until the switch, and 0 will advance to 1
    [TestCase(0, 2, 1, false)] // Asked for 0, but already past 1
    [TestCase(2, 2, 0, false)] // Nothing advances to 0
    [TestCase(3, 3, 0, false)]
    public void The_director_lets_auto_advance_reach_a_clip(int requested, int current, int target, bool reaches)
    {
        var stream = new AudioStreamInteractive { ClipCount = 4 };
        stream.SetClipAutoAdvance(0, AudioStreamInteractive.AutoAdvanceMode.Enabled);
        stream.SetClipAutoAdvanceNextClip(0, 1);
        stream.SetClipAutoAdvance(1, AudioStreamInteractive.AutoAdvanceMode.Enabled);
        stream.SetClipAutoAdvanceNextClip(1, 2);

        AssertThat(MusicDirector.WillReach(stream, requested, current, target)).IsEqual(reaches);
    }
}
