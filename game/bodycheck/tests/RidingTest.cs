using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.State;
using BodyCheck.Visuals;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests a player standing on a patrolling robot. The robot carries the player, and jumps from the robot must behave as
/// jumps from the tiles do.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class RidingTest
{
    private static readonly PlayerInput Idle = new(0, 0, false);
    private static readonly PlayerInput Jump = new(0, 0, true);

    private WorldNode _world = null!;
    private PlayerInput _input;

    private Entity Player => _world.Player;
    private Entity Robot => _world.EntitiesOf(EntityKind.Robot).Single();

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    /// <summary>
    /// Starts a world with the player a tile above a patrolling robot, and lets the player land on it over 120 ticks.
    /// The controllers are on from the start.
    /// </summary>
    private async Task Start()
    {
        _input = Idle;
        var world = new World(TestRoomLibrary.RobotRiding);
        // The robot must be awake to patrol.
        var state = new GameState(world) { Facility = { RobotDisposition = nameof(RobotDisposition.Awake) } };
        _world = WorldNode.Build(world, state, new AssetLibrary());
        _world.PlayerController.UserInputSource = () => _input;
        Tree.Root.AddChild(_world);
        await Tick(Idle, 120);
    }

    [AfterTest]
    public void TearDown() => RoomRun.FreeAndFinalize(_world);

    private async Task Tick(PlayerInput input, int ticks = 1)
    {
        _input = input;
        for (int i = 0; i < ticks; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>
    /// An idle player stays in the same place on the robot while the robot patrols for 30 seconds. The robot must cover
    /// a long distance, so that the player is carried a long way. A robot drives against its friction with the floor,
    /// which the player's weight adds to, so a loaded robot walks at about two-thirds of its unloaded speed. The
    /// 50-tile threshold allows for that.
    /// </summary>
    [TestCase]
    public async Task An_idle_player_stays_where_it_stands_on_a_patrolling_robot()
    {
        await Start();
        float offset = Player.Position.X - Robot.Position.X;
        float start = Robot.Position.X;

        await Tick(Idle, 30 * 60);

        AssertThat(Robot.Position.X - start).IsGreater(50f);
        AssertThat(Player.Support).IsSame(Robot);
        AssertThat(Player.Position.X - Robot.Position.X).IsEqualApprox(offset, 0.05f);
    }

    /// <summary>
    /// Measures the rise of a held jump from the robot. It should match a held jump from the tiles, which is between
    /// four and five tiles. Letting go would stop the rise at a set height, whatever the robot took from the jump.
    /// </summary>
    [TestCase]
    public async Task A_jump_from_a_robot_is_as_high_as_a_jump_from_tiles()
    {
        await Start();
        Telemetry.Reset();

        await Tick(Jump, 120);

        AssertThat(Telemetry.Get<float>(Metric.AirRise)).IsBetween(4f, 5f);
    }

    /// <summary>
    /// The player keeps the robot's horizontal speed as it leaves the robot. The robot must be moving when the player
    /// jumps, or the check means nothing.
    /// </summary>
    [TestCase]
    public async Task A_jump_from_a_robot_keeps_the_robots_speed()
    {
        await Start();
        float robotSpeed = Robot.LinearVelocity.X;

        await Tick(Jump);
        await Tick(Idle, 2);

        AssertThat(robotSpeed).IsGreater(1f);
        AssertThat(Player.LinearVelocity.X).IsEqualApprox(robotSpeed, 0.1f);
    }
}
