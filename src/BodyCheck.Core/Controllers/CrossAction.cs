using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Moves an entity between the foreground strip and the background strip. The move is instant and leaves the entity's
/// velocity unchanged, so the entity is always in one strip or the other, and its Z says which. Whatever the entity
/// carries stays behind. Call <see cref="Apply"/> on each step that the entity should try to cross.
/// </summary>
public sealed class CrossAction(Entity entity)
{
    /// <summary>
    /// Crosses to <paramref name="strip"/>, unless a tile or another entity is in the way. Returns whether the way
    /// was clear, which is also true if the entity is already in that strip. The move runs after every entity has
    /// stepped. Supply the <paramref name="defer"/> that the entity steps use.
    /// </summary>
    public bool Apply(Strip strip, IDefer defer)
    {
        if (entity.Strip == strip)
        {
            return true;
        }

        float distance = MathF.Abs(strip.Z - entity.Position.Z);
        Vector3 direction = strip.Z < entity.Position.Z ? Vector3.Forward : Vector3.Back;
        // A check for overlaps at the destination isn't enough: the tiles' collider is a surface, so a box that is
        // wholly inside the tiles overlaps nothing. The cast meets the surface on the way in.
        float room = entity.RoomToMove(
            entity.HalfSize, entity.Position, direction, distance, PhysicsLayer.DefaultCollisionMask);
        if (room < distance)
        {
            return false;
        }

        // Reads the position when the move runs, so that another move queued in the same tick isn't undone.
        defer.RunAfterEntitySteps(() =>
        {
            entity.MoveTo(entity.Position with { Z = strip.Z });
            entity.RaiseCue(EntityCue.Crossed);
        });
        return true;
    }
}
