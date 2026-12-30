using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>The result of one step of <see cref="PhaseAction.Apply"/>.</summary>
public enum PhaseOutcome
{
    /// <summary>No phase is aiming, and none has just ended.</summary>
    Idle,

    /// <summary>The walker is aiming a phase. The aim may have begun on this step or earlier.</summary>
    Aiming,

    /// <summary>
    /// The aim was released with a direction, so the walker threw the phase this step. The bodies move after every
    /// entity has stepped.
    /// </summary>
    Phased,

    /// <summary>The player released the phase without a direction, so the aim was cancelled.</summary>
    Cancelled,
}

/// <summary>
/// How a <see cref="PhaseAction"/> is tuned. Supply functions that read the current features. Each is called whenever
/// its value is used, so a change takes effect at once.
/// </summary>
public sealed record PhaseTuning
{
    /// <summary>
    /// How far, in tiles, past the walker's own size a target can be and still be targeted. A phase leaves the target at
    /// the edge of this reach.
    /// </summary>
    public required Func<float> Reach { get; init; }
    /// <summary>
    /// How far, in tiles, the offset point sits from the walker in the direction held. The offset point only chooses
    /// among the entities in reach: the target is the one whose box is nearest it, so holding toward an entity favours
    /// it.
    /// </summary>
    public required Func<float> InputOffset { get; init; }
    /// <summary>
    /// The speed, in tiles per second, at which a phase throws the walker, whatever its velocity was before. The target
    /// is thrown with the opposite momentum.
    /// </summary>
    public required Func<float> Speed { get; init; }
    /// <summary>How long, in game seconds, the walker waits after a phase before aiming again.</summary>
    public required Func<float> ThrowCooldownTime { get; init; }
    /// <summary>How long, in game seconds, the walker waits after a cancelled aim before aiming again.</summary>
    public required Func<float> CancelCooldownTime { get; init; }

    /// <summary>The tuning for a player's phase, read from the player's features.</summary>
    public static PhaseTuning Player { get; } = new()
    {
        Reach = () => Features.Current.PlayerPhaseReach,
        InputOffset = () => Features.Current.PlayerPhaseInputOffset,
        Speed = () => Features.Current.PlayerPhaseSpeed,
        ThrowCooldownTime = () => Features.Current.PlayerPhaseThrowCooldownTime,
        CancelCooldownTime = () => Features.Current.PlayerPhaseCancelCooldownTime,
    };
}

/// <summary>
/// Lets a walker aim at a nearby entity, grab it, and phase it. The walker passes through the target: the two move
/// about their center of mass onto the line through it in the direction, the walker ahead and the target behind, and
/// are then thrown apart. Call <see cref="Apply"/> on each tick of play, and <see cref="ApplyPaused"/> on each paused
/// tick.
/// </summary>
public sealed class PhaseAction(WalkerEntity entity, PhaseTuning tuning)
{
    private float _cooldownLeft;

    /// <summary>
    /// Raised when a throw has moved the walker and the target, with their new positions, in that order. It is raised
    /// after every entity has stepped, on the tick of the throw.
    /// </summary>
    public event Action<Vector3, Vector3>? Thrown;

    /// <summary>The phase in progress, or null when the walker isn't aiming.</summary>
    public PhaseAim? Aim { get; private set; }

    /// <summary>
    /// Whether the aim was released while the game was paused. The next call to <see cref="Apply"/> throws or cancels
    /// it, with the direction held at the release.
    /// </summary>
    public bool AimReleased { get; private set; }

    /// <summary>
    /// Advances the phase by one tick of play and returns what happened. Supply whether the phase is held, as intent
    /// from the controller, and the direction held. The direction is one of the eight directions, as a unit vector in
    /// the plane of play, or zero for none. It may be a direction let go of just now; that leniency is the
    /// controller's. Supply the game delta time and the <paramref name="defer"/> that the entity steps use. Release the
    /// phase to throw or cancel the aim. An aim released while paused is thrown or cancelled here, whatever is held.
    /// </summary>
    public PhaseOutcome Apply(bool held, Vector3 direction, float gameDt, IDefer defer)
    {
        PhaseOutcome outcome = Step(held, direction, gameDt, defer);
        _cooldownLeft = Math.Max(0, _cooldownLeft - gameDt);
        return outcome;
    }

