namespace BodyCheck.Look;

/// <summary>
/// How hard space is plucked, and what the waves are like. <see cref="SpaceWarp.Pluck"/> plucks it.
/// </summary>
/// <param name="Duration">How long the waves last, in seconds of game time. They weaken steadily until then.</param>
/// <param name="Speed">How fast the waves move away from the pluck, in tiles per second.</param>
/// <param name="Width">
/// The width of a wave, in tiles, from its crest to where it is steepest. The whole wave is about four times as wide.
/// </param>
/// <param name="Shift">
/// How far, in tiles, the image shifts at most, which is at the start. More than about 1.3 times the width folds the
/// image over itself.
/// </param>
/// <param name="Stretch">
/// The fraction that the line segment that is plucked is scaled (while maintaining its center). If 0, the line becomes
/// a point. Changing this affects nothing if the start and end points are the same.
/// </param>
/// <param name="Highlight">
/// How much light the crests of the waves add to the image at most, which is at the start, from 0 for none to 1 for
/// white. Once the waves have left the pluck, it is at most half as much.
/// </param>
public sealed record SpacePluck(
    float Duration, float Speed, float Width, float Shift, float Stretch, float Highlight)
{
    /// <summary>The pluck of a phase's throw, along the line between the two bodies.</summary>
    public static SpacePluck PhaseThrow { get; } =
        new(Duration: 0.3f, Speed: 12, Width: 0.2f, Shift: 2, Stretch: 2, Highlight: 0.25f);

    /// <summary>The pluck of a block that the player spawns, at the block's center.</summary>
    public static SpacePluck BlockSpawn { get; } =
        new(Duration: 0.3f, Speed: 1, Width: 0.2f, Shift: 2, Stretch: 1, Highlight: 0.25f);

    /// <summary>The pluck of the player crossing to the other strip, at the player's center after the move.</summary>
    public static SpacePluck Crossing { get; } =
        new(Duration: 0.15f, Speed: 15, Width: 0.2f, Shift: 2, Stretch: 1, Highlight: 0.25f);
}
