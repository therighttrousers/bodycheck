using System;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures how a block that the player carries on its head loads the player and the blocks beneath it. Run it with
/// <c>--probe=carry</c>, which loads <c>TestRoomLibrary.Carrying</c>.
/// </summary>
/// <remarks>
/// The carried block is the highest of the room's blocks, the resting block the lowest, and the stacked block the one
/// between them. The player stands still for 120 ticks, then runs right for 60 ticks. The probe prints when the carried
/// block first touches a floor, with its impact as a raw force and in weights. For ten ticks after the landing, and
/// every five ticks while the player runs, it prints the carried block's floor force and the force on the player's
/// head. At the end of the stand it prints the floor forces on the resting block and on the stacked block. Floor forces
/// are printed as raw forces and in weights, where one weight equals the block's own weight. The force on the player's
/// head is printed only as a raw force. The slip is the carried block's horizontal speed relative to the surface
/// beneath it, so a steady carry keeps it near zero.
/// </remarks>
public sealed class CarryProbe : IProbe
{
    private const int SettleTicks = 120;
    private const int RunTicks = 60;

    private readonly Entity _player;
    private readonly Entity _carried;
    private readonly Entity _resting;
    private readonly Entity _stacked;
    private int _tick;
    private bool _landed;
    private int _landedTick;
    private float _lastVy;

    public CarryProbe(Entity player, Entity carried, Entity resting, Entity stacked)
    {
        _stacked = stacked;
        _player = player;
        _carried = carried;
        _resting = resting;
    }

    public bool Done => _tick > SettleTicks + RunTicks;

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt)
    {
        int t = _tick++;
        // Stand still while the block settles, then run right.
        Input = new PlayerInput(t < SettleTicks ? 0 : 1, 0, false);

        (int count, float normalForce) = FloorContacts(_carried, gameDt);
        if (!_landed && count > 0)
        {
            _landed = true;
            _landedTick = t;
            // The floor force is the momentum change over the step, plus the block's weight.
            float impact = _carried.Mass * (_carried.LinearVelocity.Y - _lastVy) / gameDt + _carried.Weight;
            GD.Print($"  block lands at tick {t}, on {Describe(_carried.Support)}; weight {_carried.Weight:F3}; "
                + $"vy {_lastVy:F3} before, so the contact pushed {impact:F3} ({impact / _carried.Weight:F3} weights)");
        }
        _lastVy = _carried.LinearVelocity.Y;

        bool landing = _landed && t - _landedTick < 10;
        bool running = t >= SettleTicks && (t - SettleTicks) % 5 == 0;
        if (landing || running || t == SettleTicks - 1)
        {
            float slip = _carried.LinearVelocity.X - _carried.GroundVelocity.X;
            // A block on the player's head makes a ceiling contact on the player.
            (int headCount, float headForce) = Contacts(_player, gameDt, normal => normal.Y < -0.7f);
            GD.Print($"    tick {t,3}{(t >= SettleTicks ? " running" : "")}: on {Describe(_carried.Support),-6} "
                + $"contacts {count}, normal force {normalForce,8:F3} ({normalForce / _carried.Weight,6:F3} weights), "
                + $"player's head: contacts {headCount}, force {headForce,8:F3}, "
                + $"slip {slip,7:F3}, block x - player x {_carried.Position.X - _player.Position.X,7:F3}, "
                + $"block vy {_carried.LinearVelocity.Y,7:F3}");
        }

        if (t == SettleTicks - 1)
        {
            // At the end of the stand, check the blocks below the carried block.
            (int restingCount, float restingForce) = FloorContacts(_resting, gameDt);
            GD.Print($"  block resting on tiles: contacts {restingCount}, normal force {restingForce:F3} "
                + $"({restingForce / _resting.Weight:F3} weights)");
            (int stackedCount, float stackedForce) = FloorContacts(_stacked, gameDt);
            GD.Print($"  block stacked on it: contacts {stackedCount}, normal force {stackedForce:F3} "
                + $"({stackedForce / _stacked.Weight:F3} weights)");
        }
    }

    private static string Describe(Entity? support) => support is null ? "tiles" : support is PlayerEntity ? "player" : "entity";

    /// <summary>
    /// Counts the floor contacts of an entity, and totals their normal force. The contacts are those of the previous
    /// physics step, because the probe ticks before the world. Each force is the contact impulse along the normal,
    /// divided by the step length.
    /// </summary>
    private static (int Count, float NormalForce) FloorContacts(Entity entity, float dt) =>
        Contacts(entity, dt, normal => normal.Y > 0.7f);

    /// <summary>
    /// Counts the contacts of an entity whose normal passes <paramref name="side"/>, and totals their normal force.
    /// Each contact's normal force is its impulse along its normal, divided by the step length.
    /// </summary>
    private static (int Count, float NormalForce) Contacts(Entity entity, float dt, System.Func<Vector3, bool> side)
    {
        PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(entity.GetRid());
        int count = 0;
        float impulse = 0;
        for (int i = 0; i < state.GetContactCount(); i++)
        {
            Vector3 normal = state.GetContactLocalNormal(i);
            if (side(normal))
            {
                count++;
                impulse += state.GetContactImpulse(i).Dot(normal);
            }
        }
        return (count, impulse / dt);
    }
}

