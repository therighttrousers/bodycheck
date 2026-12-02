using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures what happens when the player jumps at a wall corner: whether it is pushed away from the wall, how far, and
/// how high it jumps. Run it with <c>--probe=corner</c> to jump without pushing, or with <c>--probe=corner-hold</c> to
/// keep pushing right after the jump starts. Both load <c>TestRoomLibrary.Corner</c>.
/// </summary>
/// <remarks>
/// The player stands for 30 ticks, then runs right into the wall until tick 120. There it jumps, and it holds the jump
/// for 40 ticks. The probe prints where the player stops at the wall, each new maximum of its leftward speed, and a
/// final line. "Right edge past its face" is how far the right edge lies beyond the wall's face, in tiles. Zero means
/// the edge sits on the face, and a negative value means it stops short of the face.
/// </remarks>
public sealed class CornerProbe : IProbe
{
    private const int JumpTick = 120;
    private const int EndTick = 240;

    /// <summary>The x coordinate of the wall's left face, the one the player runs into, in tiles.</summary>
    private const float WallFace = 9;

    private readonly Entity _body;
    private readonly bool _holdRight;
    private int _tick;

    private float _restX;
    private float _apex;
    private float _minX = float.MaxValue;
    private float _maxLeftSpeed;

    /// <summary>Creates the probe. Pass <c>true</c> to keep pushing right after the jump starts.</summary>
    public CornerProbe(Entity body, bool holdRight)
    {
        _body = body;
        _holdRight = holdRight;
    }

    public bool Done => _tick > EndTick;

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt) => Input = NextInput();

    private PlayerInput NextInput()
    {
        int t = _tick++;
        Vector3 p = _body.Position;
        Vector3 v = _body.LinearVelocity;

        // Stand for 30 ticks, then run right into the wall until the jump.
        if (t < JumpTick)
        {
            return new PlayerInput(t < 30 ? 0 : 1, 0, false);
        }

        if (t == JumpTick)
        {
            _restX = p.X;
            GD.Print($"  stopped at the wall: right edge {p.X + _body.HalfSize.X - WallFace:F4} past its face, contacts {_body.Contacts}");
        }

        _apex = Mathf.Max(_apex, p.Y);
        _minX = Mathf.Min(_minX, p.X);
        if (-v.X > _maxLeftSpeed)
        {
            _maxLeftSpeed = -v.X;
            GD.Print($"  tick {t - JumpTick}: pushed left, vx {v.X:F3}, vy {v.Y:F3}, "
                + $"bottom {p.Y - _body.HalfSize.Y:F3}, right edge {p.X + _body.HalfSize.X - WallFace:F4} past the face");
        }

        // The floor's top is at y = 1, so this is the apex's height above the floor.
        if (t == EndTick)
        {
            GD.Print($"  apex {_apex - _body.HalfSize.Y - 1:F3} tiles above the floor; moved left by at most {_restX - _minX:F4}; "
                + $"ends at x {p.X:F4}, bottom {p.Y - _body.HalfSize.Y:F3}");
        }
        return new PlayerInput(_holdRight ? 1 : 0, 0, t < JumpTick + 40);
    }
}
