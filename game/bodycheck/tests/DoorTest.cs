using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Modes;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests vertical doors, which move between their stops when asked to open or close.</summary>
[TestSuite]
[RequireGodotRuntime]
public class DoorTest
{
    /// <summary>
    /// The ticks given to a door's move. 10 seconds is much longer than the doors here need, so that tuning the doors'
    /// drive doesn't fail the tests.
    /// </summary>
    private const int Ticks = 600;

    private RoomRun? _run;
    private GameModeManager? _manager;
    private Timer? _endMap;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    /// <summary>
    /// Frees what each test adds to the scene tree, unpauses it, and resets the features, so that one test doesn't
    /// affect the next.
    /// </summary>
    [AfterTest]
    public void TearDown()
    {
        _endMap?.Free();
        _endMap = null;
        _manager?.Free();
        _manager = null;
        Tree.Paused = false;
        _run?.Free();
        _run = null;
        Features.Reset();
    }

    /// <summary>
    /// Adds a vertical door of <paramref name="size"/> at <paramref name="origin"/> to the room made from
    /// <paramref name="rows"/>. Both stops are in the door's leftmost column, the column of <paramref name="origin"/>.
    /// The door's top comes to rest against the open stop's row, from below. Its bottom comes to rest on the close
    /// stop's row, from above.
    /// </summary>
    private static Room RoomWithDoor(string[] rows, Vector2I origin, Vector2I size, int openStopY, int closeStopY)
    {
        Room room = RoomRun.RoomOf(rows);
        var door = new BodyConfig.VerticalDoor
        {
            Placement = new() { Id = "door", MapOrigin = origin, MapSize = size },
            OpenStop = new Vector2I(origin.X, openStopY),
            CloseStop = new Vector2I(origin.X, closeStopY),
            ProximityTurnsOn = true,
        };
        return new Room(room.Name, room.Origin, TileGrid.FromText(rows), room.EntityConfigs.Append(door));
    }

    /// <summary>The room's only door.</summary>
    private Entity Door => _run!.Node.EntitiesOf(BodyKind.VerticalDoor).Single();

    /// <summary>The door's controller, which runs its moves.</summary>
    private IActionTarget DoorController => Door.Controller!;

