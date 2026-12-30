using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BodyCheck.Core;

/// <summary>
/// How a phase sets the momentum of the player and the target (the entity phased through). Both get equal and opposite
/// momentum along the phase's direction.
/// </summary>
[JsonConverter(typeof(StrictEnumConverter<PhaseThrow>))]
public enum PhaseThrow
{
    /// <summary>
    /// Replaces the momentum of the player and the target. The player leaves at <see cref="Features.PlayerPhaseSpeed"/>
    /// along the phase's direction, and the target gets the opposite momentum, so its speed depends on the masses.
    /// Momentum isn't conserved, so every phase leaves them moving the same however they moved before, which makes
    /// juggling easy and predictable.
    /// </summary>
    Fixed,

    /// <summary>
    /// Adds equal and opposite momentum along the phase's direction to how the player and the target already move, so
    /// momentum is conserved. Where they end up depends on how they were moving: phases in a row can build speed, and
    /// to juggle a robot high, the player must meet it just before the top of its rise.
    /// </summary>
    Conserved,
}

/// <summary>How the block that the player spawns moves when it appears. The block appears under the player.</summary>
[JsonConverter(typeof(StrictEnumConverter<SpawnMotion>))]
public enum SpawnMotion
{
    /// <summary>The block starts still, so a player in the air lands on it and pushes it down.</summary>
    AtRest,

    /// <summary>
    /// The block starts at the player's velocity, so a player in the air stands on it at once and can jump off it.
    /// </summary>
    WithPlayer,
}

/// <summary>
/// The tuning values for the game, such as speeds, forces, times and camera settings. Each value is a property, and
/// each has a default. <see cref="Current"/> is the only source of the values in use. Read each value from it where
/// it's used. Each value must be a simple value that nothing derives from or caches. A change then applies at once,
/// except in an action in progress, such as a jump, which continues with the values it started with.
/// </summary>
/// <remarks>
/// The game reads the values from a JSON file, so that a tuner can change them without a rebuild. A file may leave out
/// any property, and that property uses its default.
/// </remarks>
public sealed record Features
{
    /// <summary>The values in use. Read this each time you need a value, since <see cref="Set"/> replaces it.</summary>
    public static Features Current { get; private set; } = new();

    /// <summary>
    /// Raised after <see cref="Set"/> or <see cref="Reset"/> replaces <see cref="Current"/>. Try not to need it: read
    /// values where they're used instead. What must copy values into the engine may listen, as the world does, but a
    /// node should listen only while it is in the tree, so that the event doesn't extend its lifetime.
    /// </summary>
    public static event Action? Changed;

    /// <summary>
    /// Replaces the values in use with <paramref name="features"/>, then raises <see cref="Changed"/>.
    /// </summary>
    public static void Set(Features features)
    {
        Current = features;
        Changed?.Invoke();
    }

    /// <summary>Replaces the values in use with the defaults, then raises <see cref="Changed"/>.</summary>
    public static void Reset() => Set(new());

    private static readonly FeaturesJsonContext Json = new(JsonFiles.Options());

