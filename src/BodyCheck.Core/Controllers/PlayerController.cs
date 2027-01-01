using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Drives a player's body from its input: run, jump, phase, spawn, cross, and corner correction. It also owns the
/// player's <see cref="Health"/>, and freezes the player for a time after a load or a hazard.
/// </summary>
public sealed class PlayerController : IController<PlayerEntity>
{
    // The stick length below which the held direction counts as no direction.
    private const float DirectionDeadZone = 0.5f;

    private readonly PlayerEntity _entity;
    private IWorldView _world = null!;
    private readonly PhaseAction _phase;
    private readonly RunAction _run;
    private readonly JumpAction _jump;
    private readonly SpawnAction _spawn;
    private readonly CrossAction _cross;
    private readonly CornerCorrectionAction _cornerCorrection;
    private readonly FreezeAction _freeze;

    // Both sources are sampled on every tick the controller applies, whatever the game's mode, so that each one's
    // presses are of its own input. A button the user holds through a cutscene is no new press when it ends, and a
    // script's first press counts.
    private RecentInput _recentUserInput;
    private RecentInput _recentScriptedInput;

    private Leniency _leniency;

    // The player's speed relative to what it stands on, smoothed over PlayerStillSmoothTime, for healing.
    private float _smoothedGroundSpeed;

    // The state for the air metrics: where the feet were at take-off, and the peak height and time of the current air.
    private bool _inAir;
    private Vector2 _takeOffFeet;
    private float _highestFeet;
    private float _airTime;

    /// <summary>
    /// Creates the controller of <paramref name="entity"/>. The player's maximum health is read from
    /// <paramref name="gameState"/> whenever it is needed.
    /// </summary>
    public PlayerController(PlayerEntity entity, IGameState gameState)
    {
        _entity = entity;
        Health = new(HealthTuning.Player(gameState));
        _phase = new PhaseAction(entity, PhaseTuning.Player);
        _run = new RunAction(entity, RunTuning.Player);
        _jump = new JumpAction(entity, JumpTuning.Player);
        _spawn = new SpawnAction(entity, SpawnTuning.Player);
        _cross = new CrossAction(entity);
        _cornerCorrection = new CornerCorrectionAction(entity, CornerCorrectionTuning.Player);
        _freeze = new FreezeAction(entity);
    }

    /// <summary>The player's body that this controller drives.</summary>
    public PlayerEntity Entity => _entity;

    /// <summary>
    /// The player's health. It belongs to the world, so every world starts the player with full health. Its maximum
    /// belongs to the game's state, <see cref="IGameState.IPlayerState.MaxHealth"/>. The player
    /// heals while it stands still: on the ground or in coyote time, with no move, jump or phase held or buffered, and
    /// barely moving relative to what it stands on, over about a quarter of a second. A freeze on the ground counts.
    /// The world decides what damages the player and what 0 health means.
    /// </summary>
    public Health Health { get; }

    /// <summary>
    /// Prepares the player for a move to a hazard respawn, which the caller makes after the entities have stepped. It
    /// cancels any phase aim, ends a jump's thrust, and clears the leniency timers, so that input from before the move
    /// doesn't carry over. It also forgets the player's movement, which happened somewhere else, so that it doesn't
    /// delay healing. Then it freezes the player for <see cref="Features.PlayerRespawnFreeze"/> and makes it
    /// invulnerable for <see cref="Features.PlayerRespawnInvulnerability"/>.
    /// </summary>
    public void Respawned(IDefer defer)
    {
        _phase.Cancel();
        _jump.Interrupt();
        _leniency = default;
        _smoothedGroundSpeed = 0;
        _freeze.StartAfterMove(Features.Current.PlayerRespawnFreeze, defer);
        Health.Protect(Features.Current.PlayerRespawnInvulnerability);
    }

    /// <summary>
    /// Freezes the player's body for <paramref name="freezeTime"/> and makes the player invulnerable for
    /// <paramref name="invulnerableTime"/>, both in seconds of game time, replacing any freeze or invulnerability
    /// already under way. While the player is frozen, the controller reads input and runs the leniency timers, but
    /// doesn't drive, jump, phase, spawn or cross. Don't call it for a player that something is about to move.
    /// </summary>
    public void Freeze(float freezeTime, float invulnerableTime)
    {
        _freeze.Start(freezeTime);
        Health.Protect(invulnerableTime);
    }

