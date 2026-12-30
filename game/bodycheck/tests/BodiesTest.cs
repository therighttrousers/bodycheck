using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.RoomRun;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests bodies meeting each other and the tiles: collisions, pushing, blocks, and gaps in the floor.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BodiesTest
{
    /// <summary>
    /// How far, in tiles, two bodies may overlap, or a body may be inside a wall, before a test counts it as a failure.
    /// </summary>
    private const float Slack = 0.001f;

    /// <summary>
    /// How deep, in tiles, two bodies may overlap on impact. The engine finds a meeting a tick late, so bodies overlap
    /// by up to one tick's closing distance. The worst measured case is 0.15 tiles, so this limit is set just above it.
    /// </summary>
    private const float MaxImpactOverlap = 0.2f;
    /// <summary>
    /// How many ticks in a row two bodies may overlap by more than <see cref="Slack"/>. Parting takes a tick or two
    /// after the late detection, and the measured worst case is 2 ticks.
    /// </summary>
    private const int MaxImpactOverlapTicks = 3;

    private RoomRun? _run;

    /// <summary>Tracks how deeply two bodies overlap across ticks.</summary>
    private sealed class Overlap
    {
        private int _run;

        public float Deepest { get; private set; } = float.MinValue;

        /// <summary>
        /// The longest run of ticks in a row in which the overlap was deeper than <see cref="Slack"/>.
        /// </summary>
        public int LongestTicks { get; private set; }

        public void Add(float overlap)
        {
            Deepest = MathF.Max(Deepest, overlap);
            _run = overlap > Slack ? _run + 1 : 0;
            LongestTicks = Math.Max(LongestTicks, _run);
        }
    }

    private RoomRun Start(Room room, bool controllersEnabled = true)
    {
        _run = new RoomRun(room, controllersEnabled);
        return _run;
    }

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
        // Features are global, so restore the defaults for the next test.
        Features.Reset();
    }

    /// <summary>
    /// The bodies are pushed rather than driven. With every controller off and both friction features at zero, they are
    /// two boxes on a frictionless floor, and only the collision moves them.
    /// </summary>
    [TestCase(1f)]
    [TestCase(3f)]
    public async Task Colliding_bodies_share_their_momentum_without_bouncing(float movingMass)
    {
        Features.Set(new() { PlayerGroundFriction = 0, RobotEngineFriction = 0, PlayerMass = movingMass });
        RoomRun run = Start(
            RoomOf(
                "#..............................#",
                "#..............................#",
                "#....P.....R...................#",
                "################################"),
            controllersEnabled: false);
        Entity moving = run.Player;
        Entity resting = run.Node.EntitiesOf(BodyKind.Robot).Single();
        // Let both bodies settle on the floor before the push.
        await run.Tick(Idle, 10);
        // The impulse is scaled by mass, so the player's speed is 8 whatever its mass.
        moving.ApplyCentralImpulse(new Vector3(8 * moving.Mass, 0, 0));

        float momentumBefore = 0;
        float momentumAfter = 0;
        float greatestSeparationSpeed = 0;
        await run.Tick(Idle, 90, () =>
        {
            float total = moving.MomentumX() + resting.MomentumX();
            if (resting.LinearVelocity.X == 0)
            {
                momentumBefore = total;
            }
            else
            {
                if (momentumAfter == 0)
                {
                    momentumAfter = total;
                }
                greatestSeparationSpeed = MathF.Max(
                    greatestSeparationSpeed, resting.LinearVelocity.X - moving.LinearVelocity.X);
            }
        });

        // Drag removes a little under 1 percent of the momentum each tick, so allow up to 2 percent.
        AssertThat(momentumAfter).IsBetween(0.98f * momentumBefore, momentumBefore);
        // Separating faster than this would mean the bodies bounced apart.
        AssertThat(greatestSeparationSpeed).IsLess(0.01f);
        AssertThat(resting.LinearVelocity.X).IsGreater(0f);
        // The player stops at the robot's side instead of passing through it.
        AssertThat(moving.Right()).IsLessEqual(resting.Left() + Slack);
    }

    [TestCase]
    public async Task A_change_to_a_mass_feature_takes_effect_at_the_next_tick()
    {
        RoomRun run = Start(RoomOf(
            "#..........#",
            "#..P..R..B.#",
            "############"));
        Entity robot = run.Node.EntitiesOf(BodyKind.Robot).Single();
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();

        Features.Set(Features.Current with { PlayerMass = 3, RobotMass = 4, BlockMass = 5 });
        // The tree's physics frame runs before the world's tick, so the world first steps, and applies the new masses,
        // only in the second tick.
        await run.Tick(Idle, 2);

        AssertThat(run.Player.Mass).IsEqual(3f);
        AssertThat(robot.Mass).IsEqual(4f);
        AssertThat(block.Mass).IsEqual(5f);
    }

    [TestCase]
    public async Task A_body_is_not_pushed_through_a_wall_or_into_its_pusher()
    {
        RoomRun run = Start(RoomOf(
            "#..........#",
            "#..........#",
            "#....P..B..#",
            "############"));
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();
        // The wall tile starts at x = 11, so the block's right edge must stop at that line.
        const float wallFace = 11;

        float deepestInWall = float.MinValue;
        var overlap = new Overlap();
        // Four seconds: long enough for the push to reach the wall and the bodies to settle.
        await run.Tick(Right, 240, () =>
        {
            deepestInWall = MathF.Max(deepestInWall, block.Right() - wallFace);
            overlap.Add(run.Player.Right() - block.Left());
        });

        // The engine tests collisions once per tick, so a body that reaches a wall can sink into it by up to a tick's
        // movement before the engine pushes it out, as when two bodies meet.
        AssertThat(deepestInWall).IsLess(MaxImpactOverlap);
        AssertThat(overlap.Deepest).IsLess(MaxImpactOverlap);
        // The wall stops the block from moving away, so the player and the block part more slowly than bodies that meet
        // in the open. Measured over a range of starting positions, they take at most 11 ticks.
        AssertThat(overlap.LongestTicks).IsLess(15);

        // The player has pinned the block against the wall and is still pushing.
        AssertThat(block.Right()).IsLessEqual(wallFace + Slack);
        AssertThat(block.Right()).IsEqualApprox(wallFace, 0.01f);
        AssertThat(run.Player.Right()).IsEqualApprox(block.Left(), 0.01f);
    }

    /// <summary>
    /// A robot walks at most at <see cref="Features.RobotTopSpeed"/>, so a robot moving at more than 1.5 times that
    /// speed must be pushed.
    /// </summary>
    [TestCase]
    public async Task A_running_player_pushes_a_robot_faster_than_it_walks()
    {
        RoomRun run = Start(RoomOf(
            "#" + new string('.', 98) + "#",
            "#" + new string('.', 98) + "#",
            "#..P....R" + new string('.', 90) + "#",
            new string('#', 100)));
        Entity robot = run.Node.EntitiesOf(BodyKind.Robot).Single();
        float robotTopSpeed = Features.Current.RobotTopSpeed;

        var overlap = new Overlap();
        // The room is 100 tiles long, so the pair has room to speed up before reaching a wall. Ninety ticks is 1.5
        // seconds.
        await run.Tick(Right, 90, () => overlap.Add(run.Player.Right() - robot.Left()));

        AssertThat(robot.LinearVelocity.X).IsGreater(1.5f * robotTopSpeed);
        AssertThat(run.Player.LinearVelocity.X).IsEqualApprox(robot.LinearVelocity.X, 0.01f);
        AssertThat(overlap.Deepest).IsLess(MaxImpactOverlap);
        AssertThat(overlap.LongestTicks).IsLessEqual(MaxImpactOverlapTicks);
    }

    [TestCase]
    public async Task A_robot_that_walks_into_an_idle_player_turns_round()
    {
        // A laser range of zero keeps the robot from aiming at the player, so it only walks into it.
        Features.Set(new() { RobotLaserRange = 0 });
        RoomRun run = Start(RoomOf(
            "#..............................#",
            "#..............................#",
            "#....R.....P...................#",
            "################################"));
        Entity robot = run.Node.EntitiesOf(BodyKind.Robot).Single();
        float playerStart = run.Player.Position.X;

        var overlap = new Overlap();
        float robotFarthestRight = 0;
        bool turnedRound = false;
        // Three seconds for the robot to reach the player and turn round.
        await run.Tick(Idle, 180, () =>
        {
            overlap.Add(robot.Right() - run.Player.Left());
            robotFarthestRight = MathF.Max(robotFarthestRight, robot.Right());
            turnedRound |= robotFarthestRight > run.Player.Left() - 0.01f && robot.LinearVelocity.X < -1;
        });

        AssertThat(robotFarthestRight).IsGreater(run.Player.Left() - 0.01f);
        AssertThat(turnedRound).IsTrue();
        AssertThat(overlap.Deepest).IsLess(MaxImpactOverlap);
        AssertThat(overlap.LongestTicks).IsLessEqual(MaxImpactOverlapTicks);

        // The idle player barely moves, because its braking grip is far stronger than the robot's drive. So it must not
        // be pushed back by more than 0.05 tiles.
        AssertThat(run.Player.Position.X).IsEqualApprox(playerStart, 0.05f);
    }

    [TestCase]
    public async Task The_player_runs_off_an_idle_robot_about_as_quickly_as_off_tiles()
    {
        RoomRun run = Start(RoomOf(
            "#..............................#",
            "#..............................#",
            "#.....P........................#",
            "#..............................#",
            "#.....R........................#",
            "#.....B........................#",
            "################################"));
        Entity robot = run.Node.EntitiesOf(BodyKind.Robot).Single();
        // The robot stands on the block. A robot on a block doesn't patrol, so it stays still, and the player lands on
        // it.
        await run.Tick(Idle, 60);
        AssertThat(run.Player.Support).IsSame(robot);

        // The cap stops the loop if the player never clears the robot.
        int ticks = 0;
        while (run.Player.Left() < robot.Right() && ticks < 60)
        {
            await run.Tick(Right);
            ticks++;
        }

        // From rest on tiles, the player's drive carries it 0.8 tiles across the robot's head in about 10 ticks. The
        // limit of 15 ticks, a quarter of a second, checks that running off a robot takes about as long.
        AssertThat(ticks).IsLessEqual(15);
    }

    [TestCase]
    public async Task A_block_on_a_moving_platform_is_carried_by_it()
    {
        RoomRun run = Start(RoomOf(
            "#" + new string('.', 38) + "#",
            "#.P" + new string('.', 36) + "#",
            "#########" + new string('.', 30) + "#",
            "#" + new string('.', 19) + "B" + new string('.', 18) + "#",
            "#" + new string('.', 38) + "#",
            "#" + new string('.', 19) + "H" + new string('.', 18) + "#",
            "#" + new string('.', 38) + "#",
            "#" + new string('.', 38) + "#",
            new string('#', 40)));
        Entity platform = run.Node.EntitiesOf(BodyKind.Platform).Single();
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();

        float platformStart = platform.Position.X;
        float farthestFromStart = 0;
        float greatestOffset = 0;
        // Thirty seconds covers several trips: the platform's range, between columns 2 and 37, is 35 tiles, and it
        // moves at up to 6 tiles a second.
        await run.Tick(Idle, 30 * 60, () =>
        {
            farthestFromStart = MathF.Max(farthestFromStart, MathF.Abs(platform.Position.X - platformStart));
            greatestOffset = MathF.Max(greatestOffset, MathF.Abs(block.Position.X - platform.Position.X));
        });

        // The platform travels across the room, and the block stays standing on it.
        AssertThat(farthestFromStart).IsGreater(10f);
        AssertThat(block.Bottom()).IsEqualApprox(platform.Top(), 0.01f);
        // The block's centre must stay within the platform's half-width, so the block never slides off its edge. The
        // block may slide a little each time the platform turns around, so this limit is not tight.
        AssertThat(greatestOffset).IsLess(platform.HalfSize.X);
    }

    [TestCase]
    public void A_models_origin_is_at_its_bodys_anchor()
    {
        RoomRun run = Start(RoomOf(
            "#.........#",
            "#....H....#",
            "#.P.......#",
            new string('#', 11)));

        // The model is the only child that isn't a collider, joint or light.
        static float ModelY(Entity entity) => entity.GetChildren().OfType<Node3D>()
            .Single(child => child is not (CollisionShape3D or Joint3D or Light3D)).Position.Y;

        Entity platform = run.Node.EntitiesOf(BodyKind.Platform).Single();
        // A body's origin is the centre of its box. The model is offset by Entity.AnchorOffset, so that its origin lies
        // at the body's anchor (BodyTuning.Anchor). The default anchor is the bottom of the box, and a platform's is
        // its centre. That is why the expected Y values are -HalfSize.Y and 0.
        AssertThat(ModelY(run.Player)).IsEqual(-run.Player.HalfSize.Y);
        AssertThat(ModelY(run.Node.PlayerBlock)).IsEqual(-run.Node.PlayerBlock.HalfSize.Y);
        AssertThat(ModelY(platform)).IsEqual(0f);
    }

    /// <summary>
    /// Runs a platform up and down a column, with the player in the row given by <paramref name="playerRow"/>. Returns
    /// the average strain going up, the average strain going down, and the greatest strain.
    /// </summary>
    private async Task<(float Up, float Down, float Most)> StrainOnAVerticalLine(string playerRow)
    {
        string[] rows =
        [
            .. Enumerable.Repeat("#............#", 9),
            playerRow,
            "#............#",
            "#............#",
            new string('#', 14),
        ];
        // A platform three tiles wide, sliding between heights of 2 and 9 tiles.
        var platform = new BodyConfig.Platform
        {
            Placement = new()
            {
                Id = "platform",
                MapOrigin = new Vector2I(5, 2),
                MapSize = new Vector2I(3, 1),
                MapColor = Colors.Green,
            },
            RangeA = new Vector2I(6, 2),
            RangeB = new Vector2I(6, 9),
        };
        Room text = RoomOf(rows);
        RoomRun run = Start(new Room("Test", default, TileGrid.FromText(rows), [.. text.EntityConfigs, platform]));
        var entity = (StrainingEntity)run.Node.EntitiesOf(BodyKind.Platform).Single();

        // One second to settle before measuring.
        await run.Tick(Idle, 60);
        var up = new List<float>();
        var down = new List<float>();
        float most = 0;
        // Eight seconds, which is several up-and-down trips to average over.
        await run.Tick(Idle, 8 * 60, () =>
        {
            most = MathF.Max(most, entity.Strain);
            (entity.LinearVelocity.Y > 0 ? up : down).Add(entity.Strain);
        });
        return (up.Average(), down.Average(), most);
    }

    [TestCase]
    public async Task A_platform_doesnt_strain_to_move_itself()
    {
        // Strain is how hard the platform works against what pushes it, from 0 to 1. Thrust used only to move the
        // platform along its line is no strain. Nothing rides this platform, so it should barely strain.
        (_, _, float most) = await StrainOnAVerticalLine("#P...........#");

        AssertThat(most).IsLess(0.1f);
    }

    [TestCase]
    public async Task A_platform_strains_to_lift_the_player_and_not_to_lower_it()
    {
        (float up, float down, _) = await StrainOnAVerticalLine("#......P.....#");

        // The player's mass is 1, and the platform's capacity is 3.75 (three tiles at 1.25 each), so lifting the player
        // takes a strain of about 0.27. The band allows for smoothing and for the platform's motion.
        AssertThat(up).IsBetween(0.2f, 0.4f);
        // Holding the player up while going down still takes a force equal to the player's weight. Strain stays low
        // going down, because a load that pushes the platform the way it is going doesn't count.
        AssertThat(down).IsLess(0.1f);
    }

    [TestCase]
    public async Task A_platform_strains_to_hold_up_a_load_as_it_moves_sideways()
    {
        RoomRun run = Start(RoomOf(
            "#....................#",
            "#...........B........#",
            "#....................#",
            "#..........H.........#",
            "#....................#",
            "#.P..................#",
            new string('#', 22)));
        var platform = (StrainingEntity)run.Node.EntitiesOf(BodyKind.Platform).Single();

        // Ninety ticks is 1.5 seconds, many times PlatformStrainTime, so the smoothed strain has settled.
        await run.Tick(Idle, 90);

        // The platform is three tiles wide, so its capacity is three times the capacity per tile.
        float blockShare = Features.Current.BlockMass / (3 * Features.Current.PlatformCapacityPerTile);
        AssertThat(platform.Strain).IsEqualApprox(blockShare, 0.05f);
    }

    /// <summary>
    /// The player stands in the platform's path near one end of its range. The platform stalls against the player,
    /// turns round, and goes back.
    /// </summary>
    [TestCase]
    public async Task A_platform_that_the_player_stops_turns_around()
    {
        RoomRun run = Start(RoomOf(
            "#..........#",
            "#..........#",
            "#P..H......#",
            new string('#', 12)));
        Entity platform = run.Node.EntitiesOf(BodyKind.Platform).Single();

        var xs = new List<float>();
        // Eight seconds: long enough to stall, turn round and travel back.
        await run.Tick(Idle, 8 * 60, () => xs.Add(platform.Position.X));

        int stopped = xs.IndexOf(xs.Min());
        AssertThat(xs[stopped] - platform.HalfSize.X).IsGreater(run.Player.Position.X);
        AssertThat(xs.Skip(stopped).Max()).IsGreater(xs[stopped] + 2);
    }

    [TestCase]
    public async Task A_block_that_lands_on_the_players_head_stays_there_while_the_player_runs()
    {
        RoomRun run = Start(RoomOf([
            .. Enumerable.Repeat("#" + new string('.', 78) + "#", 7),
            "#B.P" + new string('.', 75) + "#",
            new string('#', 80)]));
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();
        // Let the player settle on the floor first.
        await run.Tick(Idle, 60);

        // Run for a second, so the player is at full speed when the block lands.
        await run.Tick(Right, 60);
        // The block is dropped from two tiles above the player's head.
        const float Height = 2;
        // The block starts out slipping back relative to the player at 4 tiles a second. Drag slows it as it falls, so
        // it lands slipping at about 5. It starts ahead of the player by Slip times the fall time, so it lands near the
        // centre of the player's head, and drag puts it a little behind. The fall time is how long the block takes to
        // fall Height under gravity.
        const float Slip = 4;
        float fallTime = MathF.Sqrt(2 * Height * block.Mass / block.Weight);
        block.Position = run.Player.Position
            + new Vector3(Slip * fallTime, run.Player.HalfSize.Y + Height + block.HalfSize.Y, 0);
        block.LinearVelocity = new Vector3(run.Player.LinearVelocity.X - Slip, 0, 0);
        // Keep running while the block falls and lands.
        await run.Tick(Right, 30);
        float landedOffset = block.Position.X - run.Player.Position.X;

        // Once landed, the block stops slipping and keeps its offset from the player. The only movement is as it
        // settles out of the slight tilt the landing gives it, so allow 0.05 tiles while the player runs.
        float greatestChange = 0;
        await run.Tick(Right, 90, () =>
            greatestChange = MathF.Max(greatestChange, MathF.Abs(block.Position.X - run.Player.Position.X - landedOffset)));

        AssertThat(block.Support).IsSame(run.Player);
        AssertThat(MathF.Abs(landedOffset)).IsLess(run.Player.HalfSize.X);
        AssertThat(greatestChange).IsLess(0.05f);

        // After a second of standing still, the block must still rest on the player and be level. The player steadies
        // what it carries, so stopping doesn't throw the block off.
        await run.Tick(Idle, 60);
        AssertThat(block.Support).IsSame(run.Player);
        AssertThat(MathF.Abs(block.Rotation.Z)).IsLess(0.01f);
    }

    [TestCase]
    public async Task The_player_can_push_a_block_and_it_stops_when_let_go()
    {
        RoomRun run = Start(RoomOf(
            "#..............................#",
            "#..............................#",
            "#....P.B.......................#",
            "################################"));
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();
        float blockStart = block.Position.X;

        var overlap = new Overlap();
        await run.Tick(Right, 120, () => overlap.Add(run.Player.Right() - block.Left()));
        float pushedTo = block.Position.X;
        // A second after letting go, the block must have stopped sliding.
        await run.Tick(Idle, 60);

        // Moving more than a tile shows a real push, not a nudge.
        AssertThat(pushedTo - blockStart).IsGreater(1f);
        AssertThat(overlap.Deepest).IsLess(MaxImpactOverlap);
        AssertThat(overlap.LongestTicks).IsLessEqual(MaxImpactOverlapTicks);
        AssertThat(block.LinearVelocity.X).IsEqualApprox(0f, 0.0001f);
    }

    [TestCase]
    public async Task A_jump_from_a_block_is_as_high_as_a_jump_from_tiles_and_leaves_the_block_where_it_was()
    {
        RoomRun run = Start(RoomOf(
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#....P.........................#",
            "#....B.........................#",
            "################################"));
        Entity block = run.Node.EntitiesOf(BodyKind.Block).Single();
        // Let the player settle on the block first.
        await run.Tick(Idle, 30);
        float blockStart = block.Position.X;
        AssertThat(run.Player.Support).IsSame(block);

        // Clear telemetry, so the rise read afterwards comes from this jump alone.
        Telemetry.Reset();
        // Jump is held, because letting go would stop the rise at a set height, whatever the block took from the jump.
        // Two seconds is enough for the jump to land, which is when the rise is reported.
        await run.Tick(Jump, 120);

        // A held jump from tiles rises between 4 and 5 tiles, so a held jump from a block must too.
        AssertThat(Telemetry.Get<float>(Metric.AirRise)).IsBetween(4f, 5f);
        AssertThat(block.Position.X).IsEqualApprox(blockStart, 0.01f);
    }

    /// <summary>
    /// The player is at the bottom of a one-tile shaft, pressed against its left wall, beside a hole in the tiles. The
    /// player must report contact with both the floor and the wall. When tiles were boxes, the hole split the wall into
    /// two boxes, and their contacts crowded out the floor's.
    /// </summary>
    [TestCase]
    public async Task Regression_the_player_is_on_the_ground_against_a_wall_of_several_tile_boxes()
    {
        RoomRun run = Start(RoomOf(
            "########",
            "#......#",
            "#......#",
            "#......#",
            "####P###",
            "#.##.###",
            "####.###",
            "########"));
        // Half a second: the player falls to the bottom of the shaft and presses left.
        await run.Tick(Left, 30);

        AssertThat(run.Player.Contacts).IsEqual(Contacts.Floor | Contacts.Left);
    }

    /// <summary>
    /// Every combination of a number of ticks spent running toward the wall and a number of ticks then spent holding
    /// jump. When tiles were boxes, most of them caught the player on a seam.
    /// </summary>
    public static IEnumerable<(int, int)> WallJumpTestData =>
        from runUp in new int[] { 6, 9, 12 }
        from hold in new int[] { 3, 4, 5, 8, 10 }
        select (runUp, hold);

    /// <summary>
    /// The player runs at a wall, jumps, and slides up and down it. Each row of the wall is a different shape on its
    /// far side, so every tile row of the wall's face is a seam if the tiles are boxes. Nothing may catch the player on
    /// the wall: it touches no floor or ceiling until it lands.
    /// </summary>
    [TestCase]
    [DataPoint(nameof(WallJumpTestData))]
    public async Task Regression_the_player_does_not_catch_on_a_wall((int, int) data)
    {
        var (runUp, hold) = data;

        RoomRun run = Start(RoomOf(
            "########",
            "#....###",
            "#....#.#",
            "#....###",
            "#....#.#",
            "#....###",
            "#....#.#",
            "#....###",
            "#....#.#",
            "#P...###",
            "########"));
        await run.Tick(Idle, 10);
        float floor = run.Player.Bottom();
        var caught = new List<string>();
        void Check()
        {
            Contacts across = run.Player.Contacts & (Contacts.Floor | Contacts.Ceiling);
            if (across != Contacts.None && run.Player.Bottom() > floor + 0.01f)
            {
                caught.Add($"{across} at {run.Player.Bottom() - floor:F3} tiles up");
            }
        }

        await run.Tick(Right, runUp);
        // The jump's first tick still reports the floor it left.
        await run.Tick(Right with { JumpHeld = true });
        await run.Tick(Right with { JumpHeld = true }, hold - 1, Check);
        // Two seconds, enough to land.
        await run.Tick(Right, 120, Check);

        AssertThat(caught).IsEmpty();
    }

    /// <summary>
    /// Every combination of a start offset on the block, in tiles, and a number of ticks spent running right.
    /// </summary>
    public static IEnumerable<(float, int)> BoostTestData =>
        from position in new float[] { -0.3f, -0.4f, -0.5f, -0.6f }
        from ticks in new int[] { 5, 6, 7, 8, 9, 10 }
        select (position, ticks);

    /// <summary>
    /// Running off a block and jumping must not give a large boost. A block that the player runs across tips up under it
    /// like a seesaw, and a jump from ground that rises goes higher, so the jump may rise a little more than usual.
    /// </summary>
    [TestCase]
    [DataPoint(nameof(BoostTestData))]
    public async Task Regression_the_player_cannot_get_a_large_boost_from_running_off_a_block((float, int) data)
    {
        var (position, ticks) = data;

        RoomRun run = Start(RoomOf(
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#......P.......................#",
            "#......B.......................#",
            "################################"));

        // Shift the player on the block, let it settle there, then run right for the given ticks.
        run.Player.Position += new Vector3(position, 0, 0);
        await run.Tick(Idle, 10);
        await run.Tick(Right, ticks);
        // Hold jump for two seconds. The player lands within them, and the landing reports the rise.
        await run.Tick(Jump, 120);

        // Holding jump for 120 ticks gives the tallest jump, which rises about 4.5 tiles, or up to about 5.4 from a
        // block that tips. The fallback is huge, so a jump that never lands fails the test.
        AssertThat(Telemetry.Get(Metric.AirRise, 1e10f)).IsLess(5.5f);
    }
}