    /// <summary>
    /// Updates the aim on a paused tick, with the same intent as <see cref="Apply"/>. Nothing moves while paused, so
    /// this only aims. Releasing the phase ends the aim, which is thrown or cancelled on the next tick of play, as a
    /// release during play is, so that a phase has one path.
    /// </summary>
    public void ApplyPaused(bool held, Vector3 direction)
    {
        if (Aim is null || AimReleased)
        {
            return;
        }
        Aim.Direction = direction;
        AimReleased = !held;
    }

    /// <summary>
    /// Cancels the aim at once, as a release with no direction does, with the cancel's cooldown and cue. Does
    /// nothing when there is no aim. Use it when something outside the phase ends it, such as a hazard that moves the
    /// walker.
    /// </summary>
    public void Cancel()
    {
        if (Aim is null)
        {
            return;
        }
        _cooldownLeft = tuning.CancelCooldownTime();
        entity.RaiseCue(EntityCue.PhaseCancelled);
        Aim = null;
        AimReleased = false;
    }

    private PhaseOutcome Step(bool held, Vector3 direction, float gameDt, IDefer defer)
    {
        // Start aiming only when the button is held, the cooldown is over, and a target is in reach.
        if (Aim is null && held && _cooldownLeft <= 0 && TargetedEntity(direction) is Entity target)
        {
            Aim = new PhaseAim(
                player: entity,
                target: target,
                reachRadius: ReachRadius(),
                speed: tuning.Speed());

            entity.RaiseCue(EntityCue.PhaseBegan);
        }

        if (Aim is null)
        {
            return PhaseOutcome.Idle;
        }

        if (!AimReleased)
        {
            Aim.Direction = direction;
            if (held)
            {
                // A release doesn't grab, so the phase reads the velocities it replaces.
                Aim.Grab(gameDt);
                return PhaseOutcome.Aiming;
            }
        }

        PhaseOutcome outcome;
        // A release with a direction throws the phase. A release without one cancels it.
        if (Aim.Direction != Vector3.Zero)
        {
            Aim.Phase(defer);
            // This runs after the moves that the phase deferred, so it reports where the tiles let the bodies go.
            Entity thrown = Aim.Target;
            defer.RunAfterEntitySteps(() => Thrown?.Invoke(entity.Position, thrown.Position));
            _cooldownLeft = tuning.ThrowCooldownTime();
            entity.RaiseCue(EntityCue.PhaseThrown);
            outcome = PhaseOutcome.Phased;
        }
        else
        {
            _cooldownLeft = tuning.CancelCooldownTime();
            entity.RaiseCue(EntityCue.PhaseCancelled);
            outcome = PhaseOutcome.Cancelled;
        }

        Aim = null;
        AimReleased = false;
        return outcome;
    }

    /// <summary>
    /// Returns the nearest phasable entity in reach of the walker that overlaps it along Z, measured from a point ahead
    /// of the walker in the direction held, or null when there is none.
    /// </summary>
    private Entity? TargetedEntity(Vector3 direction)
    {
        // Measure from a point ahead of the walker, so that the direction held picks the target.
        Vector2 from = (entity.Position + tuning.InputOffset() * direction).ToVector2();
        return entity.Overlapping(ReachRadius(), entity.Position)
            .OfType<Entity>()
            .Where(other => other.Tuning.CanBePhased && entity.SharesDepthWith(other))
            .MinBy(other => Boxes.Distance(from, other.Position.ToVector2(), other.HalfSize));
    }

    /// <summary>
    /// Returns the radius of the sphere around the walker that a target must meet to be in reach. It covers the walker's
    /// box and the reach.
    /// </summary>
    private float ReachRadius() => entity.HalfSize.Length() + tuning.Reach();

    /// <summary>
    /// A phase in progress: a grab that fixes the walker and the target at the offset they had when the aim began, and
    /// a throw when the aim is released. Create one to start aiming.
    /// </summary>
    public sealed class PhaseAim
    {
        private readonly float _reachRadius;
        private readonly float _speed;
        private readonly Vector3 _grabOffset;

        /// <summary>
        /// Starts an aim of <paramref name="target"/> by <paramref name="player"/>. A throw leaves the target's box just
        /// touching a circle of <paramref name="reachRadius"/> around the player's center.
        /// </summary>
        public PhaseAim(WalkerEntity player, Entity target, float reachRadius, float speed)
        {
            Player = player;
            Target = target;
            _reachRadius = reachRadius;
            _speed = speed;
            _grabOffset = target.Position - player.Position;
        }