/// <summary>
/// Measures how a block moves under a joint's motor when the joint is moved, or its node A is changed. Run it with
/// <c>--probe=joint-placement</c>, which loads <c>TestRoomLibrary.FloatingBlock</c>.
/// </summary>
/// <remarks>
/// The probe runs eight cases, each for 30 ticks, and resets the block at the start of each one. Each case prints the
/// block's horizontal velocity and spin after four ticks. Each line starts with its case's description. The block has
/// no weight, and the joint's motor pushes it along X. A push through the block's centre gives no spin, and a push
/// below the centre gives counterclockwise spin, positive about Z. So the spin shows where the push acts. The probe
/// checks whether moving the joint and then changing its node A changes where the push acts.
/// </remarks>
public sealed class JointPlacementProbe : IProbe
{
    private const int TicksPerCase = 30;
    private const int MeasureTicks = 5;

    private static readonly string[] Cases =
    [
        "joint at center, anchored to the world",
        "joint moved to the base, node A unchanged",
        "then node A set to the player",
        "joint moved to the center, node A set to a new path to the player",
        "joint at the center, node A set to the same path object as before",
        "joint at the center, node A set to its own value",
        "joint at the center, node A cleared and set to the player in one tick",
        "joint moved to the base, node A set back to the world",
    ];

    private NodePath? _playerPath;

    private readonly Entity _block;
    private readonly WalkerEntity _player;
    private readonly Vector3 _start;
    private readonly Generic6DofJoint3D _joint;
    private int _tick;

    /// <summary>
    /// Attaches a joint to the block, with the block as node B, and turns off the block's gravity for the rest of the
    /// run.
    /// </summary>
    public JointPlacementProbe(Entity block, WalkerEntity player)
    {
        _block = block;
        _player = player;
        _start = block.Position;
        block.GravityScale = 0;

        _joint = new Generic6DofJoint3D { NodeB = new NodePath(".."), ExcludeNodesFromCollision = false };
        foreach (var flag in new[] { Generic6DofJoint3D.Flag.EnableLinearLimit, Generic6DofJoint3D.Flag.EnableAngularLimit })
        {
            _joint.SetFlagX(flag, false);
            _joint.SetFlagY(flag, false);
            _joint.SetFlagZ(flag, false);
        }
        _joint.SetParamX(Generic6DofJoint3D.Param.LinearMotorTargetVelocity, 1);
        _joint.SetParamX(Generic6DofJoint3D.Param.LinearDriveForceLimit, 5);
        _joint.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, true);
        block.AddChild(_joint);
    }

    public bool Done => _tick >= TicksPerCase * Cases.Length;

    public void Tick(float gameDt)
    {
        int t = _tick++;
        int @case = t / TicksPerCase;
        int phase = t % TicksPerCase;

        if (phase == 0)
        {
            _block.Position = _start;
            _block.Rotation = Vector3.Zero;
            _block.LinearVelocity = Vector3.Zero;
            _block.AngularVelocity = Vector3.Zero;
            var center = Vector3.Zero;
            var bottom = new Vector3(0, -_block.HalfSize.Y, 0);
            switch (@case)
            {
                case 1:
                    _joint.Position = bottom;
                    break;
                case 2:
                    _playerPath = _joint.GetPathTo(_player);
                    _joint.NodeA = _playerPath;
                    break;
                case 3:
                    _joint.Position = center;
                    _joint.NodeA = _joint.GetPathTo(_player);
                    break;
                case 4:
                    _joint.NodeA = _playerPath;
                    break;
                case 5:
                    // Sets node A to the value it already has, which should change nothing.
                    _joint.NodeA = _joint.NodeA;
                    break;
                case 6:
                    // Clears node A and sets it again in the same tick.
                    _joint.NodeA = new NodePath();
                    _joint.NodeA = _joint.GetPathTo(_player);
                    break;
                case 7:
                    _joint.Position = bottom;
                    _joint.NodeA = new NodePath();
                    break;
            }
            return;
        }

        // Measures after the joint has had four ticks to act.
        if (phase == MeasureTicks)
        {
            GD.Print($"  {Cases[@case]}: after {MeasureTicks - 1} ticks, vx {_block.LinearVelocity.X:F4}, "
                + $"spin {_block.AngularVelocity.Z:F4}");
        }
    }
}

