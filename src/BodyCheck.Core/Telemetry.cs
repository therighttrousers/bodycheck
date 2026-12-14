namespace BodyCheck.Core;

/// <summary>
/// The values that the simulation and the game report for debugging and testing. The air metrics are reported on
/// landing, measured from the feet's position on the last tick on the ground.
/// </summary>
public enum Metric
{
    /// <summary>
    /// The CPU and GPU seconds that the world's viewport took to render. X is the CPU time and Y the GPU time.
    /// </summary>
    WorldRenderTime,

    /// <summary>The position of the middle of the bottom of the player's box.</summary>
    Feet,
    /// <summary>The velocity of the player.</summary>
    Velocity,
    /// <summary>The speed of the player along X, relative to what it stands on.</summary>
    GroundSpeed,
    /// <summary>Whether the player is on the ground.</summary>
    OnGround,
    /// <summary>
    /// The velocity that the player's controller predicts for this tick's step, before the physics step.
    /// </summary>
    PredictedVelocity,
    /// <summary>The time, in real seconds since the engine started, of the most recent corner correction.</summary>
    CornerCorrectionTime,
    /// <summary>The centre of the nudged entity before the most recent corner correction.</summary>
    CornerCorrectionCenter,
    /// <summary>The nudge that the most recent corner correction applied.</summary>
    CornerCorrectionNudge,

    /// <summary>The names of the cameras in the order they're applied, as one string.</summary>
    CurrentCamera,
    /// <summary>
    /// Where the player's camera would centre its view before framing: above where the player last stood, ahead of the
    /// way the player last pressed, or where the player looks.
    /// </summary>
    CameraWanted,
    /// <summary>Where the camera centres its view, as framed and smoothed.</summary>
    CameraTarget,
    /// <summary>
    /// Where the framing is moving the view's centre toward: the point nearest the wanted centre where the view's
    /// centre may be.
    /// </summary>
    CameraGoal,

    /// <summary>How far the feet rose to the highest point in the player's last time in the air.</summary>
    AirRise,
    /// <summary>How far the feet moved along X in the player's last time in the air.</summary>
    AirRun,
    /// <summary>
    /// How far the feet landed above their take-off height in the player's last time in the air. Negative when the
    /// landing is below take-off.
    /// </summary>
    AirLand,
    /// <summary>How long the player's last time in the air lasted, in game seconds.</summary>
    AirTime,

    /// <summary>The tile under the mouse pointer.</summary>
    MouseTile,

    /// <summary>The player's health, in whole units.</summary>
    PlayerHealth,
    /// <summary>Whether the player is frozen after a move to a hazard respawn.</summary>
    PlayerFrozen,
    /// <summary>Whether the player is invulnerable after a move to a hazard respawn.</summary>
    PlayerInvulnerable,
}

/// <summary>
/// Stores the latest value that the simulation and the game report for each <see cref="Metric"/>. A metric's value
/// remains until it's reported again or <see cref="Reset"/>, so a value reported once, such as a jump's height on
/// landing, remains readable. Reporting only boxes and stores a value, so it costs little each tick, whether or not
/// anything reads it. Report values in the game's equivalents of SI units: seconds, tiles and kilograms. Use it only to
/// observe state outside normal gameplay, like a logger: gameplay mustn't depend on it.
/// </summary>
public static class Telemetry
{
    // Indexed by the metric's value, so the metric values must run from 0 to n - 1 with no gaps.
    private static readonly object?[] Values = new object?[Enum.GetValues<Metric>().Length];

    /// <summary>Stores <paramref name="value"/> for <paramref name="metric"/>, replacing any earlier value.</summary>
    public static void Report<T>(Metric metric, T value) => Values[(int)metric] = value;

    /// <summary>
    /// Returns the latest value for <paramref name="metric"/>, or <see langword="null"/> if none has been reported
    /// since the last <see cref="Reset"/>.
    /// </summary>
    public static object? Get(Metric metric) => Values[(int)metric];

    /// <summary>
    /// Returns the latest value for <paramref name="metric"/> as a <typeparamref name="T"/>. Use this when the caller
    /// knows the type that was reported.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Nothing has been reported since the last <see cref="Reset"/>, or the value isn't a <typeparamref name="T"/>.
    /// </exception>
    public static T Get<T>(Metric metric) => Get(metric) switch
    {
        T value => value,
        null => throw new InvalidOperationException($"Nothing has been reported for {metric} since the last reset."),
        var value => throw new InvalidOperationException($"{metric} is a {value.GetType().Name}, not a {typeof(T).Name}."),
    };

    /// <summary>
    /// Returns the latest value for <paramref name="metric"/> as a <typeparamref name="T"/>, or
    /// <paramref name="fallback"/> if none has been reported since the last <see cref="Reset"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value isn't a <typeparamref name="T"/>.</exception>
    public static T Get<T>(Metric metric, T fallback) => Get(metric) is null ? fallback : Get<T>(metric);

    /// <summary>
    /// Forgets every reported value. Call this when a new world loads, so that values from the old world don't show.
    /// </summary>
    public static void Reset() => Array.Clear(Values);
}
