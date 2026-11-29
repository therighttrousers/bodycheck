using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="CornerCorrectionAction"/> is tuned. Supply functions that read the current features. Each is
/// called whenever its value is used, so a change takes effect at once.
/// </summary>
public sealed record CornerCorrectionTuning
{
    /// <summary>
    /// The farthest, in tiles, that a body may be nudged sideways to pass the bottom of a tile it rises into.
    /// </summary>
    public required Func<float> UpwardMaxNudge { get; init; }
    /// <summary>
    /// The largest angle, in degrees, by which a sideways nudge may work against a rising body's velocity. Should be
    /// between 0 and 90. A nudge is allowed unless the velocity leans away from it by more than this angle.
    /// </summary>
    public required Func<float> UpwardMaxAngle { get; init; }
    /// <summary>
    /// The farthest, in tiles, that a body may be nudged up or down to clear a ledge, a gap or a step it moves
    /// sideways into.
    /// </summary>
    public required Func<float> ForwardMaxNudge { get; init; }
    /// <summary>
    /// The largest angle, in degrees, by which an up-or-down nudge may work against a sideways-moving body's velocity.
    /// Should be between 0 and 90. A nudge is allowed unless the velocity leans away from it by more than this angle.
    /// </summary>
    public required Func<float> ForwardMaxAngle { get; init; }

    /// <summary>The tuning for a player's corner correction, read from the player's features.</summary>
    public static CornerCorrectionTuning Player { get; } = new()
    {
        UpwardMaxNudge = () => Features.Current.PlayerUpwardCornerCorrection,
        UpwardMaxAngle = () => Features.Current.PlayerUpwardCornerCorrectionAngle,
        ForwardMaxNudge = () => Features.Current.PlayerForwardCornerCorrection,
        ForwardMaxAngle = () => Features.Current.PlayerForwardCornerCorrectionAngle,
    };
}

/// <summary>
/// Nudges a body past a corner it would otherwise bump into, so that its motion can continue. Call this once per
/// step, with the velocity the body will have after this step's forces. It looks ahead by one tick, so the body
/// never meets the corner, and nothing, such as its velocity, needs restoring afterwards. See
/// docs/designs/movement.md, which describes corner correction.
/// </summary>
public sealed class CornerCorrectionAction(Entity entity, CornerCorrectionTuning tuning)
{
    // A quarter pixel per step, so that the smallest nudge that clears the corner is found.
    private const float Step = 0.25f / Constants.TilePixels;

    /// <summary>
    /// Nudges the body past one corner that the velocity would hit during this step, if a nudge clears it. Tries an
    /// upward correction first, and a forward correction only when the upward one doesn't apply. Supply the
    /// <paramref name="defer"/> that the entity's step uses, so that the nudge runs after every entity has stepped.
    /// </summary>
    public void Apply(Vector3 velocity, float gameDt, IDefer defer)
    {
        if (!UpwardCorrect(velocity, gameDt, defer))
        {
            ForwardCorrect(velocity, gameDt, defer);
        }
    }

    private bool UpwardCorrect(Vector3 velocity, float gameDt, IDefer defer) =>
        velocity.Y > 0 && Correct(velocity, Vector3.Down, gameDt, tuning.UpwardMaxNudge(), tuning.UpwardMaxAngle(), defer);

    private bool ForwardCorrect(Vector3 velocity, float gameDt, IDefer defer) =>
        velocity.X != 0 && Correct(
            velocity, MathF.Sign(velocity.X) * Vector3.Left, gameDt, tuning.ForwardMaxNudge(), tuning.ForwardMaxAngle(), defer);

