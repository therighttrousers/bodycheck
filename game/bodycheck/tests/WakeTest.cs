using System;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;
using BodyCheck.State;

using GdUnit4;

using static BodyCheck.Tests.RoomRun;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests that robots sleep in the background strip, and wake and move to the foreground strip when the game state's
/// <see cref="FacilityState.RobotDisposition"/> changes.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WakeTest
{
    private RoomRun? _run;

    private RobotEntity Robot => (RobotEntity)_run!.Node.EntitiesOf(EntityKind.Robot).Single();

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
}
