using System.Collections.Generic;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck.Scripts;

/// <summary>
/// Puts its entities back where the world started them, and stops them moving. It finishes at once.
/// </summary>
public class ResetEntities(IReadOnlyList<Entity> entities) : IScript
{
    public TickTask Run(IScriptWorld world)
    {
        foreach (var entity in entities)
        {
            if (!entity.IsLive())
            {
                continue;
            }
            entity.GlobalBasis = entity.InitialTransform.Basis;
            // MoveTo after the basis, because it resets physics interpolation, so the visual snaps.
            entity.MoveTo(entity.InitialTransform.Origin);
            entity.LinearVelocity = Vector3.Zero;
            entity.AngularVelocity = Vector3.Zero;
            entity.Sleeping = false;
        }
        return TickTask.Finished;
    }
}
