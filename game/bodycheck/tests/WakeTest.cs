using System;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.RoomRun;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests that robots sleep in the background strip, and wake and move to the foreground strip when the game state's
/// <see cref="FacilityState.RobotDisposition"/> changes. Also tests that a lampfly wakes before it flies.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WakeTest
{
    private RoomRun? _run;

    private RobotEntity Robot => (RobotEntity)_run!.Node.EntitiesOf(BodyKind.Robot).Single();

    private RoomRun Start(RobotDisposition disposition)
    {
        var state = new GameState { Facility = { RobotDisposition = disposition.ToString() } };
        _run = new RoomRun(
            RoomOf(
                "############",
                "#..........#",
                "#..........#",
                "#P.......R.#",
                "############"),
            state: state);
        return _run;
    }

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
        Features.Reset();
    }

    /// <summary>
    /// A woken robot must reach the foreground strip exactly, because nothing moves it along Z afterwards.
    /// </summary>
    [TestCase]
    public async Task A_woken_robot_moves_from_behind_the_playable_area_into_it()
    {
        RoomRun run = Start(RobotDisposition.Asleep);
        await run.Tick(Idle, 30);
        AssertThat(Robot.WakeState).IsEqual(WakeState.Asleep);
        AssertThat(Robot.Position.Z).IsEqual(Constants.BackgroundZ);

        run.State.Facility.RobotDisposition = nameof(RobotDisposition.Awake);
        await run.Tick(Idle, 180);

        AssertThat(Robot.WakeState).IsEqual(WakeState.Awake);
        AssertThat(Robot.Position.Z).IsEqual(0f);
    }

    [TestCase]
    public async Task A_robot_that_is_told_to_stop_attacking_turns_its_laser_off()
    {
        RoomRun run = Start(RobotDisposition.Attacking);
        for (int i = 0; i < 600 && Robot.Laser.Stage != LaserStage.Firing; i++)
        {
            await run.Tick(Idle);
        }
        AssertThat(Robot.Laser.Stage).IsEqual(LaserStage.Firing);

        run.State.Facility.RobotDisposition = nameof(RobotDisposition.Awake);
        // Long enough for the shot to end and for the laser to aim again if it could.
        await run.Tick(Idle, 180);

        AssertThat(Robot.Laser.Stage).IsEqual(LaserStage.Off);
    }

    /// <summary>
    /// The models must be posed before the first tick, because a frame can come before it, and a pause can leave that
    /// frame on the screen.
    /// </summary>
    [TestCase(RobotDisposition.Asleep, "Asleep")]
    [TestCase(RobotDisposition.Awake, "Idle")]
    public void Models_are_posed_as_soon_as_the_world_is_in_the_tree(RobotDisposition disposition, string robotPose)
    {
        RoomRun run = Start(disposition);

        AssertThat(PoseOf(Robot)).IsEqual(robotPose);
        AssertThat(PoseOf(run.Player)).IsEqual("Idle");

        static string PoseOf(Entity entity) =>
            entity.FindChildren("*", "AnimationTree", owned: false)
                .Single()
                .Get("parameters/playback")
                .As<AnimationNodeStateMachinePlayback>()
                .GetCurrentNode();
    }

    /// <summary>
    /// The lampfly must land on the robot where it sleeps, in the background strip, and not on the floor. That must not
    /// depend on which of them comes first in the level. Both are in place before the first tick.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void A_sleeping_lampfly_starts_on_top_of_the_sleeping_robot_below_it(bool lampflyFirst)
    {
        var lampflyConfig = new BodyConfig.Lampfly
        {
            Placement = new() { Id = "lampfly", MapOrigin = new Vector2I(9, 5), MapSize = new Vector2I(1, 1) },
        };
        string[] rows =
        [
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#P.......R.#",
            "############",
        ];
        Room text = RoomOf(rows);
        var state = new GameState { Facility = { RobotDisposition = nameof(RobotDisposition.Asleep) } };
        _run = new RoomRun(
            new Room(
                text.Name,
                text.Origin,
                TileGrid.FromText(rows),
                lampflyFirst ? [lampflyConfig, .. text.EntityConfigs] : [.. text.EntityConfigs, lampflyConfig]),
            state: state);
        var lampfly = (SwitchEntity)_run.Node.EntitiesOf(BodyKind.Lampfly).Single();

        AssertThat(Robot.Position.Z).IsEqual(Constants.BackgroundZ);
        AssertThat(lampfly.Bottom()).IsEqualApprox(Robot.Top(), 0.02f);
    }

    /// <summary>
    /// The lampfly's box starts high above the floor, so the lampfly must drop to the floor, wake there, and then rise.
    /// </summary>
    [TestCase]
    public async Task A_lampfly_wakes_on_the_ground_for_half_a_second_and_then_rises()
    {
        var lampflyConfig = new BodyConfig.Lampfly
        {
            Placement = new() { Id = "lampfly", MapOrigin = new Vector2I(4, 4), MapSize = new Vector2I(1, 1) },
        };
        string[] rows =
        [
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#.P........#",
            "############",
        ];
        Room text = RoomOf(rows);
        _run = new RoomRun(new Room(
            text.Name, text.Origin, TileGrid.FromText(rows), [.. text.EntityConfigs, lampflyConfig]));
        var lampfly = (SwitchEntity)_run.Node.EntitiesOf(BodyKind.Lampfly).Single();

        // The lampfly turns on in the first tick, because the player starts near it.
        await _run.Tick(Idle, 2);
        AssertThat(lampfly.IsOn).IsTrue();
        float ground = lampfly.Position.Y;
        AssertThat(ground).IsEqualApprox(1 + lampfly.HalfSize.Y, 0.02f);

        await _run.Tick(Idle, (int)(0.4f * Engine.PhysicsTicksPerSecond));
        AssertThat(lampfly.Position.Y).IsEqualApprox(ground, 0.02f);

        await _run.Tick(Idle, Engine.PhysicsTicksPerSecond);
        AssertThat(lampfly.Position.Y).IsGreater(ground + 0.1f);
        AssertThat(lampfly.Position.Z).IsEqual(Constants.BackgroundZ);
    }

    /// <summary>
    /// A death replaces a world whose lampfly flies with one whose lampfly sleeps. The old lampfly is where the new one
    /// starts, and must not stop the new one from dropping to the floor.
    /// </summary>
    [TestCase]
    public async Task A_sleeping_lampfly_starts_on_the_floor_in_a_world_that_replaces_one_where_it_flew()
    {
        var lampflyConfig = new BodyConfig.Lampfly
        {
            Placement = new() { Id = "lampfly", MapOrigin = new Vector2I(4, 4), MapSize = new Vector2I(1, 1) },
        };
        string[] rows =
        [
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#.P........#",
            "############",
        ];
        Room text = RoomOf(rows);
        var room = new Room(text.Name, text.Origin, TileGrid.FromText(rows), [.. text.EntityConfigs, lampflyConfig]);
        _run = new RoomRun(room);
        // Long enough for the lampfly to wake and fly up to where its box is.
        await _run.Tick(Idle, 3 * Engine.PhysicsTicksPerSecond);
        AssertThat(_run.Node.EntitiesOf(BodyKind.Lampfly).Single().Position.Y).IsGreater(3);

        RoomRun old = _run;
        old.Node.StopAndQueueFree();
        _run = new RoomRun(room);
        Entity lampfly = _run.Node.EntitiesOf(BodyKind.Lampfly).Single();
        AssertThat(lampfly.Bottom()).IsEqualApprox(1, 0.02f);
        old.Free();
    }
}