/// <summary>
/// Measures whether a block on the player's head wobbles, spins or slides while the player runs, lands offset, or lands
/// tilted. Run it with <c>--probe=wobble</c>, <c>--probe=offset-landing</c> or <c>--probe=tilted</c>, each of which
/// loads <c>TestRoomLibrary.Carrying</c>.
/// </summary>
/// <remarks>
/// The room places the block about 2 tiles above the idle player's head, and the block falls onto the head during the
/// first 120 ticks. The probe then sets up the case and prints one line per tick for 120 ticks. Each line gives the
/// player's horizontal velocity; the block's offset from the player's centre, its velocities, tilt, spin and friction;
/// what the block stands on; its floor contacts; and whether it has landed. The wobble case runs the player 2.5 tiles
/// right and then stops, and the tilted case does the same after 60 ticks. The probe traces each stop. The
/// offset-landing case does not run.
/// </remarks>
public sealed class WobbleProbe : IProbe
{
    /// <summary>The cases that the wobble probes run, one for each probe name.</summary>
    public enum Case
    {
        /// <summary>
        /// The block is left where it falls on the player's head, and the player runs 2.5 tiles and stops.
        /// </summary>
        Wobble,
        /// <summary>
        /// The block is dropped 0.5 tiles right of the player, with its bottom 1.2 tiles above the player's head.
        /// </summary>
        OffsetLanding,
        /// <summary>
        /// The block is placed tilted by 0.1 radians, with its lowest corner 0.02 tiles above the player's head, so it
        /// falls a little before it lands. The player runs 2.5 tiles and stops, starting 60 ticks after the setup.
        /// </summary>
        Tilted,
    }

    private const int SettleTicks = 120;
    private const int TraceTicks = 120;
    private const float RunDistance = 2.5f;
    private const float Offset = 0.5f;
    private const float Tilt = 0.1f;
    private const int TiltedWaitTicks = 60;

    private readonly WalkerEntity _player;
    private readonly Entity _block;
    private readonly Case _case;
    private int _tick;
    private float _runStart;
    private bool _running;

    public WobbleProbe(WalkerEntity player, Entity block, Case @case)
    {
        _player = player;
        _block = block;
        _case = @case;
    }

