using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="SpawnAction"/> is tuned. Supply functions that read the current features. Each is called whenever
/// its value is used, so a change takes effect at once.
/// </summary>
public sealed record SpawnTuning
{
    /// <summary>How long, in game seconds, the spawn waits after a spawn before it can spawn again.</summary>
    public required Func<float> CooldownTime { get; init; }
    /// <summary>How long, in game seconds, the spawn waits after a cancelled spawn before it can try again.</summary>
    public required Func<float> CancelCooldownTime { get; init; }
    /// <summary>How the spawned block moves when it appears: at rest, or with the entity's velocity.</summary>
    public required Func<SpawnMotion> Motion { get; init; }

    /// <summary>The tuning for a player's spawn, read from the player's features.</summary>
    public static SpawnTuning Player { get; } = new()
    {
        CooldownTime = () => Features.Current.PlayerSpawnCooldownTime,
        CancelCooldownTime = () => Features.Current.PlayerSpawnCancelCooldownTime,
        Motion = () => Features.Current.PlayerSpawnMotion,
    };
}

/// <summary>
/// Places a block under an entity, and raises the entity when the block needs room. The block starts at the entity's
/// height, as near its center as it fits, and falls until it is under the entity or meets a tile. In the open air it
/// doesn't fall to the ground. The entity then rises by as much as the block fell short: on the ground, by the block's
/// height, and in the open air, not at all. There is only one block, so spawning it moves it from wherever it was. Call
/// <see cref="Apply"/> once per step.
/// </summary>
public sealed class SpawnAction(Entity entity, SpawnTuning tuning)
{
    private float _cooldownLeft;

    /// <summary>
    /// Spawns <paramref name="block"/> when <paramref name="spawns"/> is true and the spawn isn't cooling down, and
    /// counts the cooldown down by the game delta time. The spawn is cancelled when the block doesn't fit beside the
    /// tiles, or the entity has no room to rise onto it. The moves run after every entity has stepped. Until it is
    /// spawned, the block is disabled and hidden, so that it is out of the world. Supply the <paramref name="defer"/>
    /// that the entity steps use.
    /// </summary>
    public void Apply(Entity block, bool spawns, float gameDt, IDefer defer)
    {
        Step(block, spawns, defer);
        _cooldownLeft = Math.Max(0, _cooldownLeft - gameDt);
    }

    private void Step(Entity block, bool spawns, IDefer defer)
    {
        if (!spawns || _cooldownLeft > 0)
        {
            return;
        }

        // No room means the spawn is cancelled, with its shorter cooldown.
        if (SpawnPlace(block) is not (Vector3 place, float rise))
        {
            _cooldownLeft = tuning.CancelCooldownTime();
            entity.RaiseCue(EntityCue.SpawnCancelled);
            return;
        }
        _cooldownLeft = tuning.CooldownTime();

        // A block spawned with the player starts at the player's velocity, so that it moves with the player.
        Vector3 velocity = tuning.Motion() == SpawnMotion.WithPlayer ? entity.LinearVelocity : Vector3.Zero;
        Vector3 center = entity.Position;
        // The moves run after every entity has stepped, as a phase's do, so that every controller this tick sees the
        // bodies where they were.
        defer.RunAfterEntitySteps(() =>
        {
            // Reset the block to a new one, as far as anyone can tell: it is back in the world, level, and moving only
            // as the spawn's motion says.
            block.ProcessMode = Node.ProcessModeEnum.Inherit;
            block.Visible = true;
            block.GlobalTransform = Transform3D.Identity;
            block.LinearVelocity = velocity;
            block.AngularVelocity = Vector3.Zero;
            block.MoveTo(place);
            if (rise > 0)
            {
                entity.MoveTo(center + new Vector3(0, rise, 0));
            }
            block.RaiseCue(EntityCue.Spawned);
        });
    }

    /// <summary>
    /// Returns where the block goes under the entity, and how far the entity must rise so that the block fits, or null
    /// when the block has no room, or the entity has no room to rise onto it. The place is found by casting boxes
    /// against tiles as of the engine's last step, each from where it is clear of them, so that no move starts inside
    /// a tile.
    /// </summary>
    private (Vector3 Place, float Rise)? SpawnPlace(Entity block)
    {
        Vector2 entityHalf = entity.HalfSize;
        Vector2 blockHalf = block.HalfSize;
        Vector3 center = entity.Position;

        // The block is wider than the entity by extra. A box of the entity's width and the block's height at the
        // entity's center is inside the entity, so it is clear of tiles, and how far it can move each way is the room
        // beside it. The casts may come up short by the contact tolerance, so a block that only just fits, as in a
        // shaft one tile wide, counts as fitting, and starts in the middle of the room.
        float extra = 2 * (blockHalf.X - entityHalf.X);
        var side = new Vector2(entityHalf.X, blockHalf.Y);
        float left = entity.RoomToMove(side, center, Vector3.Left, extra, PhysicsLayer.Static);
        float right = entity.RoomToMove(side, center, Vector3.Right, extra, PhysicsLayer.Static);
        if (left + right < extra - Entity.ContactTolerance)
        {
            return null;
        }
        // Center the block when there is just enough room. Otherwise, shift it only as far as the room allows. This
        // doesn't use Math.Clamp, which throws if rounding puts the bounds the wrong way round when the block only just
        // fits.
        float shift = left + right < extra
            ? (right - left) / 2
            : MathF.Min(MathF.Max(0, extra / 2 - left), right - extra / 2);
        Vector3 start = center + new Vector3(shift, 0, 0);

        // The block falls at most until it is under the entity, or until it meets a tile. The entity rises by the part
        // of the drop that the block can't fall.
        float drop = entityHalf.Y + blockHalf.Y;
        float fall = entity.RoomToMove(blockHalf, start, Vector3.Down, drop, PhysicsLayer.Static);
        float rise = drop - fall;
        // The entity needs room above it to rise.
        if (rise > 0 && entity.RoomToMove(entityHalf, center, Vector3.Up, rise, PhysicsLayer.Static) < rise)
        {
            return null;
        }
        return (start - new Vector3(0, fall, 0), rise);
    }
}
