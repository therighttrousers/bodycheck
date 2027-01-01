using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="PatrolBehaviour"/> is tuned. Supply functions that read the current features. Each is called
/// whenever its value is used, so a change takes effect at once.
/// </summary>
public sealed record PatrolTuning
{
    /// <summary>
    /// The speed, in the patrol direction, below which the robot is slow. It counts as stalled when it stays below
    /// this speed for <see cref="StallTime"/>.
    /// </summary>
    public required Func<float> StallSpeed { get; init; }
    /// <summary>How long, in game seconds, the robot must stay below the stall speed to count as stalled.</summary>
    public required Func<float> StallTime { get; init; }
    /// <summary>The stall heat that each stall adds.</summary>
    public required Func<float> StallHeat { get; init; }
    /// <summary>The stall heat at which the robot stops patrolling and stands still.</summary>
    public required Func<float> StallMaxHeat { get; init; }
    /// <summary>The stall heat lost per game second, which lets the robot patrol again.</summary>
    public required Func<float> StallCooldownRate { get; init; }

    /// <summary>The tuning for a robot's patrol, read from the robot's features.</summary>
    public static PatrolTuning Robot { get; } = new()
    {
        StallSpeed = () => Features.Current.RobotStallSpeed,
        StallTime = () => Features.Current.RobotStallTime,
        StallHeat = () => Features.Current.RobotStallHeat,
        StallMaxHeat = () => Features.Current.RobotStallMaxHeat,
        StallCooldownRate = () => Features.Current.RobotStallCooldownRate,
    };
}

/// <summary>
/// The move and facing that a patrol asks for in one step. Move is between -1 and 1. Facing is from -1 for
/// left to 1 for right, and 0 is toward the camera.
/// </summary>
public readonly record struct PatrolIntent(float Move, float Facing);

/// <summary>
/// Works out how a robot patrols on the ground. It reads its walker, and returns a <see cref="PatrolIntent"/> for the
/// controller to act on. It turns only when stalled, which walls and ledges cause. After repeated stalls, the robot
/// stops until its stall heat cools. Call <see cref="Apply"/> once per step.
/// </summary>
public sealed class PatrolBehaviour(WalkerEntity entity, PatrolTuning tuning)
{
    /// <summary>
    /// The first move when the robot has no facing and no wall to turn from, so that the robot starts moving right.
    /// </summary>
    public const float ArbitraryFirstMove = 1;

    /// <summary>
    /// How far, in tiles, the floor must drop to count as a ledge. It is less than 1, so that a drop of one tile counts.
    /// </summary>
    private const float LedgeDrop = 0.5f;

    private float _move;
    private readonly StallDetector _stall = new(new StallTuning { MinSpeed = tuning.StallSpeed, MaxTime = tuning.StallTime });
    private readonly OverheatDetector _stallHeat = new(new OverheatTuning
    {
        HeatPerEvent = tuning.StallHeat,
        MaxHeat = tuning.StallMaxHeat,
        CooldownRate = tuning.StallCooldownRate,
    });

    /// <summary>
    /// Returns the move and facing for this step. Supply whether the robot should patrol, its current facing, and the
    /// game delta time. When it doesn't patrol, the robot stands still and retains the facing it is given, which is the
    /// facing it goes on in when it patrols again. Off the ground, or standing on another entity, it stands still
    /// facing the camera (facing 0). While overheated, it also faces the camera until it has cooled down. At a
    /// ledge, it stands still until it stalls. When it stalls, it turns around.
    /// </summary>
    public PatrolIntent Apply(bool patrols, float facing, float gameDt)
    {
        // Cool down even when not patrolling, so that the robot recovers while it is idle.
        _stallHeat.CoolDown(gameDt);

        if (!patrols)
        {
            _move = 0;
            _stall.Reset();
            return new PatrolIntent(0, facing);
        }

        if (!entity.OnGround || entity.Support is not null)
        {
            _move = 0;
            _stall.Reset();
            return new PatrolIntent(0, 0);
        }

        bool ledgeLeft = IsLedge(-1);
        bool ledgeRight = IsLedge(1);
        bool blockedLeft = ledgeLeft || entity.Contacts.HasFlag(Contacts.Left);
        bool blockedRight = ledgeRight || entity.Contacts.HasFlag(Contacts.Right);

        // Project the speed onto the patrol direction, so that moving against it counts as a stall.
        bool stalled = _stall.Update(entity.LinearVelocity.X * _move, gameDt);

        if (stalled)
        {
            _stallHeat.HeatUp();
        }

        if (_stallHeat.Overheated)
        {
            // Hold still while overheated, and restart the stall timer.
            facing = _move = 0;
            _stall.Reset();
        }
        else if (_move == 0)
        {
            // Start walking away from any wall or ledge, and keep the current facing when there is none.
            facing = _move = blockedLeft ? (blockedRight ? 0 : 1) : blockedRight ? -1 : facing != 0 ? facing : ArbitraryFirstMove;
            _stall.Reset();
        }
        else if (_move < 0 && stalled)
        {
            // Turn around after a stall. Stop when a wall or ledge is on the far side, since the robot can't turn there.
            facing = _move = blockedRight ? 0 : 1;
            _stall.Reset();
        }
        else if (_move > 0 && stalled)
        {
            facing = _move = blockedLeft ? 0 : -1;
            _stall.Reset();
        }

        // Stop at a ledge without changing the patrol direction, so that the robot stalls there as it does at a wall.
        bool ledgeAhead = _move < 0 ? ledgeLeft : _move > 0 && ledgeRight;
        return new PatrolIntent(ledgeAhead ? 0 : _move, facing);
    }

    /// <summary>
    /// Returns whether the tiles under the robot's edge drop away on the side that <paramref name="direction"/> points
    /// to: -1 for left, or 1 for right. Only tiles count as floor, because the robot doesn't patrol on anything else.
    /// </summary>
    private bool IsLedge(float direction)
    {
        Vector3 from = entity.Position + new Vector3(direction * entity.HalfSize.X, 0, 0);
        Vector3 to = from + (entity.HalfSize.Y + LedgeDrop) * Vector3.Down;
        return entity.CastRay(from, to, PhysicsLayer.Static) is null;
    }
}
