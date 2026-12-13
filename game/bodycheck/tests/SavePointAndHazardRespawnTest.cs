using System.Collections.Generic;
using System.Threading.Tasks;

using BodyCheck.Core.WorldData;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>A respawn is where the player starts when the world restarts, and coming near one sets it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class RespawnTest
{
    /// <summary>
    /// A room with two respawns on the floor, 4 and 12 tiles to the right of the player start at the left. A respawn's
    /// id is the room's name, then its column and row in the text, as <see cref="Room.FromText"/> makes them. So "Test
    /// 5,3" is the first respawn.
    /// </summary>
    private static readonly string[] Rows =
    [
        "################",
        "#..............#",
        "#..............#",
        "#P...S.......S.#",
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
    /// The player must come within reach of a respawn to make it the current one, so none is current at first: the
    /// nearer respawn starts 3.1 tiles from the player's box, out of reach. The player runs right past both respawns,
    /// then back past the nearer one, so that one is reached twice.
    /// </summary>
    [TestCase]
    public async Task Coming_within_reach_of_a_respawn_makes_it_the_current_one()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        var reached = new List<string>();
        _run.Node.CurrentRespawnChanged += respawn => reached.Add(respawn.Id);

        await _run.Tick(RoomRun.Idle, 10);
        AssertObject(_run.Node.CurrentRespawn).IsNull();

        await _run.Tick(RoomRun.Right, 60);
        await _run.Tick(RoomRun.Left, 40);
        AssertArray(reached).ContainsExactly("Test 5,3", "Test 13,3", "Test 5,3");
        AssertString(_run.Node.CurrentRespawn?.Id).IsEqual("Test 5,3");
    }

    [TestCase]
    public async Task The_player_starts_at_the_respawn_it_is_given()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows), respawnId: "Test 13,3");
        await _run.Tick(RoomRun.Idle, 10);

        AssertFloat(_run.Player.Position.X).IsEqualApprox(13.5f, 0.01f);
        AssertString(_run.Node.CurrentRespawn?.Id).IsEqual("Test 13,3");
    }

    [TestCase]
    public async Task The_player_starts_at_the_player_start_if_the_respawn_is_gone()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows), respawnId: "Removed");
        await _run.Tick(RoomRun.Idle, 10);

        AssertFloat(_run.Player.Position.X).IsEqualApprox(1.5f, 0.01f);
        AssertObject(_run.Node.CurrentRespawn).IsNull();
    }
}
