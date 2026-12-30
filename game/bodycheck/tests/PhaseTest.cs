using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Entities;
using BodyCheck.Modes;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests the phase: aiming at a body, moving the player past it and throwing the body back the other way, and the pause
/// and slowdown of the game while aiming. A phase is aimed while the phase button is held and made when it is released.
/// Tests run the game unpaused unless they pause it as the game does.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PhaseTest
{
    // The aiming inputs hold the phase button, AimNowhere with no direction. Down presses down without holding it.
    private static readonly PlayerInput AimRight = new(1, 0, false, PhaseHeld: true);
    private static readonly PlayerInput AimDown = new(0, -1, false, PhaseHeld: true);
    private static readonly PlayerInput AimNowhere = new(0, 0, false, PhaseHeld: true);
    private static readonly PlayerInput Down = new(0, -1, false);

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private RoomRun? _run;
    private GameModeManager? _manager;

    /// <summary>Resets the global state that the tests change: the time scale, the pause and the features.</summary>
    [AfterTest]
    public void TearDown()
    {
        _manager?.Free();
        _manager = null;
        Engine.TimeScale = 1;
        Tree.Paused = false;
        _run?.Free();
        _run = null;
        Features.Reset();
    }

    /// <summary>
    /// Starts a room from rows and returns its player and its only robot. The controllers are off for 30 ticks while
    /// the bodies settle onto the floor, so that the robots don't patrol and stay where they started.
    /// </summary>
    private async Task<(Entity Player, Entity Robot)> Start(params string[] rows)
    {
        _run = new RoomRun(RoomRun.RoomOf(rows), controllersEnabled: false);
        await _run.Tick(RoomRun.Idle, 30);
        _run.Node.ControllersEnabled = true;
        return (_run.Player, _run.Node.EntitiesOf(BodyKind.Robot).Single());
    }

    /// <summary>
    /// Checks the bodies after a phase. The robot ends up at the edge of the player's reach, their center of mass is
    /// unchanged, and the player leaves at the phase speed while the robot leaves the other way. The player and
    /// the robot have the same mass, so the center of mass is the midpoint of their positions. The teleport and
    /// impulses take effect in the engine's step after the release, not on the release itself, so the checks come after
    /// the release's tick, once that step has run.
    /// </summary>
    [TestCase]
    public async Task PhaseKeepsTheCenterOfMassAndThrowsTheTargetBack()
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#..PR..............#",
            "####################");
        float center = (player.Position.X + robot.Position.X) / 2;

        await _run!.Tick(AimRight);
        await _run.Tick(RoomRun.Right);
        float separation = player.HalfSize.Length() + Features.Current.PlayerPhaseReach + robot.HalfSize.X;
        AssertFloat(player.Position.X).IsEqualApprox(center + separation / 2, 0.5f);
        AssertFloat(robot.Position.X).IsEqualApprox(center - separation / 2, 0.5f);
        AssertFloat(player.LinearVelocity.X).IsEqualApprox(Features.Current.PlayerPhaseSpeed, 0.5f);
        AssertFloat(player.LinearVelocity.Y).IsEqualApprox(0, 0.5f);
        AssertFloat(robot.LinearVelocity.X).IsLess(-1);

        // Driving right cannot slow the player, since the phase speed is above top speed.
        await _run.Tick(RoomRun.Right, 5);
        AssertFloat(player.LinearVelocity.X).IsGreater(Features.Current.PlayerPhaseSpeed - 1);
    }

    /// <summary>
    /// Aiming down swaps the player with a robot on the floor below it. The player ends on the floor, since there is no
    /// room below the robot, and the robot rises above it.
    /// </summary>
    [TestCase]
    public async Task PhaseDownThroughARobotOnTheFloorSwapsThem()
    {
        var (player, robot) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P....#",
            "#...R....#",
            "##########");
        float floor = player.Bottom();

        await _run!.Tick(AimDown);
        await _run.Tick(Down, 10);
        AssertFloat(player.Bottom()).IsEqualApprox(floor, 0.5f);
        AssertFloat(robot.Bottom()).IsGreater(player.Top());
        AssertFloat(robot.LinearVelocity.Y).IsGreater(1);
    }

    /// <summary>
    /// The robot is against a wall, which limits where the bodies can move. The phase must still succeed, so the robot
    /// ends on the player's left. Where they land in the two-tile pocket depends on how the robot was moving, so the
    /// test checks only that they swapped.
    /// </summary>
    [TestCase]
    public async Task PhaseWithTargetNextToAWallSucceeds()
    {
        var (player, robot) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#PR#.....#",
            "##########");
        await _run!.Tick(AimRight);
        await _run.Tick(RoomRun.Right);
        AssertThat(robot.Position.X).IsLess(player.Position.X);
    }

    /// <summary>
    /// The robot starts out of reach. The player runs at it while holding phase, and the aim begins once it is in
    /// reach. From the second step after the grab, the two move together at the velocity of their center of mass. On
    /// the first step the player's friction still comes from its weight, and the next grab takes back the drift that
    /// leaves, so the test ticks twice before it checks.
    /// </summary>
    [TestCase]
    public async Task HoldingPhaseGrabsATargetThatComesInReach()
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#.P.......R........#",
            "####################");
        PlayerController controller = _run!.Node.PlayerController;

        for (int i = 0; i < 120 && controller.Phase is null; i++)
        {
            await _run.Tick(AimRight);
        }
        AssertObject(controller.Phase?.Target).IsSame(robot);

        await _run.Tick(AimRight, 2);
        AssertFloat(player.LinearVelocity.X).IsGreater(1);
        AssertFloat(player.LinearVelocity.X - robot.LinearVelocity.X).IsEqualApprox(0, 0.5f);
    }

    /// <summary>
    /// Two robots are stacked ahead of the player. The aim must pick the lower one, which is on the player's row. The
    /// top robot is moved 0.1 tiles left. It trails the bottom one and falls further behind as they patrol, so its
    /// corner reaches the player's head early. Reach is a sphere around the player's center, which the bottom robot
    /// enters first, so the test checks that the bottom robot is chosen anyway.
    /// </summary>
    [TestCase]
    public async Task RunningAtStackedRobotsGrabsTheBottomOne()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#......R...#",
            "#..........#",
            "#.P....R...#",
            "############"));
        Entity top = _run.Node.EntitiesOf(BodyKind.Robot).MaxBy(robot => robot.Position.Y)!;
        Entity bottom = _run.Node.EntitiesOf(BodyKind.Robot).MinBy(robot => robot.Position.Y)!;
        top.Position += new Vector3(-0.1f, 0, 0);
        PlayerController controller = _run.Node.PlayerController;
        await _run.Tick(RoomRun.Idle, 30);

        for (int i = 0; i < 120 && controller.Phase is null; i++)
        {
            await _run.Tick(AimRight);
        }
        AssertObject(controller.Phase?.Target).IsSame(bottom);
    }

    /// <summary>
    /// A block can be phased like a robot. The player throws through it to the right and ends up right of it. The case
    /// is tested because a block is shorter than the player, so the two can't both stand on the floor with their
    /// centers level.
    /// </summary>
    [TestCase]
    public async Task PhaseThroughABlockOnTheFloor()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#..........#",
            "#..PB......#",
            "############"));
        Entity player = _run.Player;
        Entity block = _run.Node.EntitiesOf(BodyKind.Block).Single();
        await _run.Tick(RoomRun.Idle, 30);

        await _run.Tick(AimRight);
        await _run.Tick(RoomRun.Right);
        AssertFloat(player.Position.X).IsGreater(block.Position.X);
    }

    /// <summary>
    /// A throw leaves the target at the edge of reach, whatever the direction, so mashing phase on every other tick
    /// can't grab it again.
    /// </summary>
    [TestCase(1, 0)]
    [TestCase(1, 1)]
    public async Task MashingPhaseInTheOpenThrowsTheTargetOnce(int x, int y)
    {
        await Start(
            "############################",
            "#..........................#",
            "#..........................#",
            "#..........................#",
            "#............PR............#",
            "############################");
        var cues = new List<EntityCue>();
        _run!.Player.CueRaised += cues.Add;

        for (int i = 0; i < 10; i++)
        {
            await _run.Tick(new PlayerInput(x, y, false, PhaseHeld: true));
            await _run.Tick(new PlayerInput(x, y, false));
        }
        AssertThat(cues.Count(cue => cue == EntityCue.PhaseThrown)).IsEqual(1);
    }

    /// <summary>
    /// The robot is two tiles away, past a one-tile bump. Reach extends just under 1 tile past the player's side, which
    /// does not reach the robot beyond the bump, so aiming at it must not start a phase.
    /// </summary>
    [TestCase]
    public async Task ARobotPastABumpIsOutOfReach()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#..........#",
            "#..P#R.....#",
            "############"), controllersEnabled: false);
        await _run.Tick(RoomRun.Idle, 30);
        _run.Node.ControllersEnabled = true;

        await _run.Tick(AimRight, 5);
        AssertObject(_run.Node.PlayerController.Phase).IsNull();
    }

    /// <summary>The player starts in the air beside a hovering platform and aims at once.</summary>
    [TestCase]
    public async Task WhileAimingThePlayerDoesntFallAwayFromAHoveringPlatform()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#P.H.......#",
            "#..........#",
            "#..........#",
            "#..........#",
            "############"));
        Entity player = _run.Player;
        Entity platform = _run.Node.EntitiesOf(BodyKind.Platform).Single();

        await _run.Tick(AimNowhere);
        float height = player.Position.Y - platform.Position.Y;
        await _run.Tick(AimNowhere, 30);
        AssertFloat(player.Position.Y - platform.Position.Y).IsEqualApprox(height, 0.05f);
    }

    /// <summary>
    /// The player aims at a robot overhead while both rise. The pair moves under gravity as it would without the aim,
    /// slowing and then falling, so aiming for longer doesn't take the player any higher.
    /// </summary>
    [TestCase]
    public async Task GravityActsOnThePairWhileAiming()
    {
        var (player, robot) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#...R....#",
            "#........#",
            "#...P....#",
            "##########");
        const float Speed = 6;
        const int Ticks = 15;
        player.LinearVelocity = new Vector3(0, Speed, 0);
        robot.LinearVelocity = new Vector3(0, Speed, 0);

        await _run!.Tick(AimNowhere, Ticks);
        AssertObject(_run.Node.PlayerController.Phase?.Target).IsSame(robot);
        float expected = Speed - Constants.Gravity * Ticks / Engine.PhysicsTicksPerSecond;
        AssertFloat(player.LinearVelocity.Y).IsEqualApprox(expected, 0.5f);
        AssertFloat(robot.LinearVelocity.Y).IsEqualApprox(expected, 0.5f);
    }

    /// <summary>
    /// The phase raises one cue when aiming begins and another when the phase is thrown. Sound and effects use these
    /// cues.
    /// </summary>
    [TestCase]
    public async Task PhaseRaisesCues()
    {
        var (player, _) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#...PR...#",
            "##########");
        var cues = new List<EntityCue>();
        player.CueRaised += cues.Add;

        await _run!.Tick(AimRight, 2);
        await _run.Tick(RoomRun.Right);
        AssertThat(cues).IsEqual(new List<EntityCue> { EntityCue.PhaseBegan, EntityCue.PhaseThrown });
    }

    /// <summary>
    /// A throw is reported once, with where it put both bodies, and not where they were when it was released.
    /// </summary>
    [TestCase]
    public async Task AThrowReportsWhereItPutTheBodies()
    {
        var (player, robot) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#...PR...#",
            "##########");
        var throws = new List<(Vector3 Player, Vector3 Target)>();
        _run!.Node.PlayerController.PhaseThrown += (p, t) => throws.Add((p, t));

        await _run.Tick(AimRight, 2);
        AssertThat(throws).IsEmpty();
        AssertFloat(player.Position.X).IsLess(robot.Position.X);

        await _run.Tick(RoomRun.Right);
        AssertThat(throws.Count).IsEqual(1);
        AssertFloat(throws[0].Player.X).IsGreater(throws[0].Target.X + 1);
    }

    /// <summary>
    /// The phase's first cue reaches the player's scene, whose <see cref="CueSounds"/> starts playing its sound.
    /// </summary>
    [TestCase]
    public async Task PhaseCuePlaysInThePlayersScene()
    {
        var (player, _) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#...PR...#",
            "##########");
        CueSounds sounds = player.FindChildren("*", owned: false).OfType<CueSounds>().Single();
        AssertBool(sounds.Playing).IsFalse();

        await _run!.Tick(AimRight, 2);
        AssertBool(sounds.Playing).IsTrue();
    }

    /// <summary>
    /// Releasing the phase button with no direction cancels the aim. Nothing moves, and no phase is left running.
    /// </summary>
    [TestCase]
    public async Task ReleasingWithNoDirectionHeldCancels()
    {
        var (player, _) = await Start(
            "##########",
            "#........#",
            "#........#",
            "#...RP...#",
            "##########");
        Vector3 start = player.Position;

        await _run!.Tick(AimNowhere);
        await _run.Tick(RoomRun.Idle, 2);
        AssertFloat(player.Position.DistanceTo(start)).IsLess(0.01f);
        AssertObject(_run.Node.PlayerController.Phase).IsNull();
    }

    /// <summary>
    /// Checks that a direction let go <paramref name="ticksBefore"/> ticks before the phase button is released still
    /// phases. The direction is buffered for <see cref="Features.PlayerPhaseDirectionBufferTicks"/> ticks, so
    /// <paramref name="ticksBefore"/> must be less than that. The paused cases run the aim while the game is paused, as
    /// the game does during a phase.
    /// </summary>
    [TestCase(0, false)]
    [TestCase(0, true)]
    [TestCase(3, false)]
    [TestCase(3, true)]
    public async Task LettingGoOfTheDirectionJustBeforeReleasingStillPhases(int ticksBefore, bool paused)
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#..PR..............#",
            "####################");
        // The direction must still be buffered when the phase button is released.
        AssertInt(ticksBefore).IsLess(Features.Current.PlayerPhaseDirectionBufferTicks);

        await _run!.Tick(AimRight);
        Tree.Paused = paused;
        Task Tick(PlayerInput input, int ticks) => paused ? _run.PausedTick(input, ticks) : _run.Tick(input, ticks);
        await Tick(AimNowhere, ticksBefore);
        await Tick(RoomRun.Idle, 1);
        Tree.Paused = false;
        await _run.Tick(RoomRun.Idle);

        AssertFloat(player.Position.X).IsGreater(robot.Position.X);
    }

    /// <summary>
    /// The direction is buffered for <see cref="Features.PlayerPhaseDirectionBufferTicks"/> ticks after it is let go.
    /// Releasing the phase button after that cancels the aim.
    /// </summary>
    [TestCase]
    public async Task LettingGoOfTheDirectionLongerBeforeReleasingCancels()
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#..PR..............#",
            "####################");

        await _run!.Tick(AimRight);
        await _run.Tick(AimNowhere, Features.Current.PlayerPhaseDirectionBufferTicks);
        await _run.Tick(RoomRun.Idle, 2);

        AssertFloat(player.Position.X).IsLess(robot.Position.X);
        AssertObject(_run.Node.PlayerController.Phase).IsNull();
    }

    /// <summary>
    /// The test pauses as the game does, while the world asks for it. Only the controllers step while paused, so the
    /// aim responds to input and the bodies stay still. The release ends the request for the pause, and the bodies
    /// move on the next tick of play, as they do after a release during play.
    /// </summary>
    [TestCase]
    public async Task AimingWhilePausedPhasesOnTheNextTickOfPlay()
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#..PR..............#",
            "####################");
        WorldNode world = _run!.Node;

        await _run.Tick(AimRight);
        AssertBool(world.PauseRequested).IsTrue();
        Tree.Paused = true;
        Vector3 start = player.Position;
        await _run.PausedTick(AimNowhere, 10);
        await _run.PausedTick(AimRight);
        AssertThat(world.PlayerController.Phase?.Direction).IsEqual(Vector3.Right);
        AssertFloat(player.Position.DistanceTo(start)).IsEqual(0);

        await _run.PausedTick(RoomRun.Right);
        AssertBool(world.PauseRequested).IsFalse();
        AssertFloat(player.Position.DistanceTo(start)).IsEqual(0);
        Tree.Paused = false;
        await _run.Tick(RoomRun.Right);
        AssertFloat(player.Position.X).IsGreater(robot.Position.X);
        AssertFloat(player.LinearVelocity.X).IsGreater(1);
    }

    /// <summary>
    /// Losing the ability to phase while aiming cancels the aim, even while the game is paused. The player then runs on
    /// without phasing.
    /// </summary>
    [TestCase]
    public async Task LosingPhaseWhileAimingCancels()
    {
        var (player, robot) = await Start(
            "####################",
            "#..................#",
            "#..................#",
            "#..PR..............#",
            "####################");
        WorldNode world = _run!.Node;

        await _run.Tick(AimRight);
        AssertBool(world.PauseRequested).IsTrue();
        Tree.Paused = true;
        _run.State.Player.CanPhase = false;
        await _run.PausedTick(AimRight);

        AssertBool(world.PauseRequested).IsFalse();
        Tree.Paused = false;
        await _run.Tick(AimRight, 5);
        AssertFloat(player.Position.X).IsLess(robot.Position.X);
        AssertObject(world.PlayerController.Phase).IsNull();
    }

    /// <summary>
    /// A long pause during an aim must not change the throw. The player aims up for 120 paused ticks, and the throw
    /// still goes straight up at the phase speed. The player starts in the air beside a hovering platform, where the
    /// grab has drift to take back, and high enough that the phase up doesn't reach the ceiling by the tick checked.
    /// </summary>
    [TestCase]
    public async Task ALongPauseDoesntChangeThePhase()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#P.H.......#",
            "#..........#",
            "#..........#",
            "############"));
        Entity player = _run.Player;
        var aimUp = new PlayerInput(0, 1, false, PhaseHeld: true);
        await _run.Tick(aimUp, 30);

        Tree.Paused = true;
        await _run.PausedTick(aimUp, 120);
        await _run.PausedTick(RoomRun.Idle);
        Tree.Paused = false;
        await _run.Tick(RoomRun.Idle);

        AssertFloat(player.LinearVelocity.X).IsEqualApprox(0, 0.5f);
        AssertFloat(player.LinearVelocity.Y).IsEqualApprox(Features.Current.PlayerPhaseSpeed, 0.5f);
    }

    /// <summary>
    /// The <see cref="GameModeManager"/> pauses the game for this phase, rather than the test. The platform is directly
    /// above the player, so the player jumps first, and holds jump to continue rising into reach. The release ends the
    /// pause on the next tick, and the throw moves the player above the platform before that tick's engine step, rather
    /// than throwing it into the platform from below.
    /// </summary>
    [TestCase]
    public async Task ReleasedWhilePausedByTheGamePhasesUpThroughAPlatform()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#....H.....#",
            "#..........#",
            "#..........#",
            "#....P.....#",
            "############"));
        _manager = new GameModeManager { World = _run.Node };
        Tree.Root.AddChild(_manager);
        Entity player = _run.Player;
        Entity platform = _run.Node.EntitiesOf(BodyKind.Platform).Single();
        await _run.Tick(RoomRun.Idle, 30);
        await _run.Tick(RoomRun.Jump, 7);

        var aimUp = new PlayerInput(0, 1, true, PhaseHeld: true);
        for (int i = 0; i < 120 && _manager.GameMode != GameMode.Phasing; i++)
        {
            await _run.Tick(aimUp);
        }
        AssertThat(_manager.GameMode).IsEqual(GameMode.Phasing);
        await _run.Tick(RoomRun.Idle, 2);

        AssertFloat(player.Bottom()).IsGreater(platform.Top());
        AssertFloat(player.LinearVelocity.Y).IsEqualApprox(Features.Current.PlayerPhaseSpeed, 1);
    }

    /// <summary>
    /// The time scale is the gameplay speed times the phase slowdown. While aiming, the slowdown eases the time scale
    /// down from the gameplay speed toward <see cref="GameModeState.SlowestSlowdownFactor"/> times it. The time scale
    /// never rises above the gameplay speed, and returns to it on the tick after the release.
    /// </summary>
    [TestCase]
    public async Task TheTimeScaleIsTheGameplaySpeedAndTheSlowdownFallsFromIt()
    {
        Features.Set(new() { GameplaySpeed = 0.5f });
        await Start(
            "##########",
            "#........#",
            "#...PR...#",
            "##########");
        _manager = new GameModeManager { World = _run!.Node };
        Tree.Root.AddChild(_manager);
        await _run.Tick(RoomRun.Idle, 2);
        AssertThat(Engine.TimeScale).IsEqual(0.5);

        double slowest = double.MaxValue;
        double fastest = double.MinValue;
        for (int i = 0; i < 120 && _manager.GameMode != GameMode.Phasing; i++)
        {
            await _run.Tick(AimRight);
            slowest = Math.Min(slowest, Engine.TimeScale);
            fastest = Math.Max(fastest, Engine.TimeScale);
        }
        AssertThat(_manager.GameMode).IsEqual(GameMode.Phasing);
        AssertThat(fastest).IsEqual(0.5);
        // The lower bound is the full slowdown. The upper bound is half the gameplay speed, so it checks that the time
        // scale fell well below it.
        AssertThat(slowest).IsBetween(0.5 * GameModeState.SlowestSlowdownFactor, 0.25);
        await _run.Tick(AimRight);
        AssertThat(Engine.TimeScale).IsEqual(0.5 * GameModeState.SlowestSlowdownFactor);
        await _run.Tick(RoomRun.Idle, 2);
        AssertThat(Engine.TimeScale).IsEqual(0.5);
    }

    /// <summary>
    /// The engine steps on a tick exactly when the world plays it, through a phase's slowdown, pause and release, and
    /// through the map. A body with no gravity and no collisions moves at a constant speed, so it moves on a tick
    /// exactly when the engine steps. A task on the world's tick counts the ticks it plays. Each check comes at the
    /// start of a tick, and covers the tick before. The map is ended at the priority at which Phantom Camera's host
    /// ends it, after the world's turn.
    /// </summary>
    [TestCase]
    public async Task EveryEngineStepFollowsAPlayedTurnAndEveryPlayedTurnIsStepped()
    {
        await Start(
            "##########",
            "#........#",
            "#...PR...#",
            "##########");
        _manager = new GameModeManager { World = _run!.Node };
        Tree.Root.AddChild(_manager);
        var marker = new RigidBody3D
        {
            GravityScale = 0,
            LinearDamp = 0,
            CollisionLayer = 0,
            CollisionMask = 0,
            CanSleep = false,
            LinearVelocity = Vector3.Right,
        };
        marker.AddChild(new CollisionShape3D { Shape = new SphereShape3D() });
        _run.Node.AddChild(marker);

        int played = 0;
        _ = CountTicks(_run.Node.Tick);
        async TickTask CountTicks(ITick tick)
        {
            while (true)
            {
                await tick.NextTick();
                played++;
            }
        }

        int checks = 0;
        int lastPlayed = played;
        float lastX = marker.Position.X;
        void Check()
        {
            bool stepped = marker.Position.X != lastX;
            bool turned = played != lastPlayed;
            AssertBool(stepped).OverrideFailureMessage($"Check {checks}: played {turned}, stepped {stepped}.")
                .IsEqual(turned);
            checks++;
            lastPlayed = played;
            lastX = marker.Position.X;
        }

        await _run.Tick(RoomRun.Idle, 3, Check);
        for (int i = 0; i < 120 && _manager.GameMode != GameMode.Phasing; i++)
        {
            await _run.Tick(AimRight, 1, Check);
        }
        AssertThat(_manager.GameMode).IsEqual(GameMode.Phasing);
        await _run.Tick(AimRight, 3, Check);
        await _run.Tick(RoomRun.Idle, 5, Check);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);

        _manager.OpenMap();
        await _run.Tick(RoomRun.Idle, 3, Check);
        _manager.CloseMap();
        await _run.Tick(RoomRun.Idle, 1, Check);
        AssertThat(_manager.GameMode).IsEqual(GameMode.EndingMap);
        var endMap = new Timer
        {
            WaitTime = 0.001,
            OneShot = true,
            ProcessCallback = Timer.TimerProcessCallback.Physics,
            ProcessMode = Node.ProcessModeEnum.Always,
            ProcessPhysicsPriority = WorldNode.PhysicsPriority + 300,
        };
        endMap.Timeout += _manager.NotLookingAtMap;
        // A child of the world, so that freeing the run frees it.
        _run.Node.AddChild(endMap);
        endMap.Start();
        await _run.Tick(RoomRun.Idle, 5, Check);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);
    }
}
