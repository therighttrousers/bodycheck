using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures the player's ordinary movement in the Seams room: jump height and air time, running speed, and how speed
/// changes at the start of a jump and on a reversal. Run it with <c>--probe=player</c>.
/// </summary>
/// <remarks>
/// The probe prints a line for each of two jumps: one while pushing into a wall, and one beside a wall with no push.
/// Each line gives the apex above the starting height, the
/// ticks in the air, and the final height above the floor, in tiles. The probe then prints the speed after 90 ticks of
/// running, and one line per tick for six ticks of a jump at top speed and six ticks of a reversal. It is done after
/// about 520 ticks.
/// </remarks>
public sealed class PlayerProbe : IProbe
{
    private static readonly PlayerInput Idle = new(0, 0, false);
    private static readonly PlayerInput Left = new(-1, 0, false);
    private static readonly PlayerInput Right = new(1, 0, false);

    private readonly Entity _body;
    private int _tick;

    private float _restY;
    private float _apex;
    private int _airTicks;

    public PlayerProbe(Entity body)
    {
        _body = body;
    }

    public bool Done => _tick > 520;

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt) => Input = NextInput();

    private PlayerInput NextInput()
    {
        // The script, by tick: stand for 30, walk left until 60, jump into the wall until 180, jump with no direction
        // held until 300, run right until 390, jump at top speed until 396, stand until 450, run right until 510, and
        // reverse until 516.
        int t = _tick++;
        Vector3 v = _body.LinearVelocity;
        Vector3 p = _body.Position;

        if (t < 60)
        {
            return t < 30 ? Idle : Left;
        }
        if (t < 180)
        {
            TrackJump(t, 60, "jump pushing into a wall");
            return new PlayerInput(-1, 0, t == 60);
        }

        if (t < 300)
        {
            TrackJump(t, 180, "jump beside a wall, no push");
            return new PlayerInput(0, 0, t == 180);
        }

        if (t < 390)
        {
            if (t == 389)
            {
                GD.Print($"  running: speed after 90 ticks {v.X:F3}");
            }
            return Right;
        }
        if (t < 396)
        {
            GD.Print($"  jump at top speed, tick {t - 390}: vx {v.X:F3}, vy {v.Y:F3}, on ground {_body.OnGround}");
            return new PlayerInput(1, 0, t == 390);
        }
        if (t < 450)
        {
            return Idle;
        }

        if (t < 510)
        {
            return Right;
        }
        if (t < 516)
        {
            GD.Print($"  reversing, tick {t - 510}: vx {v.X:F3}");
            return Left;
        }
        return Idle;
    }

    /// <summary>
    /// Tracks a jump that starts at tick <paramref name="start"/>, and prints its results 119 ticks later.
    /// </summary>
    private void TrackJump(int t, int start, string name)
    {
        if (t == start)
        {
            _restY = _body.Position.Y;
            _apex = _restY;
            _airTicks = 0;
            return;
        }

        _apex = Mathf.Max(_apex, _body.Position.Y);
        if (!_body.OnGround)
        {
            _airTicks++;
        }
        if (t == start + 119)
        {
            GD.Print($"  {name}: apex {_apex - _restY:F3} tiles, {_airTicks} ticks in the air, "
                + $"ends {_body.Position.Y - _restY:F3} above the floor");
        }
    }
}
