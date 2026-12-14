using System.Collections.Generic;
using System.Threading.Tasks;

using BodyCheck.Core.WorldData;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The player activates a save point or a hazard respawn by coming within reach of it, through the trigger that the
/// world adds for it. The player starts at a save point when the world is built at one.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class SavePointAndHazardRespawnTest
{
    /// <summary>
    /// A room with a save point 4 tiles to the right of the player start at the left, and a hazard respawn 12 tiles to
    /// the right of it. An entity's id is the room's name, then its column and row in the text, as
    /// <see cref="Room.FromText"/> makes them. So "Test 5,3" is the save point.
    /// </summary>
    private static readonly string[] Rows =
    [
        "################",
        "#..............#",
        "#..............#",
        "#P...S.......Z.#",
        "################",
    ];

    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
    }

    /// <summary>
    /// The player must come within reach of a save point to activate it, so none is current at first: the save point
    /// starts 3.1 tiles from the player's box, out of reach. The player runs right past the save point and into the
    /// hazard respawn's reach, then back into the save point's reach, so the save point is activated twice.
    /// </summary>
    [TestCase]
    public async Task Coming_within_reach_activates_a_save_point_each_time_and_a_hazard_respawn()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        var activated = new List<string>();
        _run.Node.SavePointActivated += savePoint => activated.Add(savePoint.Id);

        await _run.Tick(RoomRun.Idle, 10);
        AssertObject(_run.Node.CurrentSavePoint).IsNull();
        AssertString(_run.Node.CurrentHazardRespawn.Id).IsEqual("Test 1,3");

        await _run.Tick(RoomRun.Right, 60);
        AssertString(_run.Node.CurrentHazardRespawn.Id).IsEqual("Test 13,3");
        await _run.Tick(RoomRun.Left, 40);
        AssertArray(activated).ContainsExactly("Test 5,3", "Test 5,3");
        AssertString(_run.Node.CurrentSavePoint?.Id).IsEqual("Test 5,3");
    }

    /// <summary>
    /// A player that starts at a save point starts within its reach, so it activates the save point in the world's
    /// first tick of triggers. The save point is also where hazards move the player back to.
    /// </summary>
    [TestCase]
    public async Task The_player_starts_at_the_save_point_it_is_given_and_activates_it()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows), savePointId: "Test 5,3");
        var activated = new List<string>();
        _run.Node.SavePointActivated += savePoint => activated.Add(savePoint.Id);
        await _run.Tick(RoomRun.Idle, 10);

        AssertFloat(_run.Player.Position.X).IsEqualApprox(5.5f, 0.01f);
        AssertString(_run.Node.CurrentSavePoint?.Id).IsEqual("Test 5,3");
        AssertString(_run.Node.CurrentHazardRespawn.Id).IsEqual("Test 5,3");
        AssertArray(activated).ContainsExactly("Test 5,3");
    }

    [TestCase]
    public async Task The_player_starts_at_the_player_start_if_the_save_point_is_gone()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows), savePointId: "Removed");
        await _run.Tick(RoomRun.Idle, 10);

        AssertFloat(_run.Player.Position.X).IsEqualApprox(1.5f, 0.01f);
        AssertObject(_run.Node.CurrentSavePoint).IsNull();
        AssertString(_run.Node.CurrentHazardRespawn.Id).IsEqual("Test 1,3");
    }
}
