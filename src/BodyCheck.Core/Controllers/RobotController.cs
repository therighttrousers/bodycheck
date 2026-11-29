using BodyCheck.Core.Entities;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Drives a robot: it patrols, and when it sees the player, it aims and fires its laser. Call <see cref="Ready"/>
/// once, and then <see cref="Apply"/> once per step.
/// </summary>
public sealed class RobotController(RobotEntity entity) : IController<RobotEntity>
{
    private IWorldView _world = null!;

    // The facing: -1 for left, 1 for right, or 0 toward the camera. It is 0 while the robot is in the air or
    // overheated, when it looks both ways.
    private float _facing = 1;
    private readonly PatrolBehaviour _patrol = new(entity, PatrolTuning.Robot);
    private readonly RunAction _run = new(entity, RunTuning.Robot);
    private readonly LaserAction _laser = new(entity, LaserTuning.Robot);

    /// <summary>The robot that this controller drives.</summary>
    public RobotEntity Entity => entity;

    /// <summary>
    /// Sets the world that the robot reads the player from. Call this once, before <see cref="Apply"/>.
    /// </summary>
    public void Ready(IWorldView world) => _world = world;

    /// <summary>
    /// Aims and fires the laser, patrols or turns to face the target, and runs the robot. Call this once per step, with
    /// the game delta time.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        // The laser updates first, so that the patrol and the facing below use its current target.
        entity.Laser = _laser.Apply(entity.LaserOrigin(_facing), _facing, _world.Player, gameDt);
        bool shooting = _laser.Stage != LaserStage.Off;

        // The robot stops patrolling while it sees the player or while its laser is on.
        bool patrols = _laser.Seen is null && !shooting;
        (float move, _facing) = _patrol.Apply(patrols, _facing, gameDt);

        // Stop turning once the beam locks, so that the robot faces the way it fires. The laser's aim is fixed once
        // locked, whatever the facing.
        if (_laser.Seen is Entity seen && _laser.Stage is not (LaserStage.Locked or LaserStage.Firing))
        {
            _facing = Math.Sign(seen.Position.X - entity.Position.X);
        }

        // The run's slip is ignored on purpose: robots don't slip, so their friction is their own all the time.
        _run.Apply(move, grounded: entity.OnGround, jumps: false, gameDt);

        entity.IsGrounded = entity.OnGround;
        entity.IsMoving = move != 0;
        entity.Facing = _facing;
    }
}