    public bool Done => _tick > SettleTicks + TraceTicks;

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt)
    {
        int t = _tick++ - SettleTicks;
        if (t < 0)
        {
            return;
        }

        // The first tick after the settle sets up the case.
        if (t == 0)
        {
            _runStart = _player.Position.X;
            _running = _case == Case.Wobble;
            if (_case == Case.OffsetLanding)
            {
                _block.Position = _player.Position + new Vector3(Offset, _player.HalfSize.Y + 1.2f + _block.HalfSize.Y, 0);
                _block.Rotation = Vector3.Zero;
                _block.LinearVelocity = Vector3.Zero;
                _block.AngularVelocity = Vector3.Zero;
            }
            else if (_case == Case.Tilted)
            {
                // Raises the block so that its lowest corner sits 0.02 tiles above the player's head.
                float lift = _block.HalfSize.X * MathF.Sin(Tilt) + _block.HalfSize.Y * (MathF.Cos(Tilt) - 1) + 0.02f;
                _block.Position = _player.Position + new Vector3(0, _player.HalfSize.Y + _block.HalfSize.Y + lift, 0);
                _block.Rotation = new Vector3(0, 0, Tilt);
                _block.LinearVelocity = Vector3.Zero;
                _block.AngularVelocity = Vector3.Zero;
            }
        }
        if (_case == Case.Tilted && t == TiltedWaitTicks)
        {
            _runStart = _player.Position.X;
            _running = true;
        }
        if (_running && _player.Position.X - _runStart >= RunDistance)
        {
            _running = false;
            GD.Print($"  stops driving at tick {t}");
        }
        Input = new PlayerInput(_running ? 1 : 0, 0, false);

        int floorContacts = 0;
        PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(_block.GetRid());
        for (int i = 0; i < state.GetContactCount(); i++)
        {
            if (state.GetContactLocalNormal(i).Y > 0.7f)
            {
                floorContacts++;
            }
        }
        string support = !_block.OnGround ? "air" : _block.Support == _player ? "player" : _block.Support is null ? "tiles" : "entity";
        GD.Print($"  tick {t,3}: player vx {_player.LinearVelocity.X,7:F3}; block dx {_block.Position.X - _player.Position.X,6:F3} "
            + $"vx {_block.LinearVelocity.X,7:F3} vy {_block.LinearVelocity.Y,7:F3} rot {_block.Rotation.Z,6:F3} "
            + $"spin {_block.AngularVelocity.Z,7:F3} on {support,-6} contacts {floorContacts} "
            + $"landed {(_block.Landed ? 1 : 0)} friction {_block.PhysicsMaterialOverride.Friction,4:F1}");
    }
}

/// <summary>
/// Checks that a carried block stays over the player's head while the player stands, and after the player moves through
/// entities, which stands in for how a phase moves the player. It also times how long Godot takes to rebuild a joint
/// when its node A changes. Run it with <c>--probe=carry-checks</c>, which loads <c>TestRoomLibrary.Carrying</c>.
/// </summary>
/// <remarks>
/// The probe runs the player 2.5 tiles right, then stands it still for 600 ticks, and prints the block's movement
/// relative to the player. It then moves the player 3 tiles through entities and prints the result. Next it places the
/// stacked block on a spare walker, frees the walker after 120 ticks, and watches the stacked block for 60 ticks. Last,
/// it times 1000 node A changes, each of which rebuilds a joint. The probe is done after the timing. The carried block
/// is the highest block in the room, and the stacked block is the middle one.
/// </remarks>
public sealed class CarryChecksProbe : IProbe
{
    private const int SettleTicks = 120;
    private const float RunDistance = 2.5f;
    private const int StillTicks = 600;
    private const int MoveTicks = 60;
    private const int SpareTicks = 120;
    private const int FreedTicks = 60;
    private const int Rebuilds = 1000;

    private readonly WalkerEntity _player;
    private readonly Entity _carried;
    private readonly Entity _stacked;
    private WalkerEntity? _spare;
    private int _tick;
    private int _phaseStart;
    private int _phase;
    private float _runStart;
    private float _stillPlayerX;
    private float _stillBlockOffset;
    private float _fastestStill;

    /// <summary>Supply the player, the carried block and the stacked block from the Carrying room.</summary>
    public CarryChecksProbe(WalkerEntity player, Entity carried, Entity stacked)
    {
        _player = player;
        _carried = carried;
        _stacked = stacked;
    }

