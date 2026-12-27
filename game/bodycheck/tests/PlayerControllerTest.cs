using System;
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
/// Tests the player's movement: running, jumping, the thrust that extends a jump, the grace windows around a jump, and
/// corner correction.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PlayerControllerTest
{
    /// <summary>One physics tick, in seconds. The tests count ticks at the game's 60 ticks per second.</summary>
    private const float Dt = 1f / 60;

    /// <summary>Inputs that press nothing, press right, or press jump.</summary>
    private static readonly PlayerInput Idle = new(0, 0, false);
    private static readonly PlayerInput Right = new(1, 0, false);
    private static readonly PlayerInput Jump = new(0, 0, true);

    /// <summary>
    /// The player's body without drag, so that drag does not change the speed or height that a test measures.
    /// </summary>
    private static readonly BodyTuning NoDrag = BodyTuning.Player with { Drag = 0 };

    /// <summary>
    /// Features in which thrust equals the player's weight, so that thrust cancels gravity while it lasts.
    /// </summary>
    private static readonly Features FullThrust = new() { PlayerJumpThrustFrac = 1 };

    private WorldNode? _world;
    private PlayerInput _input;

    /// <summary>The gravity that the world uses, read from the project settings.</summary>
    private static readonly float Gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

    /// <summary>
    /// The number of ticks on which a held jump gets thrust at a time scale of 1: the ticks that start within the
    /// thrust time.
    /// </summary>
    private static int ThrustTicks => (int)MathF.Ceiling(Features.Current.PlayerJumpThrustTime / Dt);

    private Entity Player => _world!.Player;
    private Vector3 Velocity => Player.LinearVelocity;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    /// <summary>
    /// Starts a world, replacing any world loaded before, so a test can call it twice. The features and body tuning,
    /// when given, replace the defaults. The room, when given, replaces the empty room, and then height and the
    /// player's tile don't apply. The world settles for <paramref name="settleTicks"/> ticks before a test acts, so
    /// pass 0 for a player that starts in the air.
    /// </summary>
    private async Task Start(
        Features? features = null, BodyTuning? body = null,
        int height = 20, int playerX = 1, int playerY = 1, int settleTicks = 30, Room? room = null)
    {
        _world?.Free();
        Features.Set(features ?? new());
        _input = Idle;
        Room frame = room ?? TestRoomLibrary.EmptyFrame(60, height, playerX, playerY);
        var world = new World(frame);
        _world = WorldNode.Build(world, new GameState(world), new AssetLibrary(), playerBody: body);
        _world.PlayerController.UserInputSource = () => _input;
        Tree.Root.AddChild(_world);
        await Tick(Idle, settleTicks);
    }

    /// <summary>
    /// Frees the world and resets the global state that the tests change: the features and the time scale.
    /// </summary>
    [AfterTest]
    public void TearDown()
    {
        if (_world is not null)
        {
            RoomRun.FreeAndFinalize(_world);
        }
        _world = null;
        Features.Reset();
        Engine.TimeScale = 1;
    }

    /// <summary>Applies input for the given number of physics ticks.</summary>
    private async Task Tick(PlayerInput input, int ticks = 1)
    {
        _input = input;
        for (int i = 0; i < ticks; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>
    /// Holds jump for <paramref name="ticksHeld"/> ticks, then waits 120 ticks for the player to land, and returns the
    /// rise. The rise is reported on landing, so the wait lets the jump finish first.
    /// </summary>
    private async Task<float> ApexOfJump(int ticksHeld)
    {
        Telemetry.Reset();
        await Tick(Jump, ticksHeld);
        await Tick(Idle, 120);
        return Telemetry.Get<float>(Metric.AirRise);
    }

    /// <summary>
    /// Drive falls off as speed approaches top speed, and drag opposes it. Speed therefore settles where the two
    /// balance, at drive / (drive / top speed + drag). The test runs 120 ticks to reach that steady state.
    /// </summary>
    [TestCase]
    public async Task Running_settles_at_the_speed_where_drive_balances_drag()
    {
        await Start();
        float drive = Features.Current.PlayerGroundDriveForce;
        float balance = drive / (drive / Features.Current.PlayerTopSpeed + Player.Tuning.Drag);

        await Tick(Right, 120);

        AssertThat(Velocity.X).IsEqualApprox(balance, 0.001f);
    }

    /// <summary>
    /// Without drag, the drive is the only force that changes speed. The drive fades to nothing at top speed, so speed
    /// approaches top speed from below.
    /// </summary>
    [TestCase]
    public async Task Running_without_drag_approaches_top_speed_without_passing_it()
    {
        await Start(body: NoDrag);

        await Tick(Right, 120);

        AssertThat(Velocity.X).IsBetween(0.99f * Features.Current.PlayerTopSpeed, Features.Current.PlayerTopSpeed);
    }

    /// <summary>
    /// Speed rises quickly. After 20 ticks, a third of a second, the player has reached most of top speed.
    /// </summary>
    [TestCase]
    public async Task Running_reaches_most_of_top_speed_quickly()
    {
        await Start();

        await Tick(Right, 20);

        AssertThat(Velocity.X).IsGreater(0.8f * Features.Current.PlayerTopSpeed);
    }

    /// <summary>
    /// Driving does not brake a body that is faster than top speed. A controller sees an impulse only after the
    /// engine's next step, so the push gets a tick of its own with the controllers off. With no ground friction,
    /// nothing brakes the push during that tick.
    /// </summary>
    [TestCase]
    public async Task Driving_does_not_slow_a_body_that_is_over_top_speed()
    {
        await Start(new() { PlayerGroundFriction = 0 }, body: NoDrag);

        _world!.ControllersEnabled = false;
        Player.ApplyCentralImpulse(new Vector3(20, 0, 0) * Player.Mass);
        await Tick(Idle);
        _world!.ControllersEnabled = true;

        await Tick(Right, 30);

        AssertThat(Velocity.X).IsEqualApprox(20f, 0.001f);
    }

    /// <summary>
    /// Disables the player's processing, so that its controller stops driving. The disable mode keeps the body in the
    /// physics world, so only the driving stops.
    /// </summary>
    [TestCase]
    public async Task A_disabled_player_does_not_drive()
    {
        await Start();
        float startX = Player.Position.X;

        Player.DisableMode = CollisionObject3D.DisableModeEnum.KeepActive;
        Player.ProcessMode = Node.ProcessModeEnum.Disabled;
        await Tick(Right, 30);

        AssertThat(Player.Position.X).IsEqualApprox(startX, 0.001f);
    }

    /// <summary>
    /// Ground friction slows a sliding body to rest and stops it at zero, without pushing it back the other way.
    /// </summary>
    [TestCase]
    public async Task Friction_stops_the_body_without_reversing_it()
    {
        await Start();
        Player.ApplyCentralImpulse(new Vector3(5, 0, 0));

        await Tick(Idle, 30);

        AssertThat(Velocity.X).IsEqual(0f);
    }

    /// <summary>
    /// The air applies no friction, so a body moving sideways in the air keeps its speed. The world settles for no
    /// ticks, so the player is still in the air when the test starts.
    /// </summary>
    [TestCase]
    public async Task There_is_no_friction_in_the_air()
    {
        await Start(body: NoDrag, playerX: 5, playerY: 15, settleTicks: 0);
        Player.ApplyCentralImpulse(new Vector3(5, 0, 0));

        await Tick(Idle, 10);

        AssertThat(Player.OnGround).IsFalse();
        AssertThat(Velocity.X).IsEqualApprox(5f, 0.001f);
    }

    /// <summary>
    /// The jump impulse sets the upward speed to the jump speed. The engine's step in the same tick then applies one
    /// tick of gravity, so the speed measured after the tick is the jump speed less that. The player's mass is 3, which
    /// must not change the speed.
    /// </summary>
    [TestCase]
    public async Task Jumping_gives_an_upward_impulse()
    {
        await Start(new() { PlayerMass = 3 });

        await Tick(Jump);

        AssertThat(Velocity.Y).IsEqualApprox(Features.Current.PlayerJumpSpeed - Gravity * Dt, 0.001f);
    }

    /// <summary>
    /// Thrust that equals weight cancels gravity while it lasts. The thrust lasts the thrust time, which can end
    /// partway through the last of the <see cref="ThrustTicks"/> ticks that the test runs. Gravity acts alone for the
    /// rest of that tick, so the expected loss includes it.
    /// </summary>
    [TestCase]
    public async Task Thrust_equal_to_weight_holds_the_rise_at_constant_speed()
    {
        await Start(FullThrust, NoDrag);

        await Tick(Jump);
        float speedAfterImpulse = Velocity.Y;
        await Tick(Jump, ThrustTicks);

        float lostAfterThrust = Gravity * (ThrustTicks * Dt - Features.Current.PlayerJumpThrustTime);
        AssertThat(Velocity.Y).IsEqualApprox(speedAfterImpulse - lostAfterThrust, 0.001f);
    }

    /// <summary>
    /// Thrust below weight still slows the rise, but by less than gravity alone would over the same ticks.
    /// </summary>
    [TestCase]
    public async Task Thrust_below_weight_slows_the_rise_less_than_gravity_alone()
    {
        await Start();
        float lostToGravityAlone = Gravity * ThrustTicks * Dt;

        await Tick(Jump, ThrustTicks);

        AssertThat(Velocity.Y).IsBetween(Features.Current.PlayerJumpSpeed - lostToGravityAlone, Features.Current.PlayerJumpSpeed);
    }

    /// <summary>
    /// Without <see cref="Features.PlayerJumpStopOnRelease"/>, a tap without drag rises as high as the impulse alone,
    /// which is the speed squared over twice gravity. The 0.2 tile tolerance allows for the physics ticks.
    /// </summary>
    [TestCase]
    public async Task A_tap_without_drag_jumps_about_as_high_as_the_impulse_alone()
    {
        await Start(new() { PlayerJumpStopOnRelease = false }, NoDrag);
        float impulseOnly = Features.Current.PlayerJumpSpeed * Features.Current.PlayerJumpSpeed / (2 * Gravity);

        float apex = await ApexOfJump(ticksHeld: 1);

        AssertThat(apex).IsBetween(impulseOnly - 0.2f, impulseOnly + 0.2f);
    }

    /// <summary>
    /// Holding jump adds the rise made under thrust to the height of a tap. The test jumps twice from a fresh world,
    /// once tapping and once holding for 600 ticks, so that the thrust is the only difference between the two. Thrust
    /// starts the tick after the impulse, by when gravity has acted once. It holds the speed of jump speed less one
    /// tick of gravity for the thrust time, which gives risenUnderThrust. A tap gets no thrust. Letting go doesn't stop
    /// the rise in this test, because the tap must rise as high as the impulse alone.
    /// </summary>
    [TestCase]
    public async Task Holding_jump_adds_the_distance_risen_under_thrust()
    {
        Features features = FullThrust with { PlayerJumpStopOnRelease = false };
        await Start(features, NoDrag);
        float tap = await ApexOfJump(ticksHeld: 1);

        float risenUnderThrust = Features.Current.PlayerJumpThrustTime * (Features.Current.PlayerJumpSpeed - Gravity * Dt);

        await Start(features, NoDrag);
        float held = await ApexOfJump(ticksHeld: 600);

        AssertThat(held - tap).IsEqualApprox(risenUnderThrust, 0.01f);
    }


    /// <summary>
    /// A tap, which is the shortest jump, rises more than one tile and less than two. These tests check design goals for
    /// the default tuning: a jump reaches a ledge that many tiles up, but not one a tile higher.
    /// </summary>
    [TestCase]
    public async Task The_shortest_jump_clears_1_tile_but_not_2()
    {
        await Start();

        float apex = await ApexOfJump(ticksHeld: 1);

        AssertThat(apex).IsBetween(1f, 2f);
    }

    /// <summary>
    /// Holding jump for 600 ticks gives the tallest jump, which rises more than four tiles and less than five. These
    /// tests check design goals for the default tuning: a jump reaches a ledge that many tiles up, but not one a tile
    /// higher.
    /// </summary>
    [TestCase]
    public async Task The_tallest_jump_clears_4_tiles_but_not_5()
    {
        await Start();

        float apex = await ApexOfJump(ticksHeld: 600);

        AssertThat(apex).IsBetween(4f, 5f);
    }

    /// <summary>
    /// Jump speed and top speed are close, so a jump at full running speed starts near 45 degrees. The loop covers the
    /// take-off tick and then the thrust ticks. Thrust slows the rise less than gravity alone would, so the path stays
    /// close to straight. Measured: 45.7 degrees at take-off, falling to 42.6 when the thrust ends. The test holds
    /// right and jump through the thrust, and checks that each tick's angle stays between 42 and 48 degrees.
    /// </summary>
    [TestCase]
    public async Task A_jump_at_full_running_speed_rises_at_about_45_degrees_while_thrust_lasts()
    {
        await Start();
        await Tick(Right, 120);

        float steepest = float.MinValue;
        float shallowest = float.MaxValue;
        for (int tick = 0; tick <= ThrustTicks; tick++)
        {
            await Tick(new PlayerInput(1, 0, true));
            float angle = Mathf.RadToDeg(MathF.Atan2(Velocity.Y, Velocity.X));
            steepest = MathF.Max(steepest, angle);
            shallowest = MathF.Min(shallowest, angle);
        }

        AssertThat(steepest).IsBetween(42f, 48f);
        AssertThat(shallowest).IsBetween(42f, 48f);
    }

    /// <summary>
    /// Jump stays held through the landing. A jump that repeated on landing would leave the player moving up, so the
    /// test checks that the player stays on the ground.
    /// </summary>
    [TestCase]
    public async Task Holding_jump_after_landing_does_not_jump_again()
    {
        await Start();
        Telemetry.Reset();
        await Tick(Jump, 120);
        AssertThat(Telemetry.Get(Metric.AirTime)).IsNotNull(); // It has landed.

        await Tick(Jump, 10);

        AssertThat(Player.OnGround).IsTrue();
        AssertThat(Velocity.Y).IsEqual(0f);
    }

    [TestCase]
    public async Task Jump_does_nothing_in_the_air()
    {
        await Start(playerX: 5, playerY: 15, settleTicks: 0);
        await Tick(Idle, 2);
        float before = Velocity.Y;

        await Tick(Jump, 2);

        AssertThat(Player.OnGround).IsFalse();
        AssertThat(Velocity.Y).IsLess(before);
    }

    /// <summary>
    /// Slowing the game makes each physics tick cover less game time. A time scale of 0.5 is what the game does at a
    /// gameplay speed of 0.5. Thrust is in game time, so it lasts twice as many ticks. Thrust adds the same speed at
    /// any tick length, but shorter steps integrate the rise more closely, so the half-speed jump goes a little higher:
    /// measured 4.58 tiles against 4.50. The tolerance of 0.1 tiles allows for this.
    /// </summary>
    [TestCase]
    public async Task The_tallest_jump_at_half_speed_rises_as_high_as_at_full_speed()
    {
        await Start();
        float full = await ApexOfJump(ticksHeld: 600);

        Engine.TimeScale = 0.5;
        await Start();
        float half = await ApexOfJump(ticksHeld: 600);

        AssertThat(half).IsEqualApprox(full, 0.1f);
    }

    /// <summary>
    /// Coyote time lets a jump start for <see cref="Features.PlayerCoyoteTicks"/> ticks after the player walks off a
    /// ledge. Coyote time is real time, so it lasts the same number of ticks at any time scale. That is why the test
    /// runs at time scales 1 and 0.5. The ticks are counted from the first tick in the air. A press that comes one tick
    /// later than that must not jump.
    /// </summary>
    [TestCase(false, 1)]
    [TestCase(true, 1)]
    [TestCase(false, 0.5)]
    [TestCase(true, 0.5)]
    public async Task Coyote_time_lasts_exactly_its_ticks(bool oneTickLate, double timeScale)
    {
        Engine.TimeScale = timeScale;
        await Start(room: RoomRun.RoomOf(
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "####.....#",
            "####.....#",
            "##########"));
        for (int i = 0; i < 120 && Player.OnGround; i++)
        {
            await Tick(Right);
        }
        AssertThat(Player.OnGround).IsFalse();

        // The press comes on the airTicks-th tick in the air, so a late press is the first one past coyote time.
        int airTicks = Features.Current.PlayerCoyoteTicks + (oneTickLate ? 1 : 0);
        await Tick(Right, airTicks - 1);
        await Tick(new PlayerInput(1, 0, true));

        AssertThat(Velocity.Y > 0).IsEqual(!oneTickLate);
    }

    /// <summary>
    /// A jump press made before landing is remembered for <see cref="Features.PlayerJumpBufferTicks"/> ticks, counted
    /// from the tap, so the jump fires on landing. The first loop measures the fall in ticks. The test then presses
    /// jump so that the landing comes on the <c>bufferTicks</c>-th tick, counting the press's own tick as the first, as
    /// the buffer counts. With <paramref name="oneTickEarly"/>, the landing comes one tick past the buffer, so that
    /// press must not jump.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Jump_buffer_lasts_exactly_its_ticks(bool oneTickEarly)
    {
        await Start(playerX: 5, playerY: 5, settleTicks: 0);
        int fallTicks = 0;
        for (; fallTicks < 120 && !Player.OnGround; fallTicks++)
        {
            await Tick(Idle);
        }

        await Start(playerX: 5, playerY: 5, settleTicks: 0);
        int bufferTicks = Features.Current.PlayerJumpBufferTicks + (oneTickEarly ? 1 : 0);
        await Tick(Idle, fallTicks - bufferTicks);
        await Tick(Jump);
        await Tick(Idle, bufferTicks + 1);

        AssertThat(Velocity.Y > 0).IsEqual(!oneTickEarly);
    }

    /// <summary>
    /// The player falls fast down a shaft while pushing into its wall, and must reach the floor. The fall passes 20
    /// tiles per second. The engine's continuous collision detection starts above about 18 tiles per second, and it
    /// used to stop the player in the air. The player starts 34 tiles up, beside the wall, and holds toward it all the
    /// way down, so the wall contact must hold at that speed.
    /// </summary>
    [TestCase]
    public async Task Falling_fast_while_driving_into_a_wall_reaches_the_floor()
    {
        string[] rows =
        [
            new string('#', 20),
            .. Enumerable.Range(0, 38).Select(row => row == 3
                ? "#..........P#......#"
                : "#...........#......#"),
            new string('#', 20),
        ];
        await Start(room: Room.FromText("Wall", string.Join('\n', rows)), settleTicks: 0);

        float fastest = 0;
        for (int i = 0; i < 150; i++)
        {
            await Tick(Right);
            fastest = MathF.Max(fastest, -Velocity.Y);
        }

        AssertThat(fastest).IsGreater(20f);
        AssertThat(Player.Contacts.HasFlag(Contacts.Right)).IsTrue();
        AssertThat(Player.OnGround).IsTrue();
    }

    /// <summary>
    /// The shaft is one tile wide, and the body is 0.8 tiles wide. An off-center jump is corrected into the shaft when
    /// the clip at its mouth is within the upward correction of 0.25 tiles, and not when it is larger. An offset of
    /// 0.25 clips the mouth by 0.15 tiles, and an offset of 0.5 clips it by 0.4. The feet start 1 tile up, and the
    /// mouth is 4 tiles up, so feet above 4 tiles mean the body entered the shaft.
    /// </summary>
    [TestCase(0.25f, true)]
    [TestCase(0.5f, false)]
    public async Task Jumping_into_a_shaft_off_center_corrects_a_small_clip(float offCenter, bool entersShaft)
    {
        await Start(room: RoomRun.RoomOf(
            "#########",
            "####.####",
            "####.####",
            "####.####",
            "####.####",
            "####.####",
            "#.......#",
            "#.......#",
            "#...P...#",
            "#########"));
        Player.MoveTo(Player.Position + new Vector3(offCenter, 0, 0));
        await Tick(Idle, 10);

        float highestFeet = 0;
        for (int i = 0; i < 60; i++)
        {
            await Tick(Jump);
            highestFeet = MathF.Max(highestFeet, Player.Position.Y - Player.HalfSize.Y);
        }

        AssertThat(highestFeet > 4).IsEqual(entersShaft);
    }

    /// <summary>
    /// The player runs into a wall, slides down it into the tunnel under the wall, and stands flush with the corner of
    /// the tunnel's mouth. <paramref name="tunnelHeight"/> sets the height of that tunnel. The jump must carry the
    /// player past the corner and rise as high as from open ground, without bumping the corner. The feet start 1 tile
    /// up and the highest jump rises 4.5 tiles, so the threshold is 5.4. The player's right side must never be knocked
    /// more than a pixel left of the wall's face. The 2-tile tunnel is tested because there the head is within a tick's
    /// rise of the corner when the jump starts.
    /// </summary>
    [TestCase(3)]
    [TestCase(2)]
    public async Task Jumping_flush_with_a_corner_rises_past_it(int tunnelHeight)
    {
        await Start(room: RoomRun.RoomOf(
        [
            "..P#..",
            .. Enumerable.Repeat("...#..", 3 - tunnelHeight + 1),
            "...###",
            .. Enumerable.Repeat("......", tunnelHeight),
            "######",
        ]), settleTicks: 0);
        for (int i = 0; i < 120 && !Player.Contacts.HasFlag(Contacts.Right); i++)
        {
            await Tick(Right);
        }
        for (int i = 0; i < 120 && !Player.OnGround; i++)
        {
            await Tick(Idle);
        }
        await Tick(Idle, 10);
        AssertThat(Player.Position.X + Player.HalfSize.X).IsEqualApprox(3, 0.01f);

        float highestFeet = 0;
        float leftmostSide = 3;
        for (int i = 0; i < 60; i++)
        {
            await Tick(Jump);
            highestFeet = MathF.Max(highestFeet, Player.Position.Y - Player.HalfSize.Y);
            leftmostSide = MathF.Min(leftmostSide, Player.Position.X + Player.HalfSize.X);
        }

        AssertThat(highestFeet).IsGreater(5.4f);
        AssertThat(leftmostSide).IsGreaterEqual(3 - 1f / Constants.TilePixels);
    }

    /// <summary>
    /// A jump leaning toward the opening, which is to the left, is corrected however far it leans. A lean away from it,
    /// to the right, is corrected only within the upward correction angle. Within the limit, the body enters the
    /// opening. Beyond it, the body is not corrected and does not enter. The player jumps from a 2-tile-high tunnel,
    /// with its head clipping the right corner (x = 7) of the ceiling's opening. The ceiling's underside is 3 tiles up,
    /// and the feet start 1 tile up. The head is within the jump's first step of the ceiling, so it is nudged on the
    /// jump's own tick. Leaning left, the clip of 0.2 is more than the first step drifts left, so drift alone doesn't
    /// clear it. Leaning right by 18 degrees, near the angle of 20, the step drifts back toward the corner by 0.07
    /// tiles, so the nudge must be that much larger. The test doesn't use the angle itself, because the lean that
    /// counts is the predicted velocity's, which gravity and drag change a little from the velocity set.
    /// </summary>
    [TestCase(-40f, 0.2f, true)]
    [TestCase(10f, 0.1f, true)]
    [TestCase(18f, 0.1f, true)]
    [TestCase(40f, 0.1f, false)]
    public async Task Jumping_at_an_angle_corrects_toward_the_lean_or_against_it_within_the_angle(
        float leanDegrees, float clip, bool entersOpening)
    {
        // The most, in degrees, that the nudge may work against the velocity. This is
        // PlayerUpwardCornerCorrectionAngle.
        const float maxAngle = 20;
        await Start(new() { PlayerUpwardCornerCorrection = 0.25f, PlayerUpwardCornerCorrectionAngle = maxAngle },
            room: RoomRun.RoomOf(
                "#.........#",
                "#.........#",
                "####...####",
                "#.........#",
                "#.....P...#",
                "###########"));
        Player.MoveTo(new Vector3(7 - Player.HalfSize.X + clip, Player.Position.Y, 0));
        await Tick(Idle, 10);

        float speedX = Features.Current.PlayerJumpSpeed * MathF.Tan(Mathf.DegToRad(leanDegrees));
        Player.LinearVelocity = new Vector3(speedX, 0, 0);
        float highestFeet = 0;
        float predictedAngle = 0;
        for (int i = 0; i < 60; i++)
        {
            await Tick(Jump);
            highestFeet = MathF.Max(highestFeet, Player.Position.Y - Player.HalfSize.Y);
            if (i == 0)
            {
                Vector3 v = Telemetry.Get(Metric.PredictedVelocity, Vector2.Zero).ToVector3(0);
                predictedAngle = Mathf.RadToDeg(MathF.Atan2(v.X, v.Y));
            }
        }

        // The predicted-angle checks verify the setup, not the code: entering needs the predicted velocity to lean
        // right by no more than the angle, and not entering needs it to lean right by more. The height checks test the
        // code.
        if (entersOpening)
        {
            AssertThat(predictedAngle).IsLessEqual(maxAngle);
            AssertThat(highestFeet).IsGreater(3);
        }
        else
        {
            AssertThat(predictedAngle).IsGreater(maxAngle);
            AssertThat(highestFeet).IsLessEqual(3);
        }
    }

    /// <summary>
    /// The player runs across a comb of one-tile gaps. Forward correction lets a fast enough run cross the gaps. The
    /// teeth are 2 tiles up, the gaps' bottoms 1 tile up, and the comb ends at x = 33. Each offset moves the starting
    /// place by about a fifth of a tick's run at full speed, so the cases try different phases of the ticks. Over each
    /// gap the player is unsupported for 0.2 tiles of its run and falls a little, so its feet would catch on the far
    /// tile's corner. At a top speed of 2 tiles per second it falls longer and leans down about 50 degrees by the time
    /// it meets the corner, more than the correction's angle, so it falls into the first gap. The run must cross all 10
    /// gaps at full speed (12) and half speed (6). The feet count as crossed when they stay above 1.5 tiles, between
    /// the gap bottoms and the teeth, and the run stops at x = 35, past the comb.
    /// </summary>
    [TestCase(12f, 0f, true)]
    [TestCase(12f, 0.04f, true)]
    [TestCase(12f, 0.08f, true)]
    [TestCase(12f, 0.12f, true)]
    [TestCase(12f, 0.16f, true)]
    [TestCase(6f, 0f, true)]
    [TestCase(6f, 0.04f, true)]
    [TestCase(6f, 0.08f, true)]
    [TestCase(6f, 0.12f, true)]
    [TestCase(6f, 0.16f, true)]
    [TestCase(2f, 0f, false)]
    public async Task Running_over_a_comb_crosses_its_gaps_above_a_speed(float topSpeed, float offset, bool crosses)
    {
        await Start(
            new()
            {
                PlayerTopSpeed = topSpeed,
                PlayerForwardCornerCorrection = 0.25f,
                PlayerForwardCornerCorrectionAngle = 30,
            },
            room: RoomRun.RoomOf(
                "#" + new string('.', 38) + "#",
                "#P" + new string('.', 37) + "#",
                "#" + new string('#', 12) + string.Concat(Enumerable.Repeat(".#", 10)) + new string('#', 7),
                new string('#', 40)));
        Player.MoveTo(Player.Position + new Vector3(offset, 0, 0));
        await Tick(Idle, 5);

        float lowestFeet = float.PositiveInfinity;
        for (int i = 0; i < 1200 && Player.Position.X < 35; i++)
        {
            await Tick(Right);
            lowestFeet = MathF.Min(lowestFeet, Player.Position.Y - Player.HalfSize.Y);
        }

        AssertThat(lowestFeet > 1.5f).IsEqual(crosses);
    }

    /// <summary>
    /// The player jumps onto a step 1 tile high while carrying a block. The step's top is 2 tiles up, and the feet
    /// start 1 tile up. With the longer, weaker thrust and a block of mass 1, a jump rises only about 0.82 tiles, so it
    /// falls a little short of the step's top, and forward correction must lift the player the rest of the way. Jumping
    /// 2.8 tiles before the step, the feet meet its face near the top of the rise, about 0.18 tiles short of its top.
    /// The step's face is at x = 12. <paramref name="jumpPosition"/> sets the distance from the player's right side to
    /// the step at which the jump starts.
    /// </summary>
    [TestCase(2.4f)] // Almost as close as possible for a valid test (at 2.2 or closer, it reaches the step too low)
    [TestCase(2.8f)] // First contact with step is almost at apex of jump
    [TestCase(3f)] // Nudge will be against velocity, which is downward at first contact with step
    public async Task Jumping_onto_a_step_carrying_a_block_corrects_a_short_rise(float jumpPosition)
    {
        await Start(
            new()
            {
                PlayerJumpThrustTime = 0.6f,
                PlayerJumpThrustFrac = 0.518f,
                BlockMass = 1,
                PlayerForwardCornerCorrection = 0.25f,
                PlayerForwardCornerCorrectionAngle = 30,
            },
            room: RoomRun.RoomOf(
                "#..................#",
                "#.B................#",
                "#..................#",
                "#.P.........########",
                "####################"),
            settleTicks: 40);
        Entity block = _world!.Entities.Values.Single(entity => entity != Player && entity.Visible);
        AssertThat(block.Support).IsEqual(Player);

        for (int i = 0; i < 300 && 12 - (Player.Position.X + Player.HalfSize.X) > jumpPosition; i++)
        {
            await Tick(Right);
        }
        // The feet as of the step in which the player reaches the face, where it is stopped or corrected. Not the feet
        // after it, since a stopped player goes on rising against the face, and the contact shows only then.
        float? reachingFeet = null;
        for (int i = 0; i < 90; i++)
        {
            float feet = Player.Position.Y - Player.HalfSize.Y;
            await Tick(new PlayerInput(1, 0, true));
            if (reachingFeet is null
                && (Player.Contacts.HasFlag(Contacts.Right)
                    || Player.Position.X + Player.HalfSize.X >= 12 - Entity.ContactTolerance))
            {
                reachingFeet = feet;
            }
        }

        // A test-validity check of the setup: at first contact, the feet must be within the forward correction's reach
        // below the top.
        AssertThat(reachingFeet ?? 0).IsBetween(2 - Features.Current.PlayerForwardCornerCorrection, 2);

        AssertThat(Player.Position.Y - Player.HalfSize.Y).IsEqualApprox(2, 0.01f);
        AssertThat(Player.OnGround).IsTrue();
        AssertThat(block.Support).IsEqual(Player);
    }

    /// <summary>
    /// The player stands against a one-tile step whose face is at x = 5, pushing into it, with a block on top of the
    /// player. It jumps onto the step while still pushing. Its velocity into the step is zero as of the engine's last
    /// step, so only what this tick's drive adds shows that it would meet the step. Its run into the step in a tick is
    /// less than the contact tolerance. The forward correction angle is zero, so a nudge may not point back against the
    /// velocity. The player is nudged while still rising, which is why this works even at an angle of 0: nudged only at
    /// the top of the rise, it would be falling by then. The step is 1 tile wide, so the player lets go on landing on
    /// it. The block must stay on the player.
    /// </summary>
    [TestCase]
    public async Task Jumping_onto_a_step_carrying_a_block_from_against_it_corrects_a_short_rise()
    {
        await Start(
            new()
            {
                PlayerJumpThrustTime = 0.6f,
                PlayerJumpThrustFrac = 0.518f,
                BlockMass = 1,
                PlayerForwardCornerCorrection = 0.25f,
                PlayerForwardCornerCorrectionAngle = 0,
            },
            room: RoomRun.RoomOf(
                "#.........#",
                "#....B....#",
                "#.........#",
                "#...#P....#",
                "###########"),
            settleTicks: 40);
        Entity block = _world!.Entities.Values.Single(entity => entity != Player && entity.Visible);
        AssertThat(block.Support).IsEqual(Player);

        PlayerInput left = new(-1, 0, false);
        await Tick(left, 30);
        AssertThat(Player.Position.X - Player.HalfSize.X).IsEqualApprox(5, 0.01f);
        for (int i = 0; i < 90 && !(Player.OnGround && Player.Position.Y - Player.HalfSize.Y > 1.5f); i++)
        {
            await Tick(left with { JumpHeld = true });
        }
        await Tick(Idle, 20);

        AssertThat(Player.Position.Y - Player.HalfSize.Y).IsEqualApprox(2, 0.01f);
        AssertThat(Player.OnGround).IsTrue();
        AssertThat(block.Support).IsEqual(Player);
    }

    /// <summary>
    /// Thrust lasts 10 seconds, but the ceiling is only 1.4 tiles above the player's head. Hitting the ceiling must end
    /// the thrust, which would otherwise hold the player there for 10 seconds, so the player falls back and lands.
    /// </summary>
    [TestCase]
    public async Task Thrust_ends_when_the_body_hits_a_ceiling()
    {
        await Start(FullThrust with { PlayerJumpThrustTime = 10 }, NoDrag, height: 5);

        await Tick(Jump, 60);

        AssertThat(Player.OnGround).IsTrue();
    }

    /// <summary>
    /// With <see cref="Features.PlayerJumpStopOnRelease"/>, letting go of jump cancels the player's upward velocity. The
    /// cases let go on the tick after the jump, during the thrust, after it, and at half speed. One case also pushes the
    /// player up on the tick before the release, and the release cancels that push too. The step on the release tick
    /// still applies gravity, and drag on the velocity from before the release, since drag reads the velocity from
    /// before the tick's impulses. A mass of 3 checks that the release's impulse is for the player's mass. The tick
    /// after the release checks that the release isn't applied twice. There is no minimum height, so the release stops
    /// the rise at once.
    /// </summary>
    [TestCase(2, 0f, 1f)]
    [TestCase(8, 0f, 1f)]
    [TestCase(20, 0f, 1f)]
    [TestCase(16, 0f, 0.5f)]
    [TestCase(8, 6f, 1f)]
    public async Task Letting_go_of_jump_stops_the_rise(int releaseTick, float push, float timeScale)
    {
        Engine.TimeScale = timeScale;
        await Start(new() { PlayerMass = 3, PlayerJumpStopOnRelease = true, PlayerJumpMinHeight = 0 });
        float gameDt = Dt * timeScale;
        float dragPerTick = Player.Tuning.Drag * gameDt / Player.Mass;

        await Tick(Jump, releaseTick - 2);
        Player.ApplyCentralImpulse(new Vector3(0, push * Player.Mass, 0));
        await Tick(Jump);
        float before = Velocity.Y;
        AssertThat(before).IsGreater(0f);
        await Tick(Idle);

        float released = -Gravity * gameDt - dragPerTick * before;
        AssertThat(Velocity.Y).IsEqualApprox(released, 0.001f);

        await Tick(Idle);

        AssertThat(Velocity.Y).IsEqualApprox(released - Gravity * gameDt - dragPerTick * released, 0.001f);
    }

    /// <summary>
    /// The player taps jump, lets go on the next tick, which stops the rise about 0.2 tiles up, and then presses jump
    /// again before it lands. There is no jump in the air, so the player must not rise again. The engine still reports
    /// floor contact on the tick after a jump, which refreshes coyote time, so this checks that the contact doesn't
    /// allow a second jump.
    /// </summary>
    [TestCase]
    public async Task Pressing_jump_again_just_after_a_stopped_jump_doesnt_jump_in_the_air()
    {
        await Start(new() { PlayerJumpStopOnRelease = true, PlayerJumpMinHeight = 0 });

        await Tick(Jump);
        await Tick(Idle);
        AssertThat(Player.OnGround).IsFalse();
        float fastestRise = float.MinValue;
        for (int i = 0; i < Features.Current.PlayerCoyoteTicks + 2 && !Player.OnGround; i++)
        {
            await Tick(Jump);
            fastestRise = MathF.Max(fastestRise, Velocity.Y);
        }

        AssertThat(fastestRise).IsLessEqual(0f);
    }

    /// <summary>
    /// With <see cref="Features.PlayerJumpStopOnRelease"/>, a tap rises the minimum height, and then stops. The stop
    /// comes on the first tick on which the jump has risen that far, so it can overshoot by up to one tick's rise,
    /// about 0.17 tiles at 1 tile. Pressing jump again before the minimum doesn't restart the thrust, so it rises no
    /// higher.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A_tap_rises_the_minimum_height(bool pressAgain)
    {
        await Start(new() { PlayerJumpStopOnRelease = true, PlayerJumpMinHeight = 1 });

        Telemetry.Reset();
        await Tick(Jump);
        await Tick(Idle);
        // Two seconds, enough for the jump to land, which is when the rise is reported.
        await Tick(pressAgain ? Jump : Idle, 120);

        AssertThat(Telemetry.Get<float>(Metric.AirRise)).IsBetween(1f, 1.2f);
    }

    /// <summary>
    /// The player stands on a platform that moves up or down a column, jumps, and lets go 5 ticks later. Letting go
    /// stops the player, whatever the platform was doing: the player doesn't keep the platform's velocity. The step on
    /// the release tick still applies gravity, and drag on the velocity from before the release.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Letting_go_of_a_jump_from_a_moving_platform_stops_the_player(bool platformRises)
    {
        string[] rows =
        [
            "#############",
            .. Enumerable.Repeat("#...........#", 14),
            "#############",
        ];
        // The platform moves between heights of 2 and 12 tiles, starting at the end that it moves away from. A
        // platform's cells count up from the bottom of the map, and the text's rows count down from the top. The player
        // stands on the platform.
        int startHeight = platformRises ? 2 : 12;
        rows[rows.Length - 2 - startHeight] = "#.....P.....#";
        var platform = new EntityConfig.Platform
        {
            Placement = new()
            {
                Id = "platform",
                MapOrigin = new Vector2I(5, startHeight),
                MapSize = new Vector2I(3, 1),
                MapColor = Colors.Green,
            },
            RangeA = new Vector2I(6, startHeight),
            RangeB = new Vector2I(6, platformRises ? 12 : 2),
        };
        Room text = RoomRun.RoomOf(rows);
        await Start(
            new() { PlayerJumpStopOnRelease = true, PlayerJumpMinHeight = 0 },
            room: new Room("Test", default, TileGrid.FromText(rows), [.. text.EntityConfigs, platform]));
        Entity platformEntity = _world!.EntitiesOf(EntityKind.Platform).Single();
        AssertThat(Player.Support).IsSame(platformEntity);
        AssertThat(MathF.Abs(platformEntity.LinearVelocity.Y)).IsGreater(1f);
        float dragPerTick = Player.Tuning.Drag * Dt / Player.Mass;

        await Tick(Jump, 5);
        float before = Velocity.Y;
        await Tick(Idle);

        AssertThat(Velocity.Y).IsEqualApprox(-Gravity * Dt - dragPerTick * before, 0.001f);
    }

    /// <summary>
    /// A block hangs in the air, with no gravity, 2.2 tiles above the player's head, and the player jumps into it. The
    /// bump slows the player from about 11 to 3.5 tiles per second, and the block, now on the player's head, takes the
    /// momentum that the player lost. Letting go just after the bump must stop the rise, not throw the player down. The
    /// block took that momentum from the jump, so the jump has only the player's velocity left to remove. Letting go
    /// also doesn't pull the block down, so the impulse that stops the player is for the player's mass alone.
    /// </summary>
    [TestCase]
    public async Task Letting_go_of_jump_after_bumping_a_block_doesnt_throw_the_player_down()
    {
        await Start(new() { PlayerJumpStopOnRelease = true, PlayerJumpMinHeight = 0 }, settleTicks: 0, room: RoomRun.RoomOf(
            "#####",
            "#...#",
            "#...#",
            "#...#",
            "#..B#",
            "#...#",
            "#...#",
            "#...#",
            "#..P#",
            "#####"));
        Entity block = _world!.EntitiesOf(EntityKind.Block).Single();
        block.GravityScale = 0;
        block.LinearVelocity = Vector3.Zero;
        await Tick(Idle, 30);

        float lastVelocity = Velocity.Y;
        bool bumped = false;
        for (int i = 0; i < 60 && !bumped; i++)
        {
            await Tick(Jump);
            bumped = Velocity.Y < lastVelocity - 2;
            lastVelocity = Velocity.Y;
        }
        AssertThat(bumped).IsTrue();
        AssertThat(Velocity.Y).IsGreater(0f);
        await Tick(Idle);

        AssertThat(Velocity.Y).IsGreaterEqual(-Gravity * Dt - 0.1f);
    }

    /// <summary>
    /// The ceiling is 1.4 tiles above the player's head, so it stops a held jump while the jump's own velocity is still
    /// upward. The jump ends when the player stops rising, so letting go afterwards must not push the player down.
    /// </summary>
    [TestCase]
    public async Task Letting_go_of_jump_after_hitting_a_ceiling_doesnt_push_the_player_down()
    {
        await Start(new() { PlayerJumpStopOnRelease = true }, NoDrag, height: 5);

        // A second is far longer than the rise to the ceiling takes.
        for (int i = 0; i < 60 && !Player.Contacts.HasFlag(Contacts.Ceiling); i++)
        {
            await Tick(Jump);
        }
        AssertThat(Player.Contacts.HasFlag(Contacts.Ceiling)).IsTrue();
        float before = Velocity.Y;
        await Tick(Idle);

        AssertThat(Velocity.Y).IsEqualApprox(before - Gravity * Dt, 0.001f);
    }
}
