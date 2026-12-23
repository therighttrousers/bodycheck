using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;
using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Turns an entity on and off, and does nothing else. The entity turns on and off by actions and, if it is set to, when
/// the player comes near. Use it for an entity whose animation is all that depends on whether it is on, such as a lamp.
/// </summary>
/// <param name="entity">The entity to turn on and off.</param>
/// <param name="proximityTurnsOn">
/// Whether the entity turns on when the player comes near. Otherwise, only an action turns it on.
/// </param>
public sealed class ProximitySwitchController(SwitchEntity entity, bool proximityTurnsOn) : IController<SwitchEntity>
{
    private readonly bool _proximityTurnsOn = proximityTurnsOn;
    private IWorldView _world = null!;

    /// <summary>
    /// Stores the world that the entity's saved state is read from, and turns the entity on if the saved state says it
    /// is on.
    /// </summary>
    public void Ready(IWorldView world)
    {
        _world = world;
        // The world readies its controllers before it enters the scene tree, so the models' animation tree sees the
        // saved value from its first step. A model that is already on then shows its lights without turning on.
        Entity.IsOn = State.IsOn;
    }

    /// <summary>The entity that this controller turns on and off.</summary>
    public SwitchEntity Entity { get; } = entity;

    private IGameState.ISwitchState State => _world.GameState.GetEntity<IGameState.ISwitchState>(Entity.Id);

    /// <summary>
    /// Turns the entity on if the player is near and the entity turns on by proximity, and updates its animation members.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        if (_proximityTurnsOn)
        {
            float distance = Boxes.Distance(
                _world.Player.Position.ToVector2(),
                Entity.Position.ToVector2(),
                _world.Player.HalfSize + Entity.HalfSize);
            // TODO: Make our own feature for this
            if (distance < Features.Current.LampflyAutoTurnOnDistance)
            {
                State.IsOn = true;
            }
        }
        // Update animations.
        Entity.IsOn = State.IsOn;
    }

    /// <summary>Turns the entity on at once.</summary>
    public TickTask TurnOn(ITick tick) => Switch(true);

    /// <summary>
    /// Turns the entity off at once. An entity that turns on by proximity turns on again if the player is near.
    /// </summary>
    public TickTask TurnOff(ITick tick) => Switch(false);

    /// <summary>Turns the entity off if it is on, and on otherwise, as the other two actions do.</summary>
    public TickTask ToggleOnOff(ITick tick) => Switch(!State.IsOn);

    private TickTask Switch(bool on)
    {
        State.IsOn = on;
        return TickTask.Finished;
    }
}