    /// <summary>
    /// Sets the world that the controller reads the game state, the game mode and the player's block from, and wakes
    /// the player, which never sleeps.
    /// </summary>
    public void Ready(IWorldView world)
    {
        _world = world;
        _entity.WakeState = WakeState.Awake;
        // There are no contacts before the first tick, and without this the player would start in its falling pose.
        _entity.IsGrounded = true;
    }

    /// <summary>
    /// Supplies the user's input, whatever the game's mode. It is called whenever the input is needed, such as when
    /// <see cref="Input"/> is read, so the controller stores no copy. When null, the player stands idle, as in tests
    /// and probes that give it no input.
    /// </summary>
    public Func<PlayerInput>? UserInputSource { get; set; }

    /// <summary>
    /// The input that the controller acts on during a cutscene, in place of the user's input. Set this during a
    /// cutscene. It goes back to none when a cutscene ends, so that a script can't leave the player running.
    /// </summary>
    public PlayerInput ScriptedInput { get; set; }

    /// <summary>
    /// Whether the interact button was pressed this step, in the input the controller acts on: the script's during a
    /// cutscene. A button the user holds through a cutscene is no new press when it ends, so a cutscene that the player
    /// starts by interacting doesn't start again at once.
    /// </summary>
    public bool InteractJustPressed => ActiveRecentInput.InteractJustPressed;

    /// <inheritdoc cref="PhaseAction.Thrown"/>
    public event Action<Vector3, Vector3>? PhaseThrown
    {
        add => _phase.Thrown += value;
        remove => _phase.Thrown -= value;
    }

    /// <summary>
    /// The phase in progress, from <see cref="PhaseAction.Aim"/>, or null when the player isn't aiming one.
    /// </summary>
    public PhaseAction.PhaseAim? Phase => _phase.Aim;

    /// <summary>
    /// Whether the world should pause for the player. It does while the player aims a phase, so that the player can
    /// take its time over the direction.
    /// </summary>
    public bool RequestsPause => Phase is not null && !_phase.AimReleased;

    /// <summary>
    /// Samples the input and continues an aimed phase while the world is paused. Releasing the phase while paused ends
    /// the aim and the request for the pause, and the bodies move on the next tick of play.
    /// </summary>
    public void ApplyPaused(float realDt, IDefer defer)
    {
        SampleInput();
        (bool held, Vector3 direction) = PhaseIntent(ActiveRecentInput.Current, realDt);
        _phase.ApplyPaused(held, direction);
    }

    /// <summary>
    /// Applies the player's input for one step: phase, spawn, cross, run, jump, and corner correction. Called once per
    /// step, with the game and real delta times. The leniency timers count down in real time, since they are leniency
    /// for player input, so they don't stretch as the game slows down. While paused, <see cref="ApplyPaused"/>
    /// runs instead, and only the phase direction buffer counts down. While frozen, the leniency timers run but the
    /// player doesn't act, and nothing is reset when the freeze ends, so a press near its end acts just after it.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        SampleInput();
        RecentInput recent = ActiveRecentInput;
        PlayerInput input = recent.Current;
        float move = Math.Clamp(input.XAxis, -1, 1);

        if (_jump.OnGround)
        {
            _leniency.GroundTimeLeft = Features.TicksToTime(Features.Current.PlayerCoyoteTicks + 1); // +1 to include this tick
        }

        // Remember a jump press for a few ticks, so that a press just before landing still jumps.
        if (recent.JumpJustPressed)
        {
            _leniency.JumpBufferLeft = Features.TicksToTime(Features.Current.PlayerJumpBufferTicks);
        }

        // Buffer a cross press too, so that a press just before there is room still crosses.
        if (recent.CrossJustPressed)
        {
            _leniency.CrossBufferLeft = Features.TicksToTime(Features.Current.PlayerCrossBufferTicks);
        }

