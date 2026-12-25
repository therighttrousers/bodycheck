using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// How a <see cref="WakeAction"/> is tuned. The values are part of how a kind of entity is designed, so its controller
/// supplies them. They aren't features, so unlike other tunings, this one has plain values instead of functions.
/// </summary>
public sealed record WakeTuning
{
    /// <summary>
    /// How long, in game seconds, the entity spends waking before it moves. Choose it to look right with the entity's
    /// waking animation. It doesn't have to match the animation's length.
    /// </summary>
    public required float WakingDuration { get; init; }
    /// <summary>
    /// How long, in game seconds, the entity takes to move from <see cref="AsleepZ"/> to <see cref="AwakeZ"/>. If it is
    /// 0, the entity moves there at once.
    /// </summary>
    public required float MovingDuration { get; init; }
    // TODO: Determine whether we need AsleepFrozen
    // TODO: Determine whether we need AwakeNotFrozen
    // TODO: Determine whether we even want WakeAction to change RigidBody3D.Freeze
    // /// <summary>Whether to freeze the entity when it's asleep.</summary>
    // public required Func<bool> AsleepFrozen { get; init; }
    /// <summary>
    /// The entity's Z while it is asleep: <see cref="Constants.BackgroundZ"/>, or 0 for the playable area.
    /// </summary>
    public required float AsleepZ { get; init; }
    /// <summary>The entity's Z once it is awake, as for <see cref="AsleepZ"/>.</summary>
    public required float AwakeZ { get; init; }
}

/// <summary>
/// Puts an entity to sleep and wakes it. A sleeping entity that is told to wake spends time waking, then moves along Z to
/// where it is awake. One that is told to sleep does so at once. Call <see cref="SetWakeState"/> once, when the world
/// restores the game state, and then <see cref="Apply"/> once per step. The action owns the entity's Z, so nothing else
/// should set it.
/// </summary>
public sealed class WakeAction(Entity entity, WakeTuning tuning)
{
    private WakeState _state;
    private float _stateTime;

    /// <summary>
    /// Puts the entity straight into its place, awake or asleep, with no waking or moving. Returns the state it is in. It
    /// moves the entity at once, so call it only from <see cref="IController{TEntity}.RestoreGameState"/>.
    /// </summary>
    public WakeState SetWakeState(bool awake)
    {
        if (awake)
        {
            SetAwake();
        }
        else
        {
            SetAsleep();
        }
        return _state;
    }

    private void SetAwake()
    {
        _state = WakeState.Awake;
        _stateTime = 0;
        entity.MoveTo(entity.Position with { Z = tuning.AwakeZ }, true);
    }

    private void SetAsleep()
    {
        _state = WakeState.Asleep;
        _stateTime = 0;
        entity.MoveTo(entity.Position with { Z = tuning.AsleepZ }, true);
    }

    /// <summary>
    /// Advances the waking by one step, and returns the state that the entity is in. Supply whether it should be awake,
    /// the game delta time, and the <paramref name="defer"/> that the entity steps use.
    /// </summary>
    public WakeState Apply(bool awake, float gameDt, IDefer defer)
    {
        if (!awake)
        {
            if (_state != WakeState.Asleep)
            {
                _state = WakeState.Asleep;
                _stateTime = 0;
                MoveToZ(tuning.AsleepZ, defer);
            }
            return _state;
        }

        _stateTime += gameDt;

        if (_state == WakeState.Awake)
        {
            return _state;
        }

        // At this point, _state != WakeState.Awake and awake == true.

        // Make all remaining state transitions ASAP, so if the duration of Waking or Moving is 0, the action is
        // never in that state.
        if (_state == WakeState.Asleep)
        {
            _state = WakeState.Waking;
            _stateTime = 0;
        }
        if (_state == WakeState.Waking && _stateTime >= tuning.WakingDuration)
        {
            _state = WakeState.Moving;
            _stateTime = 0;
        }
        if (_state == WakeState.Moving && _stateTime >= tuning.MovingDuration)
        {
            _state = WakeState.Awake;
            _stateTime = 0;
            // The last step of the move, and the whole move if its duration is 0.
            MoveToZ(tuning.AwakeZ, defer);
        }

        if (_state == WakeState.Moving)
        {
            MoveToZ(Mathf.Lerp(tuning.AsleepZ, tuning.AwakeZ, _stateTime / tuning.MovingDuration), defer);
        }

        return _state;
    }

    // Reads the position when the move runs, so that another move queued in the same tick isn't undone.
    private void MoveToZ(float z, IDefer defer) =>
        defer.RunAfterEntitySteps(() => entity.MoveTo(entity.Position with { Z = z }, interpolated: true));
}