        /// <summary>The walker that phases the target.</summary>
        public WalkerEntity Player { get; }

        /// <summary>The entity that is phased.</summary>
        public Entity Target { get; }

        /// <summary>
        /// The direction held: one of the eight directions, as a unit vector in the plane of play, or zero when none is
        /// held. Set this each step. Zero cancels the aim when it is released.
        /// </summary>
        public Vector3 Direction { get; set; }

        /// <summary>Returns the center of mass of the walker and the target.</summary>
        public Vector3 CenterOfMass() =>
            (Player.Mass * Player.Position + Target.Mass * Target.Position) / (Player.Mass + Target.Mass);

        /// <summary>
        /// Returns the impulses for the walker and the target that a throw in <see cref="Direction"/> applies now.
        /// They replace the velocities that the two have now with equal and opposite momentum: the walker's along the
        /// direction, and the target's the other way. So they change as the velocities do.
        /// </summary>
        public (Vector3, Vector3) Impulses()
        {
            Vector3 momentum = Player.Mass * _speed * Direction;
            return (
                 momentum - Player.Mass * Player.LinearVelocity,
                -momentum - Target.Mass * Target.LinearVelocity);
        }

        /// <summary>
        /// Fixes the walker and the target at their grab offset while aiming. The two move at the velocity of their
        /// center of mass, as in a perfectly inelastic collision, so momentum is conserved. This binds them together as
        /// the game slows to a pause, whatever else pushes on them, such as a flying block hitting the walker. Without
        /// it they can drift far apart before the phase. Call this only on ticks of play, where game time passes; the
        /// action doesn't call it while paused.
        /// </summary>
        public void Grab(float gameDt)
        {
            float totalMass = Player.Mass + Target.Mass;
            Vector3 velocity = (Player.Mass * Player.LinearVelocity + Target.Mass * Target.LinearVelocity) / totalMass;

            Vector3 drift = Target.Position - Player.Position - _grabOffset;
            // Ticks shrink as the game slows down. Dividing by a tiny tick would give a closing velocity large enough
            // to fling both bodies when play resumes, so divide by at least one physics tick's length.
            Vector3 closing = -drift / MathF.Max(gameDt, 1f / Engine.PhysicsTicksPerSecond);

            Player.ApplyCentralImpulse(Player.Mass * (velocity - Target.Mass / totalMass * closing - Player.LinearVelocity));
            Target.ApplyCentralImpulse(Target.Mass * (velocity + Player.Mass / totalMass * closing - Target.LinearVelocity));
        }

        /// <summary>
        /// Phases the walker and the target apart along <see cref="Direction"/>. The two move as a pair, conserving
        /// their center of mass, onto the line through it: the walker ahead and the target behind, at the edge of the
        /// walker's reach. So as they fly apart, the walker can't grab the target again at once. Each moves through
        /// entities but not tiles, sliding along the tiles, and the engine pushes apart any overlap. The throw impulses
        /// apply now, with the walker thrown along the direction and the target the other way. Call this once, when the
        /// aim is released in a direction.
        /// </summary>
        public void Phase(IDefer defer)
        {
            float totalMass = Player.Mass + Target.Mass;
            // Place the bodies about their center of mass, so that the throw leaves it where it was.
            Vector3 center = CenterOfMass();
            float separation = Boxes.DistanceToTouchCircle(Direction.ToVector2(), Target.HalfSize, _reachRadius);
            Vector3 playerDestination = center + Target.Mass / totalMass * separation * Direction;
            Vector3 targetDestination = center - Player.Mass / totalMass * separation * Direction;
            // The moves run after every entity has stepped, so every controller this tick sees the bodies where they
            // were.
            defer.RunAfterEntitySteps(() =>
            {
                // Leave each body's Z unchanged. The two can differ, since a platform is centred between the strips.
                Player.MoveThroughEntities(playerDestination with { Z = Player.Position.Z });
                Target.MoveThroughEntities(targetDestination with { Z = Target.Position.Z });
            });

            var (playerImpulse, targetImpulse) = Impulses();
            Player.ApplyCentralImpulse(playerImpulse);
            Target.ApplyCentralImpulse(targetImpulse);

            // Face the throw's horizontal direction. Facing 0, for a phase straight up or down, means facing the
            // camera, as in a jump without moving.
            Player.Facing = Math.Sign(Direction.X);
        }
    }
}
