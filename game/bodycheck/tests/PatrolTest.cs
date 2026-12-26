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

/// <summary>Tests that a patrolling robot turns around at ledges.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PatrolTest
{
    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
    }

    /// <summary>
    /// The robot patrols between two ledges for 10 seconds, which is long enough to reach each one more than once. The
    /// first room has deep drops, and the second has a gap and a step down, each one tile wide or deep.
    /// </summary>
    [TestCase("....R.....", "..######..", "..######..")]
    [TestCase("....R.....", "#.######..", "##########")]
    public async Task A_robot_patrols_between_ledges_without_falling(string robotRow, string floorRow, string bottomRow)
    {
        var state = new GameState { Facility = { RobotDisposition = nameof(RobotDisposition.Awake) } };
        _run = new RoomRun(
            RoomOf(
                "......................",
                "P..........." + robotRow,
                "#..........." + floorRow,
                "#..........." + bottomRow),
            state: state);
        Entity robot = _run.Node.EntitiesOf(EntityKind.Robot).Single();
        await _run.Tick(Idle, 30);
        float floor = robot.Bottom();

        float lowest = floor, farthestLeft = robot.Left(), farthestRight = robot.Right();
        await _run.Tick(Idle, 600, () =>
        {
            lowest = MathF.Min(lowest, robot.Bottom());
            farthestLeft = MathF.Min(farthestLeft, robot.Left());
            farthestRight = MathF.Max(farthestRight, robot.Right());
        });

        // The floor is from 14 to 20 along x. The robot must reach both of its ends, or it hasn't turned at both.
        AssertThat(lowest).IsEqualApprox(floor, 0.05f);
        AssertThat(farthestLeft).IsBetween(13.5f, 14f);
        AssertThat(farthestRight).IsBetween(20f, 20.5f);
    }
}
