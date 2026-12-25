using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests crossing between the foreground strip and the background strip, and what the player meets in each: its tiles,
/// its spikes and its entities.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CrossTest
{
    private static readonly PlayerInput Cross = new(CrossHeld: true);
    private static readonly PlayerInput AimRight = new(1, 0, PhaseHeld: true);

    /// <summary>A flat room, with the player near its left end.</summary>
    private static readonly string[] Flat =
        ["############", "#..........#", "#..........#", "#.P........#", "############", "############", "############"];

    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
        Features.Reset();
    }

    /// <summary>
    /// Starts a room whose strips have the tiles of <paramref name="rows"/> and <paramref name="background"/>. The
    /// entities are those of <paramref name="rows"/> and <paramref name="configs"/>. Waits for the bodies to settle.
    /// </summary>
    private async Task<Entity> Start(string[] rows, string[]? background = null, params EntityConfig[] configs)
    {
        Room text = RoomRun.RoomOf(rows);
        _run = new RoomRun(new Room(
            "Test", default, TileGrid.FromText(rows), text.EntityConfigs.Concat(configs),
            backgroundTiles: background is null ? null : TileGrid.FromText(background)));
        await _run.Tick(RoomRun.Idle, 30);
        return _run.Player;
    }

    /// <summary>Presses cross once, then waits for longer than a press is buffered.</summary>
    private async Task PressCross()
    {
        await _run!.Tick(Cross);
        await _run.Tick(RoomRun.Idle, 20);
    }

    private static EntityConfig.BackgroundProp Lamp(Vector2I origin, Vector2I size) => new()
    {
        Id = "lamp",
        MapOrigin = origin,
        MapSize = size,
        MapColor = Colors.White,
        Model = BackgroundPropModel.WideLamp,
        ProximityTurnsOn = false,
    };

    [TestCase]
    public async Task Crossing_moves_the_player_to_the_other_strip_and_back()
    {
        Entity player = await Start(Flat);
        Vector3 start = player.Position;

        await PressCross();
        AssertThat(player.Position.Z).IsEqual(Constants.BackgroundZ);
        AssertFloat(player.Position.DistanceTo(start with { Z = Constants.BackgroundZ })).IsLess(0.02f);
        AssertBool(player.OnGround).IsTrue();

        await PressCross();
        AssertThat(player.Position.Z).IsEqual(Constants.ForegroundZ);
    }

    [TestCase]
    public async Task The_player_cant_cross_without_the_ability()
    {
        Entity player = await Start(Flat);
        _run!.State.Player.CanCross = false;

        await PressCross();
        AssertThat(player.Strip).IsEqual(Strip.Foreground);
    }

    /// <summary>The background's tiles fill the player's place, so the player's box would be inside them.</summary>
    [TestCase]
    public async Task The_player_cant_cross_into_tiles()
    {
        Entity player = await Start(Flat, [.. Enumerable.Repeat("############", Flat.Length)]);
        var cues = new List<EntityCue>();
        player.CueRaised += cues.Add;

        await PressCross();
        AssertThat(player.Strip).IsEqual(Strip.Foreground);
        AssertArray(cues).ContainsExactly(EntityCue.CrossCancelled);
    }

    [TestCase]
    public async Task The_player_cant_cross_into_an_entity()
    {
        Entity player = await Start(Flat, null, Lamp(new(1, 3), new(3, 2)));

        await PressCross();
        AssertThat(player.Strip).IsEqual(Strip.Foreground);
    }

    /// <summary>The hole under the player is only in the background, so the player falls only after it crosses.</summary>
    [TestCase]
    public async Task The_player_falls_through_a_hole_in_its_own_strip_only()
    {
        string[] background = [.. Flat];
        background[4] = "##...#######";
        background[5] = "##...#######";
        Entity player = await Start(Flat, background);
        AssertFloat(player.Bottom()).IsEqualApprox(3, 0.05f);

        await _run!.Tick(Cross);
        await _run.Tick(RoomRun.Idle, 60);
        AssertFloat(player.Bottom()).IsEqualApprox(1, 0.05f);
        AssertThat(player.Strip).IsEqual(Strip.Background);

        // The foreground is solid here, so there is no way back from the bottom of the hole.
        await PressCross();
        AssertThat(player.Strip).IsEqual(Strip.Background);
    }

    /// <summary>The respawn is in the foreground, so it also brings the player back there.</summary>
    [TestCase]
    public async Task Background_spikes_hurt_only_in_the_background_and_send_the_player_back_to_the_foreground()
    {
        string[] background = [.. Flat];
        background[4] = "#^^^^^^^^^^#";
        Entity player = await Start(Flat, background);
        int respawns = 0;
        _run!.Node.PlayerHazardRespawned += () => respawns++;
        await _run.Tick(RoomRun.Idle, 10);
        AssertInt(respawns).IsEqual(0);

        await _run.Tick(Cross);
        await _run.Tick(RoomRun.Idle, 10);
        AssertInt(respawns).IsEqual(1);
        AssertThat(player.Position.Z).IsEqual(Constants.ForegroundZ);
    }

    [TestCase]
    public async Task A_background_prop_is_solid_only_in_the_background()
    {
        Entity player = await Start(Flat, null, Lamp(new(5, 3), new(2, 2)));
        await _run!.Tick(RoomRun.Right, 60);
        AssertFloat(player.Position.X).IsGreater(8);

        await PressCross();
        await _run.Tick(RoomRun.Left, 60);
        AssertFloat(player.Left()).IsEqualApprox(7, 0.05f);
    }

    [TestCase]
    public async Task A_door_blocks_both_strips()
    {
        Entity player = await Start(Flat, null, new EntityConfig.VerticalDoor
        {
            Id = "door",
            MapOrigin = new(6, 3),
            MapSize = new(1, 3),
            MapColor = Colors.White,
            OpenStop = new(6, 7),
            CloseStop = new(6, 2),
            ProximityTurnsOn = false,
        });
        await _run!.Tick(RoomRun.Right, 60);
        AssertFloat(player.Right()).IsEqualApprox(6, 0.05f);

        await PressCross();
        AssertThat(player.Strip).IsEqual(Strip.Background);
        await _run.Tick(RoomRun.Right, 60);
        AssertFloat(player.Right()).IsEqualApprox(6, 0.05f);
    }

    /// <summary>The block is in the foreground, so the player can phase it only from there.</summary>
    [TestCase]
    public async Task The_player_phases_only_what_is_at_its_own_depth()
    {
        string[] rows = [.. Flat];
        rows[3] = "#.PB.......#";
        await Start(rows);

        await PressCross();
        await _run!.Tick(AimRight);
        AssertObject(_run.Node.PlayerController.Phase).IsNull();
        await _run.Tick(RoomRun.Idle, 10);

        await PressCross();
        await _run.Tick(AimRight);
        AssertObject(_run.Node.PlayerController.Phase).IsNotNull();
    }

    /// <summary>The player passes the lamp's edge a few ticks after the press, and crosses then.</summary>
    [TestCase]
    public async Task A_press_just_before_the_way_is_clear_still_crosses()
    {
        Entity player = await Start(Flat, null, Lamp(new(1, 3), new(3, 2)));
        while (player.Left() < 3.8f)
        {
            await _run!.Tick(RoomRun.Right);
        }

        await _run!.Tick(new PlayerInput(1, CrossHeld: true));
        AssertThat(player.Strip).IsEqual(Strip.Foreground);
        await _run.Tick(RoomRun.Right, 5);
        AssertThat(player.Strip).IsEqual(Strip.Background);
    }
}
