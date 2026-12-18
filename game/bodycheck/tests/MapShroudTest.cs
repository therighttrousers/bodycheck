using System;
using System.Threading.Tasks;

using BodyCheck.Shroud;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests the shroud of the map, and the record of which rooms are visited.</summary>
[TestSuite]
[RequireGodotRuntime]
public class MapShroudTest
{
    [TestCase]
    public async Task Entering_a_room_clears_the_shroud_over_it_and_the_save_keeps_it_clear()
    {
        var run = new RoomRun(RoomRun.RoomOf(
            "##########",
            "#P.......#",
            "##########"));
        var shroud = new MapShroud(run.Node, run.State, () => new Rect2(), () => 1);
        run.Node.AddChild(shroud);
        AssertThat(run.State.IsRoomVisited("Test")).IsFalse();
        AssertThat(shroud.IsClear(2, 1)).IsFalse();

        await run.Tick(RoomRun.Idle, 2);

        AssertThat(run.State.IsRoomVisited("Test")).IsTrue();
        AssertThat(shroud.IsClear(0, 0)).IsTrue();
        AssertThat(shroud.IsClear(9, 2)).IsTrue();
        AssertThat(shroud.IsClear(10, 2)).IsFalse();

        var loaded = new GameState(run.State.ToSave(DateTimeOffset.Now, roomName: null, areaName: null));
        AssertThat(loaded.IsRoomVisited("Test")).IsTrue();
        run.Free();
    }
}
