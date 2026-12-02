using System.Collections.Generic;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests the player spawning its block under itself.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SpawnTest
{
    /// <summary>The input that holds spawn, with no movement.</summary>
    private static readonly PlayerInput Spawn = new(0, 0, false, SpawnHeld: true);

    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
    }

    /// <summary>
    /// Spawns after the player has landed, then waits ten ticks for the block to settle. The block is on the floor, and
    /// the player stands on it.
    /// </summary>
    [TestCase]
    public async Task Spawning_on_the_floor_lifts_the_player_onto_the_block()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P....#",
            "##########"));
        await _run.Tick(RoomRun.Idle, 30);
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        float floor = player.Bottom();
        AssertBool(block.Visible).IsFalse();

        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertBool(block.Visible).IsTrue();
        AssertFloat(block.Bottom()).IsEqualApprox(floor, 0.01f);
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);
        AssertBool(player.OnGround).IsTrue();
    }

    /// <summary>
    /// Spawns again once the cooldown has passed, and the block moves to the player. A spawn inside the cooldown does
    /// nothing, so the block stays behind.
    /// </summary>
    [TestCase]
    public async Task Spawning_again_takes_the_block_from_where_it_was_after_the_cooldown()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "##############",
            "#............#",
            "#............#",
            "#............#",
            "#..P.........#",
            "##############"));
        await _run.Tick(RoomRun.Idle, 30);
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);

        await _run.Tick(RoomRun.Right, 40);
        await _run.Tick(RoomRun.Idle, 60);
        AssertFloat(player.Position.X - block.Position.X).IsGreater(2);

        // The second spawn comes about 110 ticks after the first, so the cooldown must be shorter than that.
        AssertFloat(Features.Current.PlayerSpawnCooldownTime).IsLess(110 / 60f);
        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertFloat(block.Position.X).IsEqualApprox(player.Position.X, 0.05f);
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);

        // This spawn is inside the cooldown, so it does nothing and the block stays behind.
        await _run.Tick(RoomRun.Right, 40);
        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertFloat(player.Position.X - block.Position.X).IsGreater(2);
    }

    /// <summary>
    /// The player walks into the left wall, and spawns there. The block is wider than the player, so centred on a
    /// player against the wall, it would be in the wall. So the block is placed beside the wall, on the floor.
    /// </summary>
    [TestCase]
    public async Task Spawning_against_a_wall_puts_the_block_beside_it_on_the_floor()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P....#",
            "##########"));
        // Walk into the left wall. Its tile is at x = 0, and its face, which the player and block touch, is at x = 1.
        await _run.Tick(RoomRun.Left, 60);
        await _run.Tick(RoomRun.Idle, 30);
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        float floor = player.Bottom();
        AssertFloat(player.Left()).IsEqualApprox(1, 0.01f);

        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertBool(block.Visible).IsTrue();
        AssertFloat(block.Left()).IsEqualApprox(1, 0.01f);
        AssertFloat(block.Bottom()).IsEqualApprox(floor, 0.01f);
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);
        AssertBool(player.OnGround).IsTrue();
    }

    /// <summary>
    /// The overhang is a ceiling two tiles above the floor, so the player can't stand on the block under it. The spawn
    /// is cancelled with a cue. The next spawn waits for the short cancel cooldown, not the full cooldown.
    /// </summary>
    [TestCase]
    public async Task Spawning_with_no_room_to_stand_on_the_block_is_cancelled()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "##########",
            "#........#",
            "#........#",
            "#####....#",
            "#........#",
            "#P.......#",
            "##########"));
        await _run.Tick(RoomRun.Idle, 30);
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        var cues = new List<EntityCue>();
        player.CueRaised += cues.Add;
        Vector3 start = player.Position;

        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle);
        AssertBool(block.Visible).IsFalse();
        AssertArray(cues).ContainsExactly(EntityCue.SpawnCancelled);
        AssertFloat(player.Position.Y).IsEqualApprox(start.Y, 0.01f);

        // Walk clear of the overhang, about 56 ticks in all. That is longer than the cancel cooldown and shorter than
        // the full one.
        await _run.Tick(RoomRun.Right, 35);
        await _run.Tick(RoomRun.Idle, 20);
        AssertFloat(player.Left()).IsGreater(5);
        AssertFloat(Features.Current.PlayerSpawnCancelCooldownTime).IsLess(56 / 60f);
        AssertFloat(Features.Current.PlayerSpawnCooldownTime).IsGreater(56 / 60f);
        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertBool(block.Visible).IsTrue();
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);
    }

    /// <summary>
    /// Nudges the player sideways within the one-tile shaft before spawning, so the player is at different points in
    /// it. The block is exactly as wide as the shaft, so it is in the same place wherever in the shaft the player
    /// stands: centred at x = 2.5. The player lands on it wherever they are.
    /// </summary>
    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1)]
    public async Task Spawning_at_the_bottom_of_a_one_tile_shaft_lifts_the_player_onto_the_block(int nudge)
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "##.##",
            "##.##",
            "##.##",
            "##.##",
            "##P##",
            "#####"));
        await _run.Tick(RoomRun.Idle, 30);
        await _run.Tick(new PlayerInput(nudge, 0, false), 10);
        await _run.Tick(RoomRun.Idle, 10);
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        float floor = player.Bottom();

        await _run.Tick(Spawn);
        await _run.Tick(RoomRun.Idle, 10);
        AssertBool(block.Visible).IsTrue();
        AssertFloat(block.Position.X).IsEqualApprox(2.5f, 0.01f);
        AssertFloat(block.Bottom()).IsEqualApprox(floor, 0.01f);
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);
        AssertBool(player.OnGround).IsTrue();
    }

    /// <summary>
    /// The player is still in the air when he spawns, so the block starts under him. Then the block falls to the floor
    /// with him on top of it.
    /// </summary>
    [TestCase]
    public async Task Spawning_while_falling_down_a_one_tile_shaft_puts_the_block_under_the_player()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "##.##",
            "##P##",
            "##.##",
            "##.##",
            "##.##",
            "##.##",
            "##.##",
            "##.##",
            "##.##",
            "#####"));
        var player = _run.Player;
        var block = _run.Node.PlayerBlock;
        await _run.Tick(RoomRun.Idle, 10);
        // Still falling after ten ticks.
        AssertBool(player.OnGround).IsFalse();

        await _run.Tick(Spawn);
        AssertBool(block.Visible).IsTrue();
        AssertFloat(block.Top()).IsEqualApprox(player.Bottom(), 0.1f);

        // Time for the block to fall to the floor.
        await _run.Tick(RoomRun.Idle, 90);
        AssertFloat(block.Bottom()).IsEqualApprox(1, 0.01f);
        AssertFloat(player.Bottom()).IsEqualApprox(block.Top(), 0.01f);
    }
}
