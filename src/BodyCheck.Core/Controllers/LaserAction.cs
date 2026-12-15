using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="LaserAction"/> is tuned. Supply functions that read the current features. Each is called whenever
/// its value is used, so a change takes effect at once.
/// </summary>
public sealed record LaserTuning
{
    /// <summary>How far the laser reaches, in tiles. Should be positive.</summary>
    public required Func<float> Range { get; init; }
    /// <summary>
    /// The steepest angle, in degrees above or below the horizontal, at which the laser sees a target.
    /// </summary>
    public required Func<float> MaxElevation { get; init; }
    /// <summary>How long, in game seconds, the laser needs to aim at a seen target.</summary>
    public required Func<float> AimTime { get; init; }
    /// <summary>How long, in game seconds, the laser stays locked on its target before it fires.</summary>
    public required Func<float> LockTime { get; init; }
    /// <summary>How long, in game seconds, the laser fires.</summary>
    public required Func<float> FireTime { get; init; }
    /// <summary>How long, in game seconds, the laser waits after it turns off before it can aim again.</summary>
    public required Func<float> CooldownTime { get; init; }
    /// <summary>How long, in game seconds, the laser continues aiming after it loses sight of its target.</summary>
    public required Func<float> LoseTime { get; init; }
    /// <summary>How long, in game seconds, the laser stays on while its entity is in the air.</summary>
    public required Func<float> AirTime { get; init; }

    /// <summary>The tuning for a robot's laser, read from the robot's features.</summary>
    public static LaserTuning Robot { get; } = new()
    {
        Range = () => Features.Current.RobotLaserRange,
        MaxElevation = () => Features.Current.RobotLaserMaxElevation,
        AimTime = () => Features.Current.RobotLaserAimTime,
        LockTime = () => Features.Current.RobotLaserLockTime,
        FireTime = () => Features.Current.RobotLaserFireTime,
        CooldownTime = () => Features.Current.RobotLaserCooldownTime,
        LoseTime = () => Features.Current.RobotLaserLoseTime,
        AirTime = () => Features.Current.RobotLaserAirTime,
    };
}

/// <summary>
/// Runs a laser through its stages: it aims at a target it sees, locks on, fires, and then cools down. Call
/// <see cref="Apply"/> once per step. The laser starts aiming only while the entity is on the ground, and turns off
/// after <see cref="LaserTuning.AirTime"/> in the air. The entity casts the laser's rays. See
/// docs/designs/characters.md.
/// </summary>
public sealed class LaserAction(Entity entity, LaserTuning tuning)
{
    private const PhysicsLayer Blockers = PhysicsLayer.DefaultCollisionMask;

    private float _time;
    private float _lostTime;
    private float _airTime;
    private Vector3 _aim;

    /// <summary>The laser's current stage.</summary>
    public LaserStage Stage { get; private set; } = LaserStage.Off;

    /// <summary>The target that the laser sees this step, or null when it sees none.</summary>
    public Entity? Seen { get; private set; }

    /// <summary>
    /// Advances the laser by one step and returns the laser to draw. Supply the laser's origin, the facing (-1 for
    /// left, 1 for right, or 0 when the entity faces the camera and sees both ways), the current target or null, and
    /// the game delta time. The beam stops at the first thing in <see cref="PhysicsLayer.DefaultCollisionMask"/> that
    /// it hits, including entities such as the player, not only walls, and the returned laser names the entity it hits.
    /// When the laser is off, the returned laser starts and ends at the origin, and hits nothing.
    /// </summary>
    public Laser Apply(Vector3 origin, float facing, Entity? target, float gameDt)
    {
        Seen = target is not null && Sees(origin, facing, target) ? target : null;

        // While off, the time counts down the cooldown. While on, it counts up the time in the current stage.
        _time = Stage == LaserStage.Off ? MathF.Max(_time - gameDt, 0) : _time + gameDt;
        switch (Stage)
        {
            // The laser starts aiming only after the cooldown, and only on the ground.
            case LaserStage.Off when _time <= 0 && Seen is not null && entity.OnGround:
                Stage = LaserStage.Aiming;
                _time = 0;
                _lostTime = 0;
                _airTime = 0;
                break;

            case LaserStage.Aiming:
                // Turn off after losing sight of the target for LoseTime.
                _lostTime = Seen is null ? _lostTime + gameDt : 0;
                if (_lostTime >= tuning.LoseTime())
                {
                    Stage = LaserStage.Off;
                    _time = tuning.CooldownTime();
                }
                else if (_time >= tuning.AimTime())
                {
                    Stage = LaserStage.Locked;
                    _time = 0;
                }
                break;

            case LaserStage.Locked when _time >= tuning.LockTime():
                Stage = LaserStage.Firing;
                _time = 0;
                break;

            case LaserStage.Firing when _time >= tuning.FireTime():
                Stage = LaserStage.Off;
                _time = tuning.CooldownTime();
                break;
        }

        // The laser turns off after AirTime in the air, at any stage. An entity can be phased through or thrown, and it
        // can be carried or pushed along while it shoots, which moves the beam.
        if (Stage != LaserStage.Off)
        {
            _airTime = entity.OnGround ? 0 : _airTime + gameDt;
            if (_airTime >= tuning.AirTime())
            {
                Stage = LaserStage.Off;
                _time = tuning.CooldownTime();
            }
        }

        // While aiming, the beam follows the target, even through a moment when the target isn't seen. Once locked, the
        // aim is fixed.
        if (Stage == LaserStage.Aiming && target is not null)
        {
            _aim = (target.Position - origin).Normalized();
        }

        if (Stage == LaserStage.Off)
        {
            return new Laser(LaserStage.Off, 0, origin, origin, null);
        }
        Vector3 end = origin + tuning.Range() * _aim;
        Entity? hitEntity = null;
        if (entity.CastRay(origin, end, Blockers) is (Vector3 hit, GodotObject collider))
        {
            end = hit;
            hitEntity = collider as Entity;
        }
        return new Laser(Stage, _time / StageDuration(Stage), origin, end, hitEntity);
    }

    private float StageDuration(LaserStage stage)
    {
        return stage switch
        {
            LaserStage.Off => float.PositiveInfinity,
            LaserStage.Aiming => tuning.AimTime(),
            LaserStage.Locked => tuning.LockTime(),
            LaserStage.Firing => tuning.FireTime(),
        };
    }

    /// <summary>
    /// Returns whether the origin sees the target: the target is ahead of the origin, within range and elevation, and
    /// the ray to it hits the target first. Anything in the blockers hides the target.
    /// </summary>
    private bool Sees(Vector3 origin, float facing, Entity target)
    {
        Vector3 toTarget = target.Position - origin;
        // A facing of zero means that the side the target is on decides which way is ahead.
        float ahead = toTarget.X * (facing == 0 ? Math.Sign(toTarget.X) : facing);
        if (ahead <= 0
            || MathF.Abs(toTarget.Y) > ahead * MathF.Tan(Mathf.DegToRad(tuning.MaxElevation()))
            || toTarget.Length() > tuning.Range())
        {
            return false;
        }
        return entity.CastRay(origin, target.Position, Blockers) is (_, GodotObject collider) && collider == target;
    }
}
