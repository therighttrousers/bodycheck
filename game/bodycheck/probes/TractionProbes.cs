using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures the horizontal speed the player keeps when it lands from a jump, first while it holds the run, and then
/// after it has been idle since take-off. Run it with <c>--probe=landing</c>, which loads <c>TestRoomLibrary.Seams</c>.
/// </summary>
/// <remarks>
/// Each round runs right for 70 ticks and then jumps. The first round holds right during the jump. The second round
/// holds no direction, and it starts 60 ticks after the first round ends. Each round prints the speed on the last tick
/// in the air, and then the speeds on the first five ticks on the ground.
/// </remarks>
public sealed class LandingProbe : IProbe
{
    private const int RunTicks = 70;

    private readonly Entity _body;
    private readonly List<float> _speeds = [];
    private int _tick;
    private int _phaseStart;
    private bool _second;
    private bool _wasInAir;
    private float _lastAirSpeed;

    public LandingProbe(Entity body)
    {
        _body = body;
    }

    public bool Done { get; private set; }

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt)
    {
        int t = _tick++ - _phaseStart;
        float vx = _body.LinearVelocity.X;
        if (t < RunTicks)
        {
            Input = new PlayerInput(t < 0 ? 0 : 1, 0, false);
            return;
        }

        float held = _second ? 0 : 1;
        Input = new PlayerInput(held, 0, t == RunTicks);
        if (!_body.OnGround)
        {
            _wasInAir = true;
            _lastAirSpeed = vx;
        }
        else if (_wasInAir)
        {
            _speeds.Add(vx);
            if (_speeds.Count == 5)
            {
                GD.Print($"  landing, {(_second ? "idle since take-off" : "holding the run")}: vx {_lastAirSpeed:F3} in the air, "
                    + $"then {string.Join(", ", _speeds.ConvertAll(s => s.ToString("F3")))}");
                _speeds.Clear();
                _wasInAir = false;
                Done = _second;
                _second = true;

                _phaseStart = _tick + 60;
            }
        }
    }
}

/// <summary>
/// Measures how far a robot pushes a standing player, and how far the two bodies overlap. Run it with
/// <c>--probe=push</c>, which loads <c>TestRoomLibrary.RobotPush</c>.
/// </summary>
/// <remarks>
/// The player receives no input for 600 ticks, while the robot moves under its own controller. The overlap is how far
/// the robot's right edge lies past the player's left edge, in tiles, so a positive overlap means the bodies overlap.
/// The probe prints the tick on which the robot first touches the player, then four ticks of speeds and overlap. At the
/// end it prints how far the player moved from its start, at most, and the largest overlap.
/// </remarks>
public sealed class PushProbe : IProbe
{
    private const int Ticks = 600;

    private readonly Entity _player;
    private readonly Entity _robot;
    private readonly float _playerStartX;
    private int _tick;
    private float _largestOverlap;
    private float _largestMove;
    private int _firstTouch = -1;

    public PushProbe(Entity player, Entity robot)
    {
        _player = player;
        _robot = robot;
        _playerStartX = player.Position.X;
    }

    public bool Done => _tick > Ticks;

    public void Tick(float gameDt)
    {
        int t = _tick++;
        float overlap = _robot.Position.X + _robot.HalfSize.X - (_player.Position.X - _player.HalfSize.X);
        _largestOverlap = Mathf.Max(_largestOverlap, overlap);
        _largestMove = Mathf.Max(_largestMove, Mathf.Abs(_player.Position.X - _playerStartX));
        // The robot has touched the player when the bodies are within a thousandth of a tile of overlapping.
        if (_firstTouch < 0 && overlap > -0.001f)
        {
            _firstTouch = t;
            GD.Print($"  robot reaches the player at tick {t}, at vx {_robot.LinearVelocity.X:F3}");
        }
        if (_firstTouch >= 0 && t <= _firstTouch + 3)
        {
            GD.Print($"    tick {t - _firstTouch}: robot vx {_robot.LinearVelocity.X:F3}, player vx {_player.LinearVelocity.X:F3}, "
                + $"overlap {overlap:F4}");
        }
        if (t == Ticks)
        {
            GD.Print($"  after {Ticks} ticks: player moved {_player.Position.X - _playerStartX:F4} tiles (at most {_largestMove:F4}), "
                + $"largest overlap {_largestOverlap:F4}");
        }
    }
}