    public bool Done { get; private set; }

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt)
    {
        int t = _tick++ - _phaseStart;
        // The phases run in order: settle; run until the player stops; stand still for 600 ticks, then move the player
        // through entities; watch the block for 60 ticks, then put the stacked block on a spare walker; wait 120 ticks,
        // then free the walker; watch the block for 60 ticks, then time the joint.
        switch (_phase)
        {
            case 0:
                if (t == SettleTicks)
                {
                    _runStart = _player.Position.X;
                    Next();
                }
                break;
            case 1:
                Input = new PlayerInput(_player.Position.X - _runStart < RunDistance ? 1 : 0, 0, false);
                if (Input.XAxis == 0 && MathF.Abs(_player.LinearVelocity.X) < 0.001f)
                {
                    _stillPlayerX = _player.Position.X;
                    _stillBlockOffset = _carried.Position.X - _player.Position.X;
                    Next();
                }
                break;
            case 2:
                _fastestStill = MathF.Max(_fastestStill,
                    MathF.Max(MathF.Abs(_player.LinearVelocity.X), MathF.Abs(_carried.LinearVelocity.X)));
                if (t < 10 || t % 60 == 0)
                {
                    GD.Print($"    still, tick {t,3}: player vx {_player.LinearVelocity.X:F4}; block {_carried.Position.X - _player.Position.X - _stillBlockOffset:F4} over the head, "
                        + $"vx {_carried.LinearVelocity.X:F4} rot {_carried.Rotation.Z:F4}");
                }
                if (t == StillTicks)
                {
                    GD.Print($"  standing still for {StillTicks} ticks after a stop: player moved {_player.Position.X - _stillPlayerX:F5} tiles, "
                        + $"block moved {_carried.Position.X - _player.Position.X - _stillBlockOffset:F5} over the head, "
                        + $"fastest {_fastestStill:F5} tiles per second");
                    // A sudden move of the player 3 tiles through entities, as a phase does, to check that the block
                    // stays over the head.
                    _player.MoveThroughEntities(_player.Position + new Vector3(3, 0, 0));
                    GD.Print($"  moved the player 3 tiles through entities, block {_carried.Position.X - _player.Position.X:F3} over it");
                    Next();
                }
                break;
            case 3:
                if (t < 6 || t % 10 == 0)
                {
                    GD.Print($"    tick {t,2}: player x {_player.Position.X:F3} vx {_player.LinearVelocity.X:F3}; block dx {_carried.Position.X - _player.Position.X:F3} "
                        + $"vx {_carried.LinearVelocity.X:F3} vy {_carried.LinearVelocity.Y:F3} rot {_carried.Rotation.Z:F3} on {(_carried.Support == _player ? "player" : _carried.OnGround ? "other" : "air")}");
                }
                if (t == MoveTicks)
                {
                    // A spare walker, placed away from the player, to hold the stacked block. It has no controller, and
                    // the room doesn't step it, so it stays put under the block.
                    _spare = new WalkerEntity("robot", BodyTuning.Robot, new Node3D()) { Position = new Vector3(30, 1 + BodyTuning.Robot.HalfSize.Y, 0) };
                    _player.GetParent().AddChild(_spare);
                    _stacked.Position = _spare.Position + new Vector3(0, _spare.HalfSize.Y + _stacked.HalfSize.Y + 0.05f, 0);
                    _stacked.Rotation = Vector3.Zero;
                    _stacked.LinearVelocity = Vector3.Zero;
                    _stacked.AngularVelocity = Vector3.Zero;
                    Next();
                }
                break;
            case 4:
                if (t == SpareTicks)
                {
                    GD.Print($"  block on the spare walker: on {(_stacked.Support == _spare ? "it" : "something else")}, friction {_stacked.PhysicsMaterialOverride.Friction:F1}; freeing the walker");
                    _spare!.QueueFree();
                    Next();
                }
                break;
            case 5:
                if (t < 4 || t % 10 == 0)
                {
                    GD.Print($"    tick {t,2}: block y {_stacked.Position.Y:F3} vy {_stacked.LinearVelocity.Y:F3} on {(_stacked.OnGround ? _stacked.Support is null ? "tiles" : "entity" : "air")}, friction {_stacked.PhysicsMaterialOverride.Friction:F1}");
                }
                if (t == FreedTicks)
                {
                    TimeRebuilds();
                    Done = true;
                }
                break;
        }
    }

    private void Next()
    {
        _phase++;
        _phaseStart = _tick;
    }

    /// <summary>
    /// Times how long Godot takes to rebuild a joint when its node A changes. It makes 1000 changes on a temporary
    /// joint that it adds to the stacked block, and prints the average time for each.
    /// </summary>
    private void TimeRebuilds()
    {
        var joint = new Generic6DofJoint3D { ExcludeNodesFromCollision = false };
        _stacked.AddChild(joint);
        joint.NodeB = new NodePath("..");
        NodePath toPlayer = joint.GetPathTo(_player);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < Rebuilds; i++)
        {
            // Alternates node A between the path to the player and an empty path, so that each assignment changes the
            // value.
            joint.NodeA = i % 2 == 0 ? toPlayer : new NodePath();
        }
        watch.Stop();
        GD.Print($"  {Rebuilds} rebuilds of a joint by changing its node A: {watch.Elapsed.TotalMilliseconds * 1000 / Rebuilds:F1} microseconds each");
        joint.QueueFree();
    }
}
