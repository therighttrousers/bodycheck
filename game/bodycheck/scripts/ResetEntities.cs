using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck.Scripts;

/// <summary>
/// Moves its entities back to where the world started them over <see cref="Duration"/>, then leaves them at rest.
/// While they move, they collide with nothing, so they pass through whatever is in the way and drop whatever is on
/// them. An entity that another run is already resetting is left to that run.
/// </summary>
public class ResetEntities(IReadOnlyList<Entity> entities) : IScript
{
    /// <summary>The game seconds that the move back takes.</summary>
    private const double Duration = 1;
    /// <summary>The shape of the interpolation easing curve.</summary>
    private const float EaseCurve = -4; // Steep in-out

    /// <summary>
    /// The entities that some run is resetting, in any world. Static, because each run is a new script. Each run
    /// removes the entities it added, even when it is cancelled, as it is when its world is stopped.
    /// </summary>
    private static readonly HashSet<Entity> Resetting = [];

    public async TickTask Run(IScriptWorld world)
    {
        // Each entity moves from where it is when the reset starts. Add claims an entity, and returns false when
        // another run has already claimed it.
        var starts = entities
            .Where(entity => entity.IsLive() && Resetting.Add(entity))
            .ToDictionary(entity => entity, entity => entity.GlobalTransform);
        double startTime = world.Tick.Time;
        try
        {
            foreach (Entity entity in starts.Keys)
            {
                // A kinematic frozen body moves only where it is put, with no gravity or forces.
                entity.FreezeMode = RigidBody3D.FreezeModeEnum.Kinematic;
                entity.Freeze = true;
                // Both are cleared, since the engine makes two bodies collide if either one's mask contains the other's
                // layer.
                entity.CollisionLayer = 0;
                entity.CollisionMask = 0;
            }
            while (true)
            {
                float t = Mathf.Min(1, (float)((world.Tick.Time - startTime) / Duration));
                foreach (var (entity, start) in starts)
                {
                    if (entity.IsLive())
                    {
                        Transform3D transform = Interpolate(start, entity.InitialTransform, Mathf.Ease(t, EaseCurve));
                        entity.GlobalBasis = transform.Basis;
                        // Interpolated, so the visual glides between ticks. MoveTo also turns off the motors that
                        // steady a carried body, which would otherwise pull on its carrier.
                        entity.MoveTo(transform.Origin, interpolated: true);
                    }
                }
                if (t >= 1)
                {
                    break;
                }
                await world.Tick.NextTick();
            }
        }
        finally
        {
            // Runs even when the script is cancelled, so no entity is left frozen and colliding with nothing.
            foreach (Entity entity in starts.Keys)
            {
                // Removed whether or not it is live, so that a freed entity isn't left in the set.
                Resetting.Remove(entity);
                if (!entity.IsLive())
                {
                    continue;
                }
                entity.Freeze = false;
                entity.CollisionLayer = (uint)entity.Tuning.CollisionLayer;
                entity.CollisionMask = (uint)entity.Tuning.CollisionMask;
                entity.LinearVelocity = Vector3.Zero;
                entity.AngularVelocity = Vector3.Zero;
                entity.Sleeping = false;
            }
        }
    }

    /// <summary>
    /// Interpolates linearly between the positions, and spherically between the rotations, of two rigid transforms.
    /// </summary>
    private static Transform3D Interpolate(Transform3D from, Transform3D to, float t) =>
        new(
            new Basis(from.Basis.GetRotationQuaternion().Slerp(to.Basis.GetRotationQuaternion(), t)),
            from.Origin.Lerp(to.Origin, t));
}