        bool frozen = _freeze.Apply(gameDt);
        if (frozen)
        {
            // The held direction is read, so that its buffer runs through the freeze.
            DirectionHeld(input, realDt);
            move = 0;
        }
        // An aimed phase, or one thrown this step, replaces running and jumping, but a cancelled one doesn't. The
        // thrown bodies move after every entity has stepped, when the contacts are from before.
        else if (ApplyPhase(input, gameDt, realDt, defer) is PhaseOutcome.Idle or PhaseOutcome.Cancelled)
        {
            if (_world.GameState.Player.CanSpawn)
            {
                _spawn.Apply(_world.PlayerBlock, recent.SpawnJustPressed, gameDt, defer);
            }
            if (_world.GameState.Player.CanCross)
            {
                ApplyCross(realDt, defer);
            }

            // A jump starts when a press is buffered and the player was recently on the ground.
            // A press buffered in the air jumps on landing, even if jump has been let go of since, as a tap.
            bool jumps = _leniency.JumpBufferLeft > 0 && _leniency.GroundTimeLeft > 0;
            Vector3 runDeltaV = ApplyRun(move, gameDt, jumps);
            Vector3 jumpDeltaV = ApplyJump(input.JumpHeld, gameDt, jumps);

            // Predict the velocity after this step, for the corner correction, before the physics step moves the body.
            Vector3 gravDeltaV = _entity.GetGravity() * gameDt;
            Vector3 dragDeltaV = -_entity.Tuning.Drag * _entity.LinearVelocity * gameDt / _entity.Mass;
            Vector3 predictedVelocity = _entity.LinearVelocity + runDeltaV + jumpDeltaV + gravDeltaV + dragDeltaV;
            Telemetry.Report(Metric.PredictedVelocity, predictedVelocity.ToVector2());

            _cornerCorrection.Apply(predictedVelocity, gameDt, defer);
        }

        _entity.IsGrounded = _leniency.GroundTimeLeft > 0;
        _entity.IsMoving = move != 0;
        _entity.IsJumping = _jump.Thrusting;
        // Use movement direction, but face the camera a little when in the air.
        _entity.Facing = _entity.IsGrounded ? Math.Sign(move) : 0.5f * Math.Sign(move);

        Health.Update(StandsStill(input, frozen, gameDt), gameDt);

        Report(gameDt);