    /// <summary>
    /// The door is 3 tiles high and starts against its open stop. Its close stop is the floor's tile, so it closes onto
    /// the floor. Each move ends with the door within 0.05 tiles of its stop, which is the tolerance for stops in this
    /// file. The door is frozen at rest once a move ends.
    /// </summary>
    [TestCase]
    public async Task A_door_closes_onto_its_close_stop_and_opens_back_to_its_open_stop()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));

        TickTask close = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(close.IsFinished).IsTrue();
        AssertThat(Door.Freeze).IsTrue();
        AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);

        TickTask open = DoorController.Open(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(open.IsFinished).IsTrue();
        AssertThat(Door.Freeze).IsTrue();
        AssertFloat(Door.Top()).IsEqualApprox(7, 0.05f);
    }

    /// <summary>
    /// The door is 3 tiles high and starts against its open stop. Built again with the same state, the door is on its
    /// close stop as soon as the world is in the scene tree, before the first tick.
    /// </summary>
    [TestCase]
    public async Task A_door_closed_before_its_world_is_built_again_is_closed_in_the_new_world()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        Room room = RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0);
        _run = new RoomRun(room);
        TickTask close = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(close.IsFinished).IsTrue();
        // The state outlives the run, as it does when the world is built again.
        GameState state = _run.State;
        _run.Free();

        _run = new RoomRun(room, state: state);
        AssertThat(Door.Freeze).IsTrue();
        AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);
    }

    /// <summary>
    /// A stopped world stays in the tree until the end of the frame. The new world's door must pass through the old
    /// world's closed door, which is in the way of its own close stop.
    /// </summary>
    [TestCase]
    public async Task A_closed_door_is_closed_in_a_world_that_replaces_a_stopped_one()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        Room room = RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0);
        _run = new RoomRun(room);
        _ = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);

        RoomRun old = _run;
        old.Node.StopAndQueueFree();
        _run = new RoomRun(room, state: old.State);
        AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);
        old.Free();
    }

    /// <summary>
    /// The block stops the door above its close stop, so the door rests on the block at 2 tiles, not at its close stop
    /// at 1. The door's thrust presses the block a little into the floor, so the door's bottom ends a little below 2.
    /// That is why the tolerance is looser than for a stop: 0.15 tiles.
    /// </summary>
    [TestCase]
    public async Task A_door_that_meets_something_stops_there_and_counts_as_closed()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P....B..#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));

        TickTask close = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(close.IsFinished).IsTrue();
        AssertThat(Door.Freeze).IsTrue();
        AssertFloat(Door.Bottom()).IsEqualApprox(2, 0.15f);

        close = DoorController.Close(_run.Node.Tick);
        // A second close starts a move as always, but it finishes within the 5 ticks allowed here, because the door
        // rests on the block and doesn't move. The move waits a tick to start, and one more to see the door's speed is
        // zero.
        await _run.Tick(RoomRun.Idle, 5);
        AssertThat(close.IsFinished).IsTrue();
    }

    /// <summary>
    /// A toggle asked for during a close waits for the close to finish. Then it sees the door closed, and opens it.
    /// </summary>
    [TestCase]
    public async Task A_toggle_queued_behind_a_run_in_progress_runs_after_it()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));

        _ = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, 2);
        TickTask toggle = DoorController.ToggleOpenClose(_run.Node.Tick);
        // Time for the close to finish, and then the open.
        await _run.Tick(RoomRun.Idle, 2 * Ticks);

        AssertThat(toggle.IsFinished).IsTrue();
        AssertFloat(Door.Top()).IsEqualApprox(7, 0.05f);
    }

    /// <summary>
    /// The door travels 8 tiles, and has time to open all the way whatever its drive. Gravity helps it to close, so it
    /// closes faster than it opens.
    /// </summary>
    [TestCase(2, 2)]
    [TestCase(2, 1)]
    [TestCase(1.25f, 2)]
    public async Task A_door_with_far_to_travel_opens_all_the_way_and_closes_faster(float driveFrac, float topSpeed)
    {
        Features.Set(new() { DoorDriveFrac = driveFrac, DoorTopSpeed = topSpeed });
        string[] rows =
        [
            "##########",
            .. Enumerable.Repeat("#........#", 10),
            "#P.......#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 1), new Vector2I(1, 3), openStopY: 12, closeStopY: 0));

        int openTicks = await TicksToFinish(DoorController.Open(_run.Node.Tick));
        AssertFloat(Door.Top()).IsEqualApprox(12, 0.05f);
        int closeTicks = await TicksToFinish(DoorController.Close(_run.Node.Tick));
        AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);
        AssertThat(closeTicks).IsLess(openTicks);

        async Task<int> TicksToFinish(TickTask move)
        {
            int ticks = 0;
            // The slowest door here needs about 20 seconds.
            while (!move.IsFinished && ticks < 30 * 60)
            {
                await _run.Tick(RoomRun.Idle);
                ticks++;
            }
            AssertThat(move.IsFinished).IsTrue();
            return ticks;
        }
    }

    /// <summary>
    /// An idle player on the ground grips what it touches at its side, so a player that presses into the door and then
    /// lets go holds the door down. The door must lift free of the grip, even when the player carries a block, and when
    /// another block leaves the player no room to be pushed away. Whether the player grips the door depends on exactly
    /// how it comes to rest, so each case tries several times.
    /// </summary>
    /// <param name="ticksPressing">How long the player goes on pressing into the door once it starts to open.</param>
    /// <param name="pinned">Whether a block stands against the player's other side.</param>
    [TestCase(0, false)]
    [TestCase(0, true)]
    [TestCase(10, false)]
    public async Task A_door_opens_beside_a_player_that_grips_it(int ticksPressing, bool pinned)
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#...B....#",
            pinned ? "#B..P....#" : "#...P....#",
            "##########",
        ];
        PlayerInput press = new(0.5f, 0, false);
        foreach (int ticksToRest in new[] { 45, 50, 60 })
        {
            _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 1), new Vector2I(1, 3), openStopY: 6, closeStopY: 0));
            await _run.Tick(RoomRun.Idle, 20);
            await _run.Tick(press, ticksToRest);
            if (pinned)
            {
                Entity block = _run.Node.EntitiesOf(BodyKind.Block).MinBy(block => block.Position.X)!;
                block.Position = block.Position with { X = _run.Player.Left() - block.HalfSize.X };
                await _run.Tick(press, 3);
            }
            if (ticksPressing == 0)
            {
                await _run.Tick(RoomRun.Idle);
            }

            _ = DoorController.Open(_run.Node.Tick);
            await _run.Tick(press, ticksPressing);
            await _run.Tick(RoomRun.Idle, Ticks);
            AssertFloat(Door.Top()).IsEqualApprox(6, 0.05f);
            _run.Free();
        }
    }

    /// <summary>
    /// The player starts beyond <see cref="BodyCheck.Core.Features.DoorAutoTurnOnDistance"/>, so only the action turns
    /// the door on.
    /// </summary>
    [TestCase]
    public async Task A_door_turns_on_at_once_during_a_move()
    {
        string[] rows =
        [
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#P.........#",
            "############",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(9, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));

        TickTask close = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, 2);
        AssertThat(_run.State.GetEntity<DoorState>("door").IsOn).IsFalse();

        TickTask turnOn = DoorController.TurnOn(_run.Node.Tick);
        AssertThat(turnOn.IsFinished).IsTrue();
        AssertThat(_run.State.GetEntity<DoorState>("door").IsOn).IsTrue();
        AssertThat(close.IsFinished).IsFalse();
    }

    /// <summary>
    /// The map pauses the game, and the camera ends it in a physics tick, after the world's turn. A door that has only
    /// just started to open is moving so slowly that a step without its thrust would stop it. Once the map ends, the
    /// door still opens all the way. Each case opens the map at a different tick of the move.
    /// </summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(5)]
    public async Task A_door_opens_all_the_way_after_the_map_interrupts_its_start(int ticksBeforeMap)
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));
        _ = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        _manager = new GameModeManager { World = _run.Node };
        Tree.Root.AddChild(_manager);

        TickTask open = DoorController.Open(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, ticksBeforeMap);
        _manager.RequestMap();
        await _run.Tick(RoomRun.Idle, 10);
        _manager.RequestMap();
        await _run.Tick(RoomRun.Idle);
        AssertThat(_manager.GameMode).IsEqual(GameMode.EndingMap);

        // Phantom Camera's host ends its tween in a physics tick, at a priority after the world's.
        _endMap = new Timer
        {
            WaitTime = 0.001,
            OneShot = true,
            ProcessCallback = Timer.TimerProcessCallback.Physics,
            ProcessMode = Node.ProcessModeEnum.Always,
            ProcessPhysicsPriority = WorldNode.PhysicsPriority + 300,
        };
        _endMap.Timeout += _manager.NotLookingAtMap;
        Tree.Root.AddChild(_endMap);
        _endMap.Start();
        await _run.Tick(RoomRun.Idle, Ticks);

        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);
        AssertThat(open.IsFinished).IsTrue();
        AssertFloat(Door.Top()).IsEqualApprox(7, 0.05f);
    }

    /// <summary>
    /// Closing a door that is already closed leaves it closed. A toggle then opens it, because a toggle goes by the
    /// door's last action, not by a count of actions: two closes don't make it close again.
    /// </summary>
    [TestCase]
    public async Task A_door_closed_twice_stays_closed_and_a_toggle_then_opens_it()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(6, 4), new Vector2I(1, 3), openStopY: 7, closeStopY: 0));

        for (int i = 0; i < 2; i++)
        {
            _ = DoorController.Close(_run.Node.Tick);
            await _run.Tick(RoomRun.Idle, Ticks);
            AssertThat(_run.State.GetEntity<DoorState>("door").LastAction).IsEqual("Close");
            AssertFloat(Door.Bottom()).IsEqualApprox(1, 0.05f);
        }

        _ = DoorController.ToggleOpenClose(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(_run.State.GetEntity<DoorState>("door").LastAction).IsEqual("Open");
        AssertFloat(Door.Top()).IsEqualApprox(7, 0.05f);
    }

    /// <summary>
    /// The door is 3 tiles wide and 1 high, and the player stands on it as it closes into the floor's tile, so the
    /// player rides it down. Once the door is frozen at its close stop again, the player's grip still works on it, so
    /// the player runs off the door onto the floor.
    /// </summary>
    [TestCase]
    public async Task The_player_runs_on_after_riding_a_door_that_unfreezes_and_freezes_again()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#.....P..#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "##########",
        ];
        _run = new RoomRun(RoomWithDoor(rows, new Vector2I(5, 4), new Vector2I(3, 1), openStopY: 5, closeStopY: 0));
        // Let the player settle onto the open door. It is frozen open, so the player's grip is anchored to it.
        await _run.Tick(RoomRun.Idle, 30);
        AssertFloat(_run.Player.Bottom()).IsEqualApprox(5, 0.05f);

        TickTask close = DoorController.Close(_run.Node.Tick);
        await _run.Tick(RoomRun.Idle, Ticks);
        AssertThat(close.IsFinished).IsTrue();
        AssertThat(Door.Freeze).IsTrue();
        AssertFloat(_run.Player.Bottom()).IsEqualApprox(2, 0.05f);

        float start = _run.Player.Position.X;
        // Half a second of running.
        await _run.Tick(RoomRun.Right, 30);
        AssertFloat(_run.Player.Position.X - start).IsGreater(1.5f);
    }
}
