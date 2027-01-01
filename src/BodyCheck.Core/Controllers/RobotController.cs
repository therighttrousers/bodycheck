using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Drives a robot. What it does depends on the game state's <see cref="RobotDisposition"/>. A robot that is asleep
/// stays in the background strip. When it wakes, it moves to the foreground strip and patrols. If robots attack, it
/// aims and fires its laser when it sees the player. While it takes part in a cutscene, such as a dialogue, it stands
/// still, faces the player, and doesn't attack.
/// </summary>
public sealed class RobotController(RobotEntity entity) : IController<RobotEntity>
{
    // A robot sleeps in the background strip. It stands up, then walks forward into the foreground strip. The durations
    // were chosen by eye to suit the animations.
    private static readonly WakeTuning WakeTuning = new()
    {
        WakingDuration = 1,
        MovingDuration = 1,
        AsleepZ = Constants.BackgroundZ,
        AwakeZ = 0,
    };

    private IWorldView _world = null!;

    // The facing: -1 for left, 1 for right, or 0 toward the camera. It is 0 while the robot is in the air or
    // overheated, when it looks both ways, and while it wakes. A sleeping robot's is anywhere from -1 to 1.
    private float _facing;
    private readonly WakeAction _wakeAction = new(entity, WakeTuning);
    private readonly PatrolBehaviour _patrol = new(entity, PatrolTuning.Robot);
    private readonly RunAction _run = new(entity, RunTuning.Robot);
    private readonly LaserAction _laser = new(entity, LaserTuning.Robot);

    /// <summary>The robot that this controller drives.</summary>
    public RobotEntity Entity => entity;

    /// <summary>
    /// Sets the world that the robot reads the game state and the player from, and puts the robot in its place, asleep
    /// or awake. A sleeping robot's facing is random, so that robots don't look alike, but it depends only on where the
    /// robot is, so that it is the same each time the world is built.
    /// </summary>
    public void Ready(IWorldView world)
    {
        _world = world;
        bool awake = _world.GameState.Facility.RobotDisposition >= RobotDisposition.Awake;
        _facing = awake
            ? PatrolBehaviour.ArbitraryFirstMove
            : new Rand($"Robot.Facing,{(int)Entity.Position.X},{(int)Entity.Position.Y}").NextFloat() * 2 - 1;
        var wakeState = _wakeAction.SetWakeState(awake);
        SetAnimationProperties(wakeState, move: 0);
        // There are no contacts before the first tick, and without this an awake robot would start in its falling pose.
        entity.IsGrounded = true;
    }

    /// <summary>
    /// Sleeps or wakes, aims and fires the laser, patrols or turns to face the target, and runs the robot. Call this
    /// once per step, with the game delta time.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        var disposition = _world.GameState.Facility.RobotDisposition;
        bool awake = disposition >= RobotDisposition.Awake;

        var wakeState = _wakeAction.Apply(awake, gameDt, defer);

        if (wakeState is WakeState.Waking or WakeState.Moving)
        {
            _facing = 0;
        }

        bool participates = wakeState == WakeState.Awake && _world.IsCutsceneParticipant(entity);

        // The laser updates first, so that the patrol and the facing below use its current target. It updates even when
        // the robot doesn't attack, with no target, so that a robot that stops attacking doesn't leave its laser on.
        bool attacks = wakeState == WakeState.Awake && disposition >= RobotDisposition.Attacking && !participates;
        entity.Laser = _laser.Apply(entity.LaserOrigin(_facing), _facing, attacks ? _world.Player : null, gameDt);
        bool shooting = _laser.Stage != LaserStage.Off;

        // The robot stops patrolling while it sees the player, while its laser is on, or during its cutscene.
        bool patrols = wakeState == WakeState.Awake && _laser.Seen is null && !shooting && !participates;

        (float move, _facing) = _patrol.Apply(patrols, _facing, gameDt);

        // Stop turning once the beam locks, so that the robot faces the way it fires. The laser's aim is fixed once
        // locked, whatever the facing.
        if (_laser.Seen is Entity seen && _laser.Stage is not (LaserStage.Locked or LaserStage.Firing))
        {
            _facing = Math.Sign(seen.Position.X - entity.Position.X);
        }

        // The run's slip is ignored on purpose: robots don't slip, so their friction is their own all the time.
        _run.Apply(move, grounded: entity.OnGround, jumps: false, gameDt);

        SetAnimationProperties(wakeState, move);
        // Only the facing that shows changes, so that the robot goes on patrolling the way it was going, rather than
        // into the player. A laser that was already on when the cutscene started is left to finish the way it points.
        if (participates && !shooting)
        {
            entity.Facing = 0.5f * Math.Sign(_world.Player.Position.X - entity.Position.X);
        }
    }

    private void SetAnimationProperties(WakeState wakeState, float move)
    {
        entity.WakeState = wakeState;
        entity.IsGrounded = entity.OnGround;
        entity.IsMoving = move != 0;
        entity.Facing = _facing;
    }
}