    /// <summary>
    /// Reads a set of values from <paramref name="json"/>. Each property in the file replaces its default. Comments and
    /// trailing commas are allowed, so that a file is easy to edit by hand. Use <paramref name="path"/> only to name
    /// the file in errors.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The JSON is invalid or null, a value has the wrong type, or it has a property that <see cref="Features"/>
    /// doesn't have. The message names the path and what is wrong.
    /// </exception>
    public static Features Read(string path, string json)
    {
        try
        {
            // Parse the text once to check it. The source generator gives a property that the text doesn't name 0, not
            // its default, so the named properties are laid over the serialized defaults, and the whole is read again.
            _ = JsonSerializer.Deserialize(json, Json.Features)
                ?? throw new InvalidDataException($"{path}: The file holds null.");
            JsonObject features = JsonSerializer.SerializeToNode(new Features(), Json.Features)!
                .AsObject();
            foreach ((string name, JsonNode? value) in JsonNode.Parse(json, documentOptions: JsonFiles.DocumentOptions)!.AsObject())
            {
                // A JsonNode can have only one parent, so each value is cloned before it's moved to the defaults.
                features[name] = value?.DeepClone();
            }
            return features.Deserialize(Json.Features)!;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"{path}: {e.Message}", e);
        }
    }

    #region Tuning
    // Durations on game time are in game seconds, since a tick's length in game time changes with the speed. Durations
    // on real time are in ticks, at TuningTicksPerSecond.

    /// <summary>The number of physics ticks in one second of real time.</summary>
    public const int TuningTicksPerSecond = 60;

    // The half tick is to spare either way: a timer set to the result, counted down by each tick's real length, stays
    // above zero for exactly that many ticks, however the lengths round.
    /// <summary>
    /// Converts a number of ticks to seconds of real time, less half a tick. A caller that counts the current tick as
    /// well should add one to the number of ticks first.
    /// </summary>
    public static float TicksToTime(int ticks) => (ticks - 0.5f) / TuningTicksPerSecond;
    #endregion

    #region World
    /// <summary>
    /// The engine's time scale while playing, outside the slowdown for a phase. Should be from 0.5 to 1. Durations on
    /// game time scale with it, but those on real time, such as the leniencies for player input, don't. The
    /// other values are tuned at speed 1. See src/BodyCheck.Core/architecture.md.
    /// </summary>
    public float GameplaySpeed { get; init; } = 1;

    /// <summary>
    /// The friction of every static tile. The smaller of two coefficients wins, so this affects only bodies that have
    /// engine friction, such as robots and blocks.
    /// </summary>
    public float TileDefaultFriction { get; init; } = 0.5f;
    #endregion

    #region Camera
    /// <summary>
    /// How far, in tiles, the camera's view centre lifts above the player's centre when the player is at rest. At 3,
    /// the player stands 70% of the way down the screen.
    /// </summary>
    public float CameraLift { get; init; } = 3;

    /// <summary>
    /// The time, in game seconds, the camera takes to rise ~60% of the way to a delayed player altitude increase
    /// (usually due to jumping).
    /// </summary>
    public float CameraLandTime { get; init; } = 0.25f;

    /// <summary>
    /// How long it takes the camera to move ~60% of the way to its target.
    /// </summary>
    public float CameraMinSmoothTime { get; init; } = 0.15f;

    /// <summary>
    /// The fastest, in tiles per game second, the camera target can initially move when its goal jumps across a gap in
    /// the set of valid goals.
    /// </summary>
    public float CameraPanSpeed { get; init; } = 5;

    /// <summary>
    /// How far, in tiles, the camera leads ahead of the player, in the direction the player last pressed. This should
    /// be set to make up for the camera's lag behind a player running at full speed.
    /// </summary>
    public float CameraLead { get; init; } = 2.5f;

    /// <summary>
    /// The smoothing time, in game seconds, for the lead to move ~60% of the way toward <see cref="CameraLead"/>
    /// in the direction the player presses. It also sets how fast the lead settles when the player lets go.
    /// </summary>
    public float CameraLeadTime { get; init; } = 0.5f;

    /// <summary>
    /// How long, in game seconds, the lead stays where it is after the player lets go of the horizontal input, before
    /// it returns to 0.
    /// </summary>
    public float CameraLeadReturnDelay { get; init; } = 3f;

    /// <summary>
    /// The smoothing time, in game seconds, for the lead to move ~60% of the way back to 0 after
    /// <see cref="CameraLeadReturnDelay"/>.
    /// </summary>
    public float CameraLeadReturnTime { get; init; } = 1f;
    #endregion

    #region Player
    /// <summary>The mass of the player's body.</summary>
    public float PlayerMass { get; init; } = 1;

    /// <summary>
    /// The speed at which the run's drive force falls to zero, on the ground and in the air. It isn't a cap: the drive
    /// never slows a player who is already moving faster.
    /// </summary>
    public float PlayerTopSpeed { get; init; } = 12;

    /// <summary>
    /// The force that drives the player forward on the ground, when the input is the same way as the motion.
    /// </summary>
    public float PlayerGroundDriveForce { get; init; } = 67.5f;

    /// <summary>
    /// The force that slows the player on the ground when the input is against the motion.
    /// </summary>
    public float PlayerGroundBrakeForce { get; init; } = 135;

    /// <summary>
    /// The force that drives the player forward in the air, when the input is the same way as the motion.
    /// </summary>
    public float PlayerAirDriveForce { get; init; } = 22.5f;

    /// <summary>The force that slows the player in the air when the input is against the motion.</summary>
    public float PlayerAirBrakeForce { get; init; } = 45;

    /// <summary>
    /// The coefficient of friction while the player stands on something and doesn't slip. This includes tiles, other
    /// bodies, and anything the player is carrying. It applies when the player is braking. Should be less than 3:
    /// if higher, the switch from no friction while driving to this friction while braking can stop the player dead
    /// for about a second, probably from a limitation or flaw in Jolt.
    /// </summary>
    public float PlayerGroundFriction { get; init; } = 2.5f;

    /// <summary>
    /// The most torque with which the player steadies a carried body's rotation. This should be set to keep carried
    /// bodies from tipping off the player when the player stops.
    /// </summary>
    public float PlayerCarryTorque { get; init; } = 100;

    /// <summary>
    /// The most force with twhich the player steadies a carried body's position. Should be less than
    /// <see cref="PlayerGroundDriveForce"/>, so that a 2-tile-high tunnel can knock the block off the player's head
    /// instead of stopping the player.
    /// </summary>
    public float PlayerCarrySteadying { get; init; } = 60;

    /// <summary>The upward speed, relative to the ground, that a jump gives the player.</summary>
    public float PlayerJumpSpeed { get; init; } = 12.7f;

    /// <summary>
    /// How long, in game seconds, a thrust is applied to push the player up while the jump button is held. The timer
    /// starts on the tick after the jump's impulse.
    /// </summary>
    public float PlayerJumpThrustTime { get; init; } = 0.23f;

    /// <summary>The thrust during a jump, as a fraction of the player's weight. At 1 it cancels gravity.</summary>
    public float PlayerJumpThrustFrac { get; init; } = 0.885f;

    /// <summary>
    /// Whether letting go of jump before the apex stops the player's rise, by cancelling its upward velocity, whatever
    /// gave the player that velocity.
    /// </summary>
    public bool PlayerJumpStopOnRelease { get; init; } = true;

    /// <summary>
    /// With <see cref="PlayerJumpStopOnRelease"/>, the least that the player's jump rises, in tiles. Letting go of jump
    /// earlier ends the thrust, and stops the rise once the player has risen this far since the jump.
    /// </summary>
    public float PlayerJumpMinHeight { get; init; } = 1;

    /// <summary>
    /// The most, in tiles, that upward corner correction can nudge the player sideways.
    /// </summary>
    public float PlayerUpwardCornerCorrection { get; init; } = 0.25f;

    /// <summary>
    /// How far, in degrees, an upward corner correction's nudge may work against the velocity. At 0 it may not, as in
    /// Celeste; at 90 it may be opposite the velocity.
    /// </summary>
    public float PlayerUpwardCornerCorrectionAngle { get; init; } = 30;

    /// <summary>
    /// The most, in tiles, that forward corner correction can nudge the player up or down (to move up steps or
    /// clear gaps in the floor).
    /// </summary>
    public float PlayerForwardCornerCorrection { get; init; } = 0.25f;

    /// <summary>
    /// How far, in degrees, a forward corner correction's nudge may work against the velocity. At 0 it may not, as in
    /// Celeste; at 90 it may be opposite the velocity. Should be small, but still allow the player to run over 1-tile
    /// gaps consistently while carrying a block.
    /// </summary>
    public float PlayerForwardCornerCorrectionAngle { get; init; } = 10;

    /// <summary>
    /// How many ticks of real time, at <see cref="TuningTicksPerSecond"/>, the player can still jump, or turn around
    /// with ground thrust, after it leaves the ground.
    /// </summary>
    public int PlayerCoyoteTicks { get; init; } = 4;

    /// <summary>
    /// How many ticks of real time, at <see cref="TuningTicksPerSecond"/>, a jump press is remembered for, counting the
    /// tick of the press. A press in the air results in a jump if the player lands within this time. At 1, only a press
    /// on the ground jumps.
    /// </summary>
    public int PlayerJumpBufferTicks { get; init; } = 4;

    /// <summary>
    /// The player's maximum health at the start of a new game, in whole units. After that, the game's state stores the
    /// maximum, so that upgrades can raise it and saves preserve it. Should be positive.
    /// </summary>
    public int PlayerStartingMaxHealth { get; init; } = 4;

    /// <summary>How much health a spike tile takes from the player, in whole units.</summary>
    public int SpikeDamage { get; init; } = 1;

    /// <summary>
    /// How far, in tiles, the player may stand over the edge of a spike tile without standing on it, such as beside a
    /// block that doesn't quite cover the spikes. It applies only while the player also stands on a body, or on a solid
    /// tile that isn't spikes. At 0, any overlap beyond the contact tolerance counts. Should be zero or positive, and
    /// well under the player's width.
    /// </summary>
    public float SpikeLeniency { get; init; } = 0.25f;

    /// <summary>
    /// How long, in seconds of game time, continuous damage such as a laser's beam must last to take each unit of the
    /// player's health. A player that escapes the damage sooner loses no health. Should be positive.
    /// </summary>
    public float PlayerContinuousDamageInterval { get; init; } = 0.5f;

    /// <summary>
    /// How long, in seconds of game time, the player is invulnerable after a hazard moves it to a hazard respawn. It
    /// gives the player time to get their bearings. It is game time because it protects against the world's dangers,
    /// which slow and stop with the game. A hazard still moves an invulnerable player, but doesn't damage it.
    /// </summary>
    public float PlayerRespawnInvulnerability { get; init; } = 0.5f;

    /// <summary>
    /// How long, in seconds of game time, the player is frozen after a hazard moves it to a hazard respawn: gravity and
    /// pushes don't move it, and it doesn't act on input, although its leniency timers still run. Should be no longer
    /// than <see cref="PlayerRespawnInvulnerability"/>.
    /// </summary>
    public float PlayerRespawnFreeze { get; init; } = 0.25f;

    /// <summary>
    /// How long, in seconds of game time, the player is frozen and invulnerable after the game loads a world at a save
    /// point, as on continuing a game or after the player dies. A player that starts at the PlayerStart isn't frozen.
    /// It gives the player time to see where they are before they can move.
    /// </summary>
    public float PlayerLoadFreeze { get; init; } = 0.5f;

    /// <summary>
    /// How long, in seconds of game time, the player must stand still before it starts to heal. Standing still means
    /// on the ground or in coyote time, with no move, jump or phase held or buffered, and a smoothed speed relative to
    /// what the player stands on below <see cref="PlayerStillSpeed"/>.
    /// </summary>
    public float PlayerHealDelay { get; init; } = 2;

    /// <summary>
    /// How long, in seconds of game time, the player takes to heal each unit of health once it heals.
    /// </summary>
    public float PlayerHealInterval { get; init; } = 1;

    /// <summary>
    /// The speed, in tiles per second, relative to what the player stands on, below which the player can count as
    /// standing still for healing. The speed is smoothed over <see cref="PlayerStillSmoothTime"/>.
    /// </summary>
    public float PlayerStillSpeed { get; init; } = 0.1f;

    /// <summary>
    /// The time, in seconds of game time, over which the player's speed is smoothed for healing. Smoothing a speed
    /// measures how far the player moved over about this time, so a jolt of a tick, such as a platform bumping a wall,
    /// passes, and a steady slide doesn't. Longer forgives harder jolts. Should be positive.
    /// </summary>
    public float PlayerStillSmoothTime { get; init; } = 0.25f;

    /// <summary>
    /// How far, in tiles, the box of the target (the entity phased through) may be beyond a sphere around the player's
    /// centre that just contains the player's box. The sphere's radius is half the player's diagonal. Should be at
    /// least 0, so that everything touching the player is in reach.
    /// </summary>
    public float PlayerPhaseReach { get; init; } = 0.165f;

    /// <summary>
    /// How far, in tiles, from the player's centre to measure from, in the direction held, when choosing a target. The
    /// target is the entity in reach whose box is nearest that point, so holding toward an entity favours it.
    /// </summary>
    public float PlayerPhaseInputOffset { get; init; } = 0.5f;

    /// <summary>
    /// The gap, in tiles, left between the player's box and the target's box along the phase's direction.
    /// </summary>
    public float PlayerPhaseGap { get; init; } = 0.5f;

    /// <summary>
    /// The speed of the momentum that a phase gives the player. Under <see cref="PhaseThrow.Fixed"/> the player leaves
    /// at this speed. Under <see cref="PhaseThrow.Conserved"/>, momentum at this speed is added to the player body.
    /// </summary>
    public float PlayerPhaseSpeed { get; init; } = 14.7f;

    /// <summary>
    /// How long, in game seconds, the cooldown after a phase throw stops the player from aiming another phase.
    /// </summary>
    public float PlayerPhaseThrowCooldownTime { get; init; } = 0.125f;

    /// <summary>
    /// How long, in game seconds, the player must wait after cancelling a phase before the player can phase again.
    /// This should be long enough to keep the player from hovering with a moving entity by repeatedly phasing and
    /// cancelling.
    /// </summary>
    public float PlayerPhaseCancelCooldownTime { get; init; } = 0.25f;

    /// <summary>
    /// How many ticks of real time, at <see cref="TuningTicksPerSecond"/>, a phase direction is remembered after the
    /// player lets go of it, counting the tick it is let go on. Within this time, the direction chooses a phase's
    /// target as if it were held, and letting go of the phase button phases in that direction rather than cancelling.
    /// This applies whether the direction was let go during the aim or just before it. At 1, letting go of the
    /// direction and the phase button on the same tick still phases. At 0, the direction must still be held.
    /// </summary>
    public int PlayerPhaseDirectionBufferTicks { get; init; } = 4;

    /// <summary>How the momentum that a phase gives the player and the target is set.</summary>
    public PhaseThrow PlayerPhaseThrow { get; init; } = PhaseThrow.Fixed;

    /// <summary>
    /// How long, in game seconds, the player must wait after spawning the block before spawning the block again. It
    /// should be long enough that the player can't fly by repeatedly spawning the block and jumping.
    /// </summary>
    public float PlayerSpawnCooldownTime { get; init; } = 1.5f;

    /// <summary>
    /// How long, in game seconds, the player must wait after a spawn is cancelled for lack of room before spawning
    /// again.
    /// </summary>
    public float PlayerSpawnCancelCooldownTime { get; init; } = 0.25f;

    /// <summary>How a spawned block moves when the player spawns it.</summary>
    public SpawnMotion PlayerSpawnMotion { get; init; } = SpawnMotion.AtRest;

    /// <summary>
    /// How many ticks of real time, at <see cref="TuningTicksPerSecond"/>, a cross press is buffered for, counting the
    /// tick of the press. The player crosses if there is room within this time. At 1, there must be room on the tick of
    /// the press.
    /// </summary>
    public int PlayerCrossBufferTicks { get; init; } = 6;
    #endregion

    #region Robots
    /// <summary>The mass of a robot's body.</summary>
    public float RobotMass { get; init; } = 1;

    /// <summary>
    /// The speed at which a robot's drive force falls to zero. It isn't a cap on how fast a robot moves.
    /// </summary>
    public float RobotTopSpeed { get; init; } = 4f;

    /// <summary>
    /// The force that drives a robot on the ground, in either direction. It is also the robot's brake force. Robots
    /// don't slip when driving, so the drive works against friction with the floor.
    /// </summary>
    public float RobotDriveForce { get; init; } = 60f;

    /// <summary>
    /// The robot's coefficient of friction against everything it touches. Should be low enough for the drive to
    /// overcome it, and high enough to allow the robot to carry things.
    /// </summary>
    public float RobotEngineFriction { get; init; } = 0.5f;

    /// <summary>
    /// The speed along the direction the robot patrols toward, below which it counts as stalled after
    /// <see cref="RobotStallTime"/>. A robot pushed backwards has a negative speed, so it can stall too. A stalled
    /// robot turns around.
    /// </summary>
    public float RobotStallSpeed { get; init; } = 0.1f;

    /// <summary>How long, in game seconds, a robot must stay below <see cref="RobotStallSpeed"/> to stall.</summary>
    public float RobotStallTime { get; init; } = 0.25f;

    /// <summary>How much heat a robot gains each time it stalls.</summary>
    public float RobotStallHeat { get; init; } = 1;

    /// <summary>
    /// The most heat a robot can build up from stalling. A robot that reaches it overheats, and pauses until its heat
    /// cools to 0.
    /// </summary>
    public float RobotStallMaxHeat { get; init; } = 5;

    /// <summary>How fast, in heat per game second, a robot cools down.</summary>
    public float RobotStallCooldownRate { get; init; } = 1;

    /// <summary>
    /// How far, in tiles, a robot's laser can reach. It is also how far away a robot can target the player.
    /// </summary>
    public float RobotLaserRange { get; init; } = 15;

    /// <summary>The steepest angle, in degrees, above or below the horizontal that a robot's laser can aim.</summary>
    public float RobotLaserMaxElevation { get; init; } = 45;

    /// <summary>How long, in game seconds, a robot aims its laser before it locks on.</summary>
    public float RobotLaserAimTime { get; init; } = 1;

    /// <summary>How long, in game seconds, a robot waits after locking on before it fires.</summary>
    public float RobotLaserLockTime { get; init; } = 0.75f;

    /// <summary>How long, in game seconds, a robot's laser fires.</summary>
    public float RobotLaserFireTime { get; init; } = 0.75f;

    /// <summary>
    /// How long, in game seconds, a robot must wait before it can aim again. The wait starts whenever the laser stops,
    /// including when it gives up, not only after it fires. This should be short enough that a robot can kill a player
    /// who is standing still.
    /// </summary>
    public float RobotLaserCooldownTime { get; init; } = 1f;

    /// <summary>
    /// How long, in game seconds, a robot can aim without seeing the player. Then it gives up and cools down.
    /// </summary>
    public float RobotLaserLoseTime { get; init; } = 0.1f;

    /// <summary>
    /// How long, in game seconds, a robot's laser tolerates the robot being in the air before it gives up and cools
    /// down. Being phased through, thrown or falling counts as being in the air.
    /// </summary>
    public float RobotLaserAirTime { get; init; } = 0.1f;
    #endregion

    #region Platforms
    /// <summary>The mass of a platform for each tile of its area.</summary>
    public float PlatformMassPerTile { get; init; } = 2.5f;

    /// <summary>
    /// The mass per tile that a platform can carry. Its drive along its line and its thrust back onto it are each
    /// capped at the weight of this mass under unscaled gravity, so the same load overloads a platform whichever way
    /// it moves, and platforms accelerate alike regardless of size. It should be a little above the player's mass, so
    /// that every platform can carry the player.
    /// </summary>
    public float PlatformCapacityPerTile { get; init; } = 1.25f;

    /// <summary>
    /// The platform's coefficient of friction, with which it carries what rests on it. The smaller of two bodies'
    /// coefficients wins, unless one is rough.
    /// </summary>
    public float PlatformEngineFriction { get; init; } = 0.5f;

    /// <summary>The fastest that a platform will move under its own power.</summary>
    public float PlatformTopSpeed { get; init; } = 6;

    /// <summary>
    /// The acceleration, in tiles per second squared, for each tile per second that the platform is short of its target
    /// speed, until the drive reaches its maximum. Higher tracks the speed better under load.
    /// </summary>
    public float PlatformDriveGain { get; init; } = 10;

    /// <summary>
    /// How hard a platform plans to brake as it nears the end of its line, as a fraction of its maximum drive. The rest
    /// of the drive is spare, for braking a load. Higher stops later and harder.
    /// </summary>
    public float PlatformBrakeFrac { get; init; } = 0.5f;

    /// <summary>
    /// The smoothing time, in game seconds, of the critically damped spring that pulls a platform onto its line, across
    /// it. The spring acts alike on platforms of any mass. Lower means less sag.
    /// </summary>
    public float PlatformSmoothTime { get; init; } = 0.42f;

    /// <summary>
    /// How near to the end of its line, in tiles, a platform turns around. The braking curve aims past the end by this
    /// distance, so the platform still moves when it turns.
    /// </summary>
    public float PlatformTurnDistance { get; init; } = 0.1f;

    /// <summary>
    /// The speed, in the direction the platform heads, below which a platform counts as stalled after
    /// <see cref="PlatformStallTime"/>. A stalled platform turns around. Should be below the braking curve's least
    /// speed, about 1.2 tiles per second at the default values, so that braking isn't a stall. The least speed is
    /// sqrt(2 × deceleration × <see cref="PlatformTurnDistance"/>), where the deceleration is
    /// <see cref="PlatformBrakeFrac"/> × <see cref="PlatformCapacityPerTile"/> / <see cref="PlatformMassPerTile"/> ×
    /// <see cref="Constants.Gravity"/>.
    /// </summary>
    public float PlatformStallSpeed { get; init; } = 0.5f;

    /// <summary>
    /// How long, in game seconds, a platform must stay below <see cref="PlatformStallSpeed"/> to stall. Should be
    /// longer than a platform needs to speed up again after turning around.
    /// </summary>
    public float PlatformStallTime { get; init; } = 0.25f;

    /// <summary>
    /// The time, in game seconds, of smoothing a platform's strain, which is used to animate its face.
    /// </summary>
    public float PlatformStrainTime { get; init; } = 0.16f;
    #endregion

    #region Blocks
    /// <summary>
    /// The mass of the block that the player spawns. It should be light enough for the player to jump onto a
    /// 1-tile-high ledge while carrying the block.
    /// </summary>
    public float PlayerBlockMass { get; init; } = 1;

    /// <summary>
    /// The block's coefficient of friction against everything it touches.
    /// </summary>
    public float PlayerBlockEngineFriction { get; init; } = 0.5f;

    /// <summary>The mass of a block.</summary>
    public float BlockMass { get; init; } = 1;

    /// <summary>
    /// The block's coefficient of friction against everything it touches.
    /// </summary>
    public float BlockEngineFriction { get; init; } = 0.5f;
    #endregion

    #region Doors
    /// <summary>
    /// The distance, in tiles, between player and door at which the door automatically turns on, measured between
    /// bounding box surfaces.
    /// </summary>
    public float DoorAutoTurnOnDistance { get; init; } = 4;

    /// <summary>The mass of a door for each tile that it covers.</summary>
    public float DoorMassPerTile { get; init; } = 2;

    /// <summary>
    /// The force that drives a door open or closed from rest, as a multiple of the door's weight. Opening works against
    /// gravity, so should be more than 1, and enough to lift the door, the player and what the player carries, because
    /// a player that stands against the door grips it.
    /// </summary>
    public float DoorDriveFrac { get; init; } = 2;

    /// <summary>
    /// The speed at which a door's drive force falls to zero, in tiles per second. Gravity makes a door open more slowly
    /// than this, at 1 - 1 / <see cref="DoorDriveFrac"/> of it, and can make a door close faster. Should be positive.
    /// </summary>
    public float DoorTopSpeed { get; init; } = 2;
    #endregion

    #region Lampflies
    /// <summary>
    /// The distance, in tiles, between player and lampfly at which the lampfly automatically turns on, measured between
    /// bounding box surfaces.
    /// </summary>
    public float LampflyAutoTurnOnDistance { get; init; } = 4;

    /// <summary>The mass of a lampfly.</summary>
    public float LampflyMass { get; init; } = 0.5f;

    /// <summary>The lampfly's coefficient of friction against everything it touches.</summary>
    public float LampflyEngineFriction { get; init; } = 0.5f;

    /// <summary>
    /// The most thrust that a lampfly applies to follow its goal, as a fraction of its weight under unscaled gravity.
    /// It is on top of the thrust that cancels the lampfly's weight, so it limits only how hard the lampfly steers.
    /// </summary>
    public float LampflyMaxThrustFrac { get; init; } = 0.125f;

    /// <summary>
    /// The smooth time, in game seconds, of the lampfly's spring toward its goal. From rest, the lampfly covers about
    /// 60% of the way to its goal in this time. Should be positive.
    /// </summary>
    public float LampflySmoothTime { get; init; } = 0.5f;

    /// <summary>
    /// The arc that a lampfly swings through, from one side to the other, as a fraction of a full turn. It tilts half
    /// of it each way.
    /// </summary>
    public float LampflySwingArc { get; init; } = 0.03f;

    /// <summary>
    /// The horizontal radius, in tiles, of the ellipse that a lampfly's goal moves around, centred on where the lampfly
    /// starts.
    /// </summary>
    public float LampflyHoverRadiusX { get; init; } = 1 / 16f;

    /// <summary>
    /// The vertical radius, in tiles, of the ellipse that a lampfly's goal moves around, centred on where the lampfly
    /// starts.
    /// </summary>
    public float LampflyHoverRadiusY { get; init; } = 1 / 4f;
    #endregion
}

/// <summary>
/// The source generator's JSON context for <see cref="Features"/>, made with <see cref="JsonFiles.Options"/>.
/// </summary>
[JsonSerializable(typeof(Features))]
internal sealed partial class FeaturesJsonContext : JsonSerializerContext;
