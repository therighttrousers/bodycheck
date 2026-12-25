using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Moves an entity between the foreground strip and the background strip. The move is instant, so the entity is never
/// between the strips, and doesn't change the entity's velocity. The entity drops whatever it carries. Call
/// <see cref="Apply"/> on each step that the entity should try to cross.
/// </summary>
public sealed class CrossAction(Entity entity)
{
    /// <summary>
    /// Crosses to the other strip, unless a tile or another entity blocks the entity. Returns whether there was room to
    /// cross. The move runs after every entity has stepped. Supply the <paramref name="defer"/> that the entity steps
    /// use.
    /// </summary>
    public bool Apply(IDefer defer)
    {
        float z = entity.Strip.Other.Z;
        float distance = MathF.Abs(z - entity.Position.Z);
        Vector3 direction = z < entity.Position.Z ? Vector3.Forward : Vector3.Back;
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
            entity.MoveTo(entity.Position with { Z = z });
            entity.RaiseCue(EntityCue.Crossed);
        });
        return true;
    }
}