    /// <summary>
    /// Nudges the body sideways, across the <paramref name="surface"/>, past a corner that the velocity would hit.
    /// Returns whether a nudge was made. The contact found must have the normal of the surface. A nudge direction is
    /// tried unless the velocity leans away from it by more than <paramref name="maxAngle"/>, and a nudge is taken
    /// only if the whole motion is clear from the nudged place. The move runs after every entity has stepped in this
    /// tick, and what the body carries moves by the same nudge.
    /// </summary>
    private bool Correct(
        Vector3 velocity, Vector3 surface, float gameDt, float maxNudge, float maxAngle, IDefer defer)
    {
        // Only motion into the surface can hit it.
        if (velocity.Normalized().Dot(surface) > -0.0001f)
        {
            return false;
        }

        Vector3 across = new(surface.Y, -surface.X, 0);
        Vector3 center = entity.Position;
        // Only tiles are checked, as an approximation: correction is for the shape of the level. A nudge into another
        // entity is left to the engine, which pushes the two apart.
        var tiles = PhysicsLayer.Static;

        // We need to work with distances (because physics engine tolerances are distances), so define motion and
        // distance such that motion*distance = velocity*gameDt.
        Vector3 motion = velocity * gameDt;
        float distance = motion.Length();
        motion /= distance;
        // Probe at least the speculative contact distance. RoomToMove shrinks the box by the contact tolerance, so a
        // short rise that slides up a wall it touches would otherwise see that wall only at its top.
        distance = MathF.Max(distance, Constants.SpeculativeContactDistance);

        // The body is widened across the surface, so the contact is found across the full width of the body.
        var (wideCenter, wideHalfSize) = Widened(center, across, tiles);
        float room = entity.RoomToMove(wideHalfSize, wideCenter, motion, distance, tiles);
        // If the entity can move all the way along velocity*gameDt, don't correct.
        if (room >= distance)
        {
            return false;
        }
        // The cast's box is smaller by one tolerance, so it first touches the contact at room plus one tolerance. Probe
        // one tolerance further, to overlap it.
        var contact = entity.GetNearestContact(wideHalfSize, wideCenter + motion * (room + Entity.ContactTolerance * 2), tiles);
        if (contact is not ContactPoint c || surface.Dot(c.Normal) < 0.999f)
        {
            return false;
        }

        // The sine is deliberate, not a bug: it gives the least cosine allowed between the velocity and a nudge
        // perpendicular to the surface.
        float leastCos = -MathF.Sin(Mathf.DegToRad(maxAngle));
        Vector3[] nudgeDirs = [.. new[] { -across, across }.Where(nudgeDir => velocity.Normalized().Dot(nudgeDir) >= leastCos)];

        // Try the smallest nudges first, so the body moves the least it can.
        for (float nudgeDist = Step; nudgeDist <= maxNudge; nudgeDist += Step)
        {
            foreach (Vector3 nudgeDir in nudgeDirs)
            {
                // A clear path can report slightly less room than the nudge, so allow for the contact tolerance.
                if (entity.RoomToMove(entity.HalfSize, center, nudgeDir, nudgeDist, tiles) < nudgeDist - Entity.ContactTolerance)
                {
                    continue;
                }
                Vector3 nudge = nudgeDir * nudgeDist;
                Vector3 nudgedCenter = center + nudge;
                // If a widened entity, moving from the nudged center along the original vector*gameDt, doesn't hit
                // anything, we've found our correction.
                (wideCenter, wideHalfSize) = Widened(nudgedCenter, across, tiles);
                if (entity.RoomToMove(wideHalfSize, wideCenter, motion, distance, tiles) >= distance)
                {
                    // Move after every entity has stepped, so every controller this tick sees the bodies where they
                    // were. Carried entities move through other entities, and slide along any tile in the way. What
                    // they carry is not moved: a stack is rarely nudged, and an entity carrying one can't jump high.
                    defer.RunAfterEntitySteps(() =>
                    {
                        foreach (Entity carried in entity.Carried)
                        {
                            carried.MoveThroughEntities(carried.Position + nudge, interpolated: true);
                        }
                        entity.MoveTo(nudgedCenter, interpolated: true);
                    });
                    Telemetry.Report(Metric.CornerCorrectionTime, Time.GetTicksMsec() / 1000f);
                    Telemetry.Report(Metric.CornerCorrectionCenter, center.ToVector2());
                    Telemetry.Report(Metric.CornerCorrectionNudge, nudge.ToVector2());
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Returns the center and half size of the body's box, widened across <paramref name="across"/> to the room on
    /// either side. Without the widening, a corner that the box only passes near would be missed, though the engine
    /// can still stop the body at it. The box widens only as far as there is room, since a cast that starts
    /// overlapping anything misses everything. The reach is the speculative contact distance plus two contact
    /// tolerances: one that <see cref="Entity.RoomToMove"/> shrinks the box by, and one of slack.
    /// </summary>
    private (Vector3 Center, Vector2 HalfSize) Widened(Vector3 center, Vector3 across, PhysicsLayer layers)
    {
        float reach = Constants.SpeculativeContactDistance + 2 * Entity.ContactTolerance;
        float before = entity.RoomToMove(entity.HalfSize, center, -across, reach, layers);
        float after = entity.RoomToMove(entity.HalfSize, center, across, reach, layers);
        return (center + (after - before) / 2 * across, entity.HalfSize + (before + after) / 2 * across.ToVector2().Abs());
    }
}
