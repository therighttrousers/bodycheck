using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Spikes damage the player and move it to the current hazard respawn, where it is frozen and invulnerable for a time.
/// A robot's firing laser damages the player continuously. At 0 health the player dies, and standing still heals it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HazardTest
{
    /// <summary>
    /// A room with a hazard respawn 3 tiles to the right of the player start, and spikes in the floor 5 tiles further
    /// on. Running right activates the hazard respawn, then lands on the spikes. The hazard respawn's id is "Test 4,3".
    /// </summary>
    private static readonly string[] Rows =
    [
        "##################",
        "#................#",
        "#................#",
        "#P..Z............#",
        "#########^^^######",
    ];

    /// <summary>The same room with the hazard respawn just left of the spikes.</summary>
    private static readonly string[] NextToSpikes =
    [
        "##################",
        "#................#",
        "#................#",
        "#P.......Z.......#",
        "##########^^^#####",
    ];

    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
        Features.Reset();
    }

    private PlayerController Controller => _run!.Node.PlayerController;

    private int MaxHealth => _run!.State.Player.MaxHealth;

    /// <summary>Runs right until the player's health drops below full, for at most 3 seconds.</summary>
    private async Task RunOntoSpikes()
    {
        for (int i = 0; i < 180 && Controller.Health.Value == MaxHealth; i++)
        {
            await _run!.Tick(RoomRun.Right, 1);
        }
        AssertInt(Controller.Health.Value).IsLess(MaxHealth);
    }

    /// <summary>The number of ticks that a freeze lasts, counting the tick of the move.</summary>
    private static int FreezeTicks =>
        (int)MathF.Ceiling(Features.Current.PlayerRespawnFreeze * Engine.PhysicsTicksPerSecond - 0.001f);

    [TestCase]
    public async Task Spikes_damage_the_player_and_move_it_to_the_hazard_respawn_frozen_and_invulnerable()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        await RunOntoSpikes();

        AssertInt(Controller.Health.Value).IsEqual(MaxHealth - Features.Current.SpikeDamage);
        AssertString(_run.Node.CurrentHazardRespawn.Id).IsEqual("Test 4,3");
        AssertFloat(_run.Player.Position.X).IsEqualApprox(4.5f, 0.01f);
        AssertBool(Controller.Health.IsInvulnerable).IsTrue();
        // The body freezes after the engine's step that moves it, so the move is a teleport, with no velocity.
        AssertBool(_run.Player.Freeze).IsFalse();
        AssertThat(_run.Player.LinearVelocity).IsEqualApprox(Vector3.Zero, new Vector3(0.01f, 0.01f, 0.01f));

        // Held input doesn't move a frozen player, which is on the ground.
        await _run.Tick(RoomRun.Right, FreezeTicks - 2);
        AssertFloat(_run.Player.Position.X).IsEqualApprox(4.5f, 0.01f);
        AssertThat(_run.Player.LinearVelocity).IsEqual(Vector3.Zero);
        AssertBool(_run.Player.Freeze).IsTrue();
        AssertBool(_run.Player.OnGround).IsTrue();

        await _run.Tick(RoomRun.Idle, 4);
        AssertBool(_run.Player.Freeze).IsFalse();
    }

    /// <summary>
    /// Spikes raise the world's <c>PlayerDamaged</c> and then <c>PlayerHazardRespawned</c>, once each, so that the game
    /// shows the respawn's fault in place of the damage's.
    /// </summary>
    [TestCase]
    public async Task Spikes_raise_player_damaged_then_player_hazard_respawned()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        var events = new List<string>();
        _run.Node.PlayerDamaged += () => events.Add("damaged");
        _run.Node.PlayerHazardRespawned += () => events.Add("respawned");

        await RunOntoSpikes();
        await _run.Tick(RoomRun.Idle, 1);

        AssertArray(events).ContainsExactly("damaged", "respawned");
    }

    /// <summary>
    /// A jump pressed in the last ticks of the freeze is buffered, and jumps on the first tick after the freeze, since
    /// the end of the freeze gives the player coyote time.
    /// </summary>
    [TestCase]
    public async Task A_jump_pressed_just_before_the_freeze_ends_jumps_just_after_it()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        await RunOntoSpikes();
        float floor = _run.Player.Position.Y;

        // The move's tick is the freeze's first, so after this the freeze has two ticks left.
        await _run.Tick(RoomRun.Idle, FreezeTicks - 3);
        AssertBool(_run.Player.Freeze).IsTrue();
        await _run.Tick(new PlayerInput(0, 0, true), 2);
        AssertFloat(_run.Player.Position.Y).IsEqualApprox(floor, 0.01f);

        await _run.Tick(new PlayerInput(0, 0, true), 6);
        AssertBool(_run.Player.Freeze).IsFalse();
        AssertFloat(_run.Player.Position.Y).IsGreater(floor + 0.2f);
    }

    /// <summary>
    /// A player frozen as its world loads is on the ground from the first tick with contacts, as an unfrozen one is, so
    /// it doesn't look as if it falls.
    /// </summary>
    [TestCase]
    public async Task A_player_frozen_as_its_world_loads_is_on_the_ground()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        Controller.Freeze(0.5f, 0.5f);
        await _run.Tick(RoomRun.Idle, 2);
        AssertBool(_run.Player.Freeze).IsTrue();
        AssertBool(_run.Player.OnGround).IsTrue();
    }

    /// <summary>
    /// A freeze that ends in the air gives no coyote time, so a jump pressed just before it ends doesn't jump.
    /// </summary>
    [TestCase]
    public async Task A_freeze_that_ends_in_the_air_gives_no_coyote_time()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        await _run.Tick(RoomRun.Idle, 10);
        _run.Player.Position += new Vector3(0, 2, 0);
        Controller.Freeze(0.1f, 0.1f);

        await _run.Tick(RoomRun.Jump, 12);
        AssertBool(_run.Player.Freeze).IsFalse();
        AssertFloat(_run.Player.LinearVelocity.Y).IsLessEqual(0);
    }

    /// <summary>
    /// The player runs back onto the spikes as soon as the freeze ends, while it is still invulnerable. The spikes move
    /// it again, but take no health.
    /// </summary>
    [TestCase]
    public async Task Spikes_move_an_invulnerable_player_without_damaging_it()
    {
        _run = new RoomRun(RoomRun.RoomOf(NextToSpikes));
        await RunOntoSpikes();
        int health = Controller.Health.Value;

        bool movedAgain = false;
        for (int i = 0; i < 60 && !movedAgain; i++)
        {
            float x = _run.Player.Position.X;
            bool wasInvulnerable = Controller.Health.IsInvulnerable;
            await _run.Tick(RoomRun.Right, 1);
            if (_run.Player.Position.X < x - 0.05f)
            {
                movedAgain = true;
                AssertBool(wasInvulnerable).IsTrue();
            }
        }
        AssertBool(movedAgain).IsTrue();
        AssertInt(Controller.Health.Value).IsEqual(health);
    }

    /// <summary>
    /// A room with a spike tile at x = 3 whose left side meets ground and whose right side is the edge of a pit. The
    /// floor's top is at y = 2.
    /// </summary>
    private static readonly string[] SpikeAtLedge =
    [
        "#.......#",
        "#.......#",
        "#PZ.....#",
        "###^....#",
        "#########",
    ];

    /// <summary>
    /// Drops the player onto the floor of <paramref name="rows"/>, which is at y = 2, with its center at
    /// <paramref name="x"/>, then waits for it to land and stand.
    /// </summary>
    private async Task StandAt(float x, string[]? rows = null)
    {
        _run = new RoomRun(RoomRun.RoomOf(rows ?? SpikeAtLedge));
        await _run.Tick(RoomRun.Idle, 30);
        // The player drops from just above the floor, so that it lands with contacts from where it stands. Moved
        // straight onto the floor, it would have the contacts of where it was for a tick.
        _run.Player.Position = new Vector3(x, 2.1f + _run.Player.HalfSize.Y, 0);
        await _run.Tick(RoomRun.Idle, 20);
    }

    /// <summary>
    /// A player that stands on ground and overlaps a spike tile by less than <see cref="Features.SpikeLeniency"/> isn't
    /// on the spikes.
    /// </summary>
    [TestCase]
    public async Task A_player_on_ground_may_overlap_spikes_by_the_leniency()
    {
        float overlap = Features.Current.SpikeLeniency - 0.05f;
        await StandAt(3 - BodyTuning.Player.HalfSize.X + overlap);

        AssertInt(Controller.Health.Value).IsEqual(MaxHealth);
        AssertFloat(_run!.Player.Position.X).IsEqualApprox(3 - BodyTuning.Player.HalfSize.X + overlap, 0.01f);
    }

    /// <summary>
    /// A player that stands only on the corner of a spike tile is on the spikes, however little it overlaps them.
    /// </summary>
    [TestCase]
    public async Task A_player_on_only_the_corner_of_spikes_gets_no_leniency()
    {
        float overlap = Features.Current.SpikeLeniency - 0.05f;
        await StandAt(4 + BodyTuning.Player.HalfSize.X - overlap);

        AssertInt(Controller.Health.Value).IsLess(MaxHealth);
    }

    /// <summary>
    /// A player that stands on a block, which fills the pit beside a spike tile, and overlaps the spike tile by less
    /// than <see cref="Features.SpikeLeniency"/>, isn't on the spikes.
    /// </summary>
    [TestCase]
    public async Task A_player_on_a_block_may_overlap_spikes_by_the_leniency()
    {
        string[] rows =
        [
            "#.......#",
            "#.......#",
            "#PZ.....#",
            "###^B...#",
            "#########",
        ];
        float overlap = Features.Current.SpikeLeniency - 0.05f;
        await StandAt(4 + BodyTuning.Player.HalfSize.X - overlap, rows);

        AssertInt(Controller.Health.Value).IsEqual(MaxHealth);
        AssertObject(_run!.Player.Support).IsEqual(_run.Node.EntitiesOf(EntityKind.Block).Single());
    }

    /// <summary>
    /// A block that the player pushes as it lands on the spikes stays behind when the player moves to the hazard
    /// respawn. The block starts on the spikes, and the player drops beside it, pushing it left, toward the hazard
    /// respawn.
    /// </summary>
    [TestCase]
    public async Task A_block_the_player_pushes_stays_behind_when_the_player_moves()
    {
        string[] rows =
        [
            "#................#",
            "#................#",
            "#.P..............#",
            "#.Z......B.......#",
            "########^^^^######",
        ];
        _run = new RoomRun(RoomRun.RoomOf(rows));
        Entity block = _run.Node.EntitiesOf(EntityKind.Block).Single();
        await _run.Tick(RoomRun.Idle, 30);
        _run.Player.Position = new Vector3(10.7f, 2.2f, 0);
        for (int i = 0; i < 60 && Controller.Health.Value == MaxHealth; i++)
        {
            await _run.Tick(RoomRun.Left, 1);
        }
        AssertFloat(_run.Player.Position.X).IsEqualApprox(2.5f, 0.01f);

        await _run.Tick(RoomRun.Idle, 10);
        AssertFloat(block.Position.X).IsBetween(9, 9.5f);
    }

    /// <summary>
    /// A robot's laser that fires on the player for <see cref="Features.RobotLaserFireTime"/>, 0.75 seconds, takes one
    /// unit of health, after <see cref="Features.PlayerContinuousDamageInterval"/>, 0.5 seconds. It doesn't raise
    /// <see cref="WorldNode.PlayerDamaged"/>, and the time under damage ends with the beam.
    /// </summary>
    [TestCase]
    public async Task A_robots_laser_damages_the_player_continuously_while_it_fires()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "############",
            "#..........#",
            "#..........#",
            "#P.......R.#",
            "############"));
        var robot = (RobotEntity)_run.Node.EntitiesOf(EntityKind.Robot).Single();
        int hits = 0;
        _run.Node.PlayerDamaged += () => hits++;

        for (int i = 0; i < 600 && robot.Laser.Stage != LaserStage.Firing; i++)
        {
            await _run.Tick(RoomRun.Idle, 1);
        }
        AssertThat(robot.Laser.Stage).IsEqual(LaserStage.Firing);
        float longest = 0;
        for (int i = 0; i < 120 && robot.Laser.Stage == LaserStage.Firing; i++)
        {
            await _run.Tick(RoomRun.Idle, 1);
            longest = MathF.Max(longest, Controller.Health.ContinuousDamageTime);
        }
        await _run.Tick(RoomRun.Idle, 2);

        AssertFloat(longest).IsGreater(Features.Current.PlayerContinuousDamageInterval);
        AssertInt(Controller.Health.Value).IsEqual(MaxHealth - 1);
        AssertInt(hits).IsEqual(0);
        AssertFloat(Controller.Health.ContinuousDamageTime).IsEqual(0);
    }

    /// <summary>
    /// At 0 health the player dies once, and is frozen where it died, on the spikes, so that the game can show where it
    /// died until it replaces the world.
    /// </summary>
    [TestCase]
    public async Task The_player_dies_when_its_health_reaches_0_and_is_frozen_where_it_died()
    {
        var state = new GameState();
        state.Player.MaxHealth = 1;
        _run = new RoomRun(RoomRun.RoomOf(Rows), state: state);
        int deaths = 0;
        _run.Node.PlayerDied += () => deaths++;

        await RunOntoSpikes();
        Vector3 diedAt = _run.Player.Position;
        await _run.Tick(RoomRun.Right, 10);

        AssertInt(Controller.Health.Value).IsEqual(0);
        AssertInt(deaths).IsEqual(1);
        AssertBool(_run.Player.Freeze).IsTrue();
        AssertThat(_run.Player.Position).IsEqualApprox(diedAt, new Vector3(0.01f, 0.01f, 0.01f));
    }

    /// <summary>
    /// After standing still for the heal delay, the player heals one unit for each heal interval. A freeze on the ground
    /// counts as standing still.
    /// </summary>
    [TestCase]
    public async Task Standing_still_heals_the_player_after_a_delay()
    {
        _run = new RoomRun(RoomRun.RoomOf(Rows));
        await RunOntoSpikes();
        int health = Controller.Health.Value;
        float delay = Features.Current.PlayerHealDelay;
        float interval = Features.Current.PlayerHealInterval;
        static int Ticks(float seconds) => (int)MathF.Round(seconds * Engine.PhysicsTicksPerSecond);

        await _run.Tick(RoomRun.Idle, Ticks(delay + interval) - 10);
        AssertInt(Controller.Health.Value).IsEqual(health);
        await _run.Tick(RoomRun.Idle, 20);
        AssertInt(Controller.Health.Value).IsEqual(health + 1);
    }

    /// <summary>
    /// The player heals while it rides a platform without moving on it. The platform is one tile wide, the lightest
    /// there is, so the player's weight on it is the largest share of the platform's mass.
    /// </summary>
    [TestCase]
    public async Task Standing_still_on_a_moving_platform_heals_the_player()
    {
        string[] rows =
        [
            "#.....#",
            "#.....#",
            "#.....#",
            "#.....#",
            "#..P..#",
            "#.....#",
            "#.....#",
            "#######",
        ];
        var platform = new EntityConfig.Platform
        {
            Placement = new()
            {
                Id = "platform",
                MapOrigin = new Vector2I(3, 2),
                MapSize = new Vector2I(1, 1),
                MapColor = Colors.Green,
            },
            RangeA = new Vector2I(3, 2),
            RangeB = new Vector2I(3, 5),
        };
        Room text = RoomRun.RoomOf(rows);
        _run = new RoomRun(new Room("Test", default, TileGrid.FromText(rows), [.. text.EntityConfigs, platform]));
        // A second for the player to land on the platform.
        await _run.Tick(RoomRun.Idle, 60);
        Controller.Health.Damage(1);
        int health = Controller.Health.Value;

        float seconds = Features.Current.PlayerHealDelay + Features.Current.PlayerHealInterval + 0.5f;
        await _run.Tick(RoomRun.Idle, (int)(seconds * Engine.PhysicsTicksPerSecond));
        AssertBool(_run.Player.Support is not null).IsTrue();
        AssertInt(Controller.Health.Value).IsEqual(health + 1);
    }

    /// <summary>
    /// A platform three tiles wide whose range ends a tile from each wall bumps into the walls at the ends of its trips.
    /// The bump jolts the player for a tick, but the player still heals, since it isn't movement the player chose.
    /// </summary>
    [TestCase]
    public async Task A_platform_bumping_a_wall_doesnt_stop_the_player_healing()
    {
        string[] rows =
        [
            "#............#",
            "#............#",
            "#............#",
            "#......P.....#",
            "#............#",
            "#............#",
            "##############",
        ];
        var platform = new EntityConfig.Platform
        {
            Placement = new()
            {
                Id = "platform",
                MapOrigin = new Vector2I(6, 2),
                MapSize = new Vector2I(3, 1),
                MapColor = Colors.Green,
            },
            RangeA = new Vector2I(2, 2),
            RangeB = new Vector2I(11, 2),
        };
        Room text = RoomRun.RoomOf(rows);
        _run = new RoomRun(new Room("Test", default, TileGrid.FromText(rows), [.. text.EntityConfigs, platform]));
        Entity entity = _run.Node.EntitiesOf(EntityKind.Platform).Single();
        // A second for the player to land on the platform.
        await _run.Tick(RoomRun.Idle, 60);
        Controller.Health.Damage(1);
        int health = Controller.Health.Value;

        int bumps = 0;
        float seconds = Features.Current.PlayerHealDelay + Features.Current.PlayerHealInterval + 0.5f;
        await _run.Tick(RoomRun.Idle, (int)(seconds * Engine.PhysicsTicksPerSecond), () =>
        {
            if (entity.Left() <= 1.001f || entity.Right() >= 12.999f)
            {
                bumps++;
            }
        });
        AssertInt(bumps).IsGreater(0);
        AssertInt(Controller.Health.Value).IsEqual(health + 1);
    }
}