/// <summary>
/// Traces the player's speed, and what it stands on, as it runs right off a robot. Run it with <c>--probe=run-off</c>,
/// which loads <c>TestRoomLibrary.RobotRiding</c>.
/// </summary>
/// <remarks>
/// The player lands on a patrolling robot during the 120-tick stand, then runs right for 50 ticks, off the robot's
/// front and onto tiles. So what the player stands on changes from the robot, to air, to tiles. The probe prints one
/// line per tick. Each line gives the player's velocity, what the player stands on (<c>air</c>, <c>tiles</c> or
/// <c>robot</c>), and the robot's horizontal velocity.
/// </remarks>
public sealed class RunOffProbe : IProbe
{
    private const int SettleTicks = 120;
    private const int TraceTicks = 50;

    private readonly Entity _player;
    private readonly Entity _robot;
    private int _tick;

    public RunOffProbe(Entity player, Entity robot)
    {
        _player = player;
        _robot = robot;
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

        // Run right for the whole trace, so the player runs off the robot.
        Input = new PlayerInput(1, 0, false);
        string ground = !_player.OnGround ? "air" : _player.Support is null ? "tiles" : "robot";
        GD.Print($"  tick {t,2}: player vx {_player.LinearVelocity.X,7:F3} vy {_player.LinearVelocity.Y,7:F3} on {ground,-5} "
            + $"robot vx {_robot.LinearVelocity.X,7:F3}");
    }
}

/// <summary>
/// Measures the player's speed around a landing, when jump is pressed while it falls. The buffered press makes the
/// player jump again at once on landing. Run it with <c>--probe=buffered-landing</c>, which loads
/// <c>TestRoomLibrary.Seams</c>.
/// </summary>
/// <remarks>
/// Like <see cref="LandingProbe"/>, it runs two rounds 60 ticks apart. The first round holds right during the jump, and
/// the second holds no direction. Each round runs right for 70 ticks and then jumps. While the player falls, the probe
/// presses jump on every other tick. The probe prints the speed on the last tick in the air, and then the velocity and
/// ground state on each of the first four ticks after the landing.
/// </remarks>
public sealed class BufferedLandingProbe : IProbe
{
    private const int RunTicks = 70;

    private readonly Entity _body;
    private int _tick;
    private int _phaseStart;
    private bool _second;
    private bool _wasInAir;
    // Ticks since the landing, or -1 before the landing.
    private int _afterLanding = -1;
    private float _lastAirSpeed;

    public BufferedLandingProbe(Entity body)
    {
        _body = body;
    }

    public bool Done { get; private set; }

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt)
    {
        int t = _tick++ - _phaseStart;
        if (t < RunTicks)
        {
            Input = new PlayerInput(t < 0 ? 0 : 1, 0, false);
            return;
        }

        float held = _second ? 0 : 1;
        // Press jump on every other tick while falling, so that a press is buffered for the landing.
        bool falling = !_body.OnGround && _body.LinearVelocity.Y < 0;
        Input = new PlayerInput(held, 0, t == RunTicks || (falling && t % 2 == 0));
        if (_afterLanding < 0)
        {
            if (!_body.OnGround)
            {
                _wasInAir = true;
                _lastAirSpeed = _body.LinearVelocity.X;
            }
            else if (_wasInAir)
            {
                _afterLanding = 0;
                GD.Print($"  {(_second ? "idle since take-off" : "holding the run")}: vx {_lastAirSpeed:F3} on the last tick in the air");
            }
            return;
        }

        GD.Print($"    tick {_afterLanding} after landing: vx {_body.LinearVelocity.X:F3} vy {_body.LinearVelocity.Y:F3} on ground {_body.OnGround}");
        if (++_afterLanding == 4)
        {
            Done = _second;
            _second = true;
            _wasInAir = false;
            _afterLanding = -1;
            _phaseStart = _tick + 60;
        }
    }
}
