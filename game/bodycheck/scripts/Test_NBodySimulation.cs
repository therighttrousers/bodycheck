using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Scripts;

/// <summary>
/// A test script that moves the entities it receives under their mutual gravity, as an N-body simulation. It removes
/// any entity that escapes, and it ends when none are live. This serves as a check on the scripting system, ensuring
/// that scripts can control multiple entities, run for unbounded time without leaking resources, and stop when
/// relevant entities are removed.
/// </summary>
/// <param name="entities">
/// The bodies to simulate. Each should have a positive <see cref="RigidBody3D.Mass"/>, since the speeds divide by it.
/// </param>
public class Test_NBodySimulation(IReadOnlyList<Entity> entities) : IScript
{
    /// <summary>The gravitational constant, in game units rather than SI units.</summary>
    private const float G = 25;

    /// <summary>
    /// The distance, in tiles, from the centre of mass at the start of the run beyond which an entity is removed. The
    /// centre isn't updated as bodies move or are removed. Twenty tiles is about far enough to leave the room.
    /// </summary>
    private const float Escape = 20;

    /// <summary>
    /// Starts each entity roughly in orbit around the centre of mass, with the speed a circular orbit would need, given
    /// the inward part of the pull from the others. Then runs the simulation. Gravity and friction are turned off for
    /// each entity, but bodies still collide with each other and with the room.
    /// </summary>
    public async TickTask Run(IScriptWorld world)
    {
        foreach (var e in entities)
        {
            e.GravityScale = 0;
            e.PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0 };
        }

        var centerOfMass = entities.Aggregate(Vector3.Zero, (p, e) => p + e.Mass * e.Position) / entities.Sum(e => e.Mass);
        foreach (var e in entities)
        {
            Vector3 r = e.Position - centerOfMass;
            float pull = -ForceOn(e).Dot(r.Normalized()); // toward the center
            float speed = Mathf.Sqrt(Mathf.Max(0, pull * r.Length() / e.Mass));
            // The orbit speed for a circle of radius r under this pull. Its direction is perpendicular to r.
            e.LinearVelocity = speed * Vector3.Back.Cross(r.Normalized());
        }
        // The orbits give the system a net momentum. Subtracting its mean velocity keeps the centre of mass still.
        // This must follow the loop above, since it averages the orbit velocities that the loop sets.
        var drift = entities.Aggregate(Vector3.Zero, (p, e) => p + e.Mass * e.LinearVelocity) / entities.Sum(e => e.Mass);
        foreach (var e in entities)
        {
            e.LinearVelocity -= drift;
        }

        // Add another block to test entity creation.
        var createdEntity = world.CreateEntity(new EntityConfig.Block()
        {
            Placement = new()
            {
                Id = "test-nbody-simulation-created-block",
                MapOrigin = Vector2I.Zero,
                MapSize = new Vector2I(1, 1),
            },
        });
        createdEntity.Position = centerOfMass;
        createdEntity.GravityScale = 0;
        createdEntity.PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0 };

        entities = [.. entities, createdEntity];

        await world.Tick.While(
            () => entities.Any(e => e.IsLive()),
            () =>
            {
                // Remove escaped bodies before applying forces, so that a removed body no longer pulls on the others.
                foreach (var e in entities.Where(e => e.IsLive() && e.Position.DistanceTo(centerOfMass) > Escape))
                {
                    world.RemoveEntity(e);
                }
                // ForceOn reads this list, so reassigning it changes which bodies pull.
                entities = [.. entities.Where(e => e.IsLive())];
                // Godot clears applied forces after each physics step, so the force is applied on every tick.
                foreach (var e in entities)
                {
                    e.ApplyCentralForce(ForceOn(e));
                }
            });
    }

    /// <summary>
    /// Gets the net gravitational force on <paramref name="entity"/> from every other body in the list. The force
    /// follows Newton's law of gravitation, with the inverse square of the distance.
    /// </summary>
    private Vector3 ForceOn(Entity entity)
    {
        var force = Vector3.Zero;
        foreach (var other in entities)
        {
            // A body doesn't pull on itself.
            if (ReferenceEquals(entity, other)) continue;
            var dp = other.Position - entity.Position;
            force += G * entity.Mass * other.Mass / dp.LengthSquared() * dp.Normalized();
        }
        return force;
    }
}