        _leniency.GroundTimeLeft = Math.Max(0, _leniency.GroundTimeLeft - realDt);
        _leniency.JumpBufferLeft = Math.Max(0, _leniency.JumpBufferLeft - realDt);
        _leniency.CrossBufferLeft = Math.Max(0, _leniency.CrossBufferLeft - realDt);
    }

    /// <summary>
    /// Returns whether the player stood still in this step, for healing: it doesn't mean to move, it is grounded, and
    /// its smoothed speed relative to what it stands on is below <see cref="Features.PlayerStillSpeed"/>. Call this
    /// once per step.
    /// </summary>
    private bool StandsStill(PlayerInput input, bool frozen, float gameDt)
    {
        // Intent counts at once, frozen or not, since the player chose it.
        bool meansToMove = input.XAxis != 0
            || input.JumpHeld
            || _leniency.JumpBufferLeft > 0
            || (_world.GameState.Player.CanPhase && input.PhaseHeld);

        // A frozen body doesn't move by itself. Its reported velocity can be a move to a hazard respawn, which isn't
        // movement over the ground. In the air there is no ground to measure against, so the smoothed speed is left
        // unchanged until the player lands, and coyote time keeps it grounded meanwhile.
        Features features = Features.Current;
        if (frozen)
        {
            _smoothedGroundSpeed = Smoothing.Exponential(_smoothedGroundSpeed, 0, features.PlayerStillSmoothTime, gameDt);
        }
        else if (_jump.OnGround)
        {
            float speed = (_entity.LinearVelocity - _entity.GroundVelocity).Length();
            _smoothedGroundSpeed = Smoothing.Exponential(
                _smoothedGroundSpeed, speed, features.PlayerStillSmoothTime, gameDt);
        }

        return !meansToMove && _entity.IsGrounded && _smoothedGroundSpeed < features.PlayerStillSpeed;
    }

    /// <summary>
    /// The input that the player receives this step: <see cref="ScriptedInput"/> during a cutscene, otherwise the
    /// user's from <see cref="UserInputSource"/>. Reading it has no side effects, so the camera reads it too. During a
    /// cutscene, the scripted input is none unless a script sets it, so the player comes to rest while the world runs.
    /// </summary>
    public PlayerInput Input => _world.GameMode is GameMode.Cutscene ? ScriptedInput : UserInput;

    /// <summary>The input from the user source, or the default input when there is none.</summary>
    private PlayerInput UserInput => UserInputSource?.Invoke() ?? default;

    /// <summary>
    /// The recent input for the current mode: the scripted input during a cutscene, otherwise the user's.
    /// </summary>
    private RecentInput ActiveRecentInput =>
        _world.GameMode is GameMode.Cutscene ? _recentScriptedInput : _recentUserInput;

    private void SampleInput()
    {
        _recentUserInput = _recentUserInput.Next(UserInput);
        _recentScriptedInput = _recentScriptedInput.Next(ScriptedInput);
    }

    /// <summary>
    /// Clears the leniency timers, buffered presses and buffered direction when a cutscene starts, so that nothing
    /// pressed before it acts during it. When a cutscene ends, clears the scripted input, so that a script can't leave
    /// the player running. This happens only at the edges, so a script that runs and jumps the player during a cutscene
    /// still uses its own input. Which presses are new needs nothing here, since each source tracks its own presses.
    /// </summary>
    public void GameModeChanged(GameMode from, GameMode to)
    {
        if (to is GameMode.Cutscene && from is not GameMode.Cutscene)
        {
            _leniency = default;
        }
        else if (from is GameMode.Cutscene && to is not GameMode.Cutscene)
        {
            ScriptedInput = default;
        }
    }

    /// <summary>
    /// Sends the player's telemetry for this step. It also sends the air metrics when the player lands.
    /// </summary>
    private void Report(float gameDt)
    {
        Telemetry.Report(Metric.PlayerHealth, Health.Value);
        Telemetry.Report(Metric.PlayerFrozen, _freeze.IsFrozen);
        Telemetry.Report(Metric.PlayerInvulnerable, Health.IsInvulnerable);
        var feet = new Vector2(_entity.Position.X, _entity.Position.Y - _entity.HalfSize.Y);
        var velocity = new Vector2(_entity.LinearVelocity.X, _entity.LinearVelocity.Y);
        Telemetry.Report(Metric.Feet, feet);
        Telemetry.Report(Metric.Velocity, velocity);
        Telemetry.Report(Metric.GroundSpeed, _entity.GroundSpeed);
        Telemetry.Report(Metric.OnGround, _jump.OnGround);

        if (!_jump.OnGround)
        {
            if (!_inAir)
            {
                _inAir = true;
                _highestFeet = _takeOffFeet.Y;
                _airTime = 0;
            }
            _highestFeet = MathF.Max(_highestFeet, feet.Y);
            _airTime += gameDt;
            return;
        }

        if (_inAir)
        {
            _inAir = false;
            Telemetry.Report(Metric.AirRise, _highestFeet - _takeOffFeet.Y);
            Telemetry.Report(Metric.AirRun, MathF.Abs(feet.X - _takeOffFeet.X));
            Telemetry.Report(Metric.AirLand, feet.Y - _takeOffFeet.Y);
            Telemetry.Report(Metric.AirTime, _airTime);
        }

        _takeOffFeet = feet;
    }

    /// <summary>
    /// Advances the phase by one step. When the phase is thrown or cancelled, it clears the coyote time and the
    /// buffered jump press, and ends any jump's thrust, so that the phase doesn't also cause a jump. The aim controls
    /// the entity, which applies to a cancelled phase too. The player slips while it aims and as it throws.
    /// </summary>
    private PhaseOutcome ApplyPhase(PlayerInput input, float gameDt, float realDt, IDefer defer)
    {
        (bool held, Vector3 direction) = PhaseIntent(input, realDt);
        PhaseOutcome outcome = _phase.Apply(held, direction, gameDt, defer);
        if (outcome is PhaseOutcome.Phased or PhaseOutcome.Cancelled)
        {
            _leniency.GroundTimeLeft = 0;
            _jump.Interrupt();
            _leniency.JumpBufferLeft = 0;
            _leniency.CrossBufferLeft = 0;
        }
        // On the ground, the player's friction would hold back the grabbed pair, and a throw along the ground.
        if (outcome is PhaseOutcome.Aiming or PhaseOutcome.Phased)
        {
            _entity.SlipAfterEntitySteps();
        }
        return outcome;
    }

    /// <summary>
    /// Returns whether the phase is held and the direction held, from <paramref name="input"/>. Phasing is offered only
    /// when the game state allows it. Without that ability, the phase counts as let go of with no direction, so losing
    /// the ability while aiming cancels the aim rather than leaving the game paused for it.
    /// </summary>
    private (bool Held, Vector3 Direction) PhaseIntent(PlayerInput input, float realDt)
    {
        bool canPhase = _world.GameState.Player.CanPhase;
        return (canPhase && input.PhaseHeld, canPhase ? DirectionHeld(input, realDt) : Vector3.Zero);
    }

    /// <summary>
    /// Returns the direction the player last held: one of the eight directions, as a unit vector in the plane of play,
    /// or zero. It stays for a buffer of <see cref="Features.PlayerPhaseDirectionBufferTicks"/> after the stick returns
    /// to the middle, so that a phase direction released slightly early still counts. The buffered direction counts for
    /// choosing a phase's target as well as for its release.
    /// </summary>
    private Vector3 DirectionHeld(PlayerInput input, float realDt)
    {
        var held = new Vector2(input.XAxis, input.YAxis);
        // Use the nearest of eight directions, so that a diagonal stick input counts as a direction.
        var direction = held.Length() >= DirectionDeadZone ? Vector2.EightWay(held).ToVector3(0) : Vector3.Zero;
        if (direction != Vector3.Zero)
        {
            _leniency.Direction = direction;
            _leniency.DirectionTimeLeft = Features.TicksToTime(Features.Current.PlayerPhaseDirectionBufferTicks + 1); // +1 to include this tick
        }
        else
        {
            _leniency.DirectionTimeLeft = Math.Max(0, _leniency.DirectionTimeLeft - realDt);
            if (_leniency.DirectionTimeLeft == 0)
            {
                _leniency.Direction = Vector3.Zero;
            }
        }
        return _leniency.Direction;
    }

    /// <summary>
    /// Tries to cross to the other strip while a press is buffered. Raises <see cref="EntityCue.CrossCancelled"/> if
    /// there is still no room when the buffer expires.
    /// </summary>
    private void ApplyCross(float realDt, IDefer defer)
    {
        if (_leniency.CrossBufferLeft <= 0)
        {
            return;
        }
        if (_cross.Apply(defer))
        {
            _leniency.CrossBufferLeft = 0;
        }
        else if (_leniency.CrossBufferLeft <= realDt)
        {
            _leniency.CrossBufferLeft = 0;
            _entity.RaiseCue(EntityCue.CrossCancelled);
        }
    }

    private Vector3 ApplyRun(float move, float gameDt, bool jumps)
    {
        (Vector3 deltaV, bool slips) = _run.Apply(move, grounded: _leniency.GroundTimeLeft > 0, jumps, gameDt);
        // A slip makes the entity skip its ground friction after the step, so the player slides.
        if (slips)
        {
            _entity.SlipAfterEntitySteps();
        }
        return deltaV;
    }

    private Vector3 ApplyJump(bool jumpHeld, float gameDt, bool jumps)
    {
        Vector3 deltaV = _jump.Apply(jumps, jumpHeld, gameDt);
        // A jump uses up the ground time and the buffered press.
        if (jumps)
        {
            _leniency.GroundTimeLeft = 0;
            _leniency.JumpBufferLeft = 0;
        }
        return deltaV;
    }

    /// <summary>
    /// The input from the previous and the current step, so that a press can be seen as it starts.
    /// </summary>
    private readonly record struct RecentInput(PlayerInput Previous, PlayerInput Current)
    {
        public bool JumpJustPressed => Current.JumpHeld && !Previous.JumpHeld;
        public bool SpawnJustPressed => Current.SpawnHeld && !Previous.SpawnHeld;
        public bool CrossJustPressed => Current.CrossHeld && !Previous.CrossHeld;
        public bool InteractJustPressed => Current.InteractHeld && !Previous.InteractHeld;

        /// <summary>
        /// Returns the recent input advanced one step, with <paramref name="input"/> as the new current input.
        /// </summary>
        public RecentInput Next(PlayerInput input) => new(Current, input);
    }

    /// <summary>
    /// The timers that forgive a late or early input: coyote time for a jump from just off the ground, the jump buffer
    /// for a jump pressed just before landing, the buffer for a cross press just before there is room, and the
    /// buffer for a phase direction released just early. Each timer counts down in real time. Coyote time also says
    /// when the player runs with its forces for the ground.
    /// </summary>
    private struct Leniency
    {
        public float GroundTimeLeft;
        public float JumpBufferLeft;
        public float CrossBufferLeft;
        public Vector3 Direction;
        public float DirectionTimeLeft;
    }
}
