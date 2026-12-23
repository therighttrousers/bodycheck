using BodyCheck.Core.Entities;
using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck.Core.Controllers;

/// <summary>
/// Opens and closes a vertical door by moving its entity up and down. The controller does nothing between open or
/// close actions. The door is frozen unless an action is moving it. An action unfreezes it, thrusts it until it
/// stops, against its stop or whatever it meets, and freezes it again. The door then counts as opened or closed.
/// </summary>
public sealed class VerticalDoorController : IController<StrainingEntity>
{
    private readonly bool _startsClosed;
    private readonly float _travel;
    private readonly bool _proximityTurnsOn;
    private IWorldView _world = null!;

    private const float CloseStrain = 0f; // Smile when closing
    private const float DefaultStrain = 0.3f; // Serious at rest
    private const float OpenStrain = 1f; // Frown when opening

    /// <param name="entity">The door's entity, which the controller moves.</param>
    /// <param name="startsClosed">
    /// Whether the door starts nearer its close stop than its open stop. That decides only what its first toggle does. The
    /// door stays where the world's data puts it, which may be between its stops.
    /// </param>
    /// <param name="travel">
    /// How far, in tiles, the door moves at most from one stop to the other. It is used only to restore the door's
    /// position, which stops early at whatever is in the way. Should be positive.
    /// </param>
    /// <param name="proximityTurnsOn">
    /// Whether the door turns on when the player comes near. Otherwise, only an action turns it on.
    /// </param>
    public VerticalDoorController(StrainingEntity entity, bool startsClosed, float travel, bool proximityTurnsOn)
    {
        Entity = entity;
        _startsClosed = startsClosed;
        _travel = travel;
        _proximityTurnsOn = proximityTurnsOn;
        entity.Strain = DefaultStrain;
    }

    /// <summary>
    /// Stores the world that the door reads its saved state from, and shows the face if the saved state says the door
    /// is on.
    /// </summary>
    public void Ready(IWorldView world)
    {
        _world = world;
        // The world readies its controllers before it enters the scene tree, so the face's animation tree sees the
        // saved value from its first step. A door that is already on then shows its face without playing turn_on.
        Entity.IsOn = State.IsOn;
    }

    /// <summary>
    /// Moves the door to the position that its last saved action set, without playing the move. The world calls this
    /// once whenever the world is built, before the first tick, after the game state has been restored into it. A door
    /// that hasn't been asked to open or close since the game started stays where the world's data puts it, even
    /// between its stops. A door that has been asked moves at once until it meets its stop, or whatever is in the way,
    /// as an action would.
    /// </summary>
    public void RestoreGameState()
    {
        OpenableAction lastAction = State.LastAction;
        if (lastAction != OpenableAction.None)
        {
            float move = lastAction == OpenableAction.Open ? 1 : -1;
            Entity.MoveAndCollide(new Vector3(0, move * _travel, 0));
        }
    }

    /// <summary>The door's entity, which the controller moves.</summary>
    public StrainingEntity Entity { get; }

    private IGameState.IDoorState State => _world.GameState.GetEntity<IGameState.IDoorState>(Entity.Id);

    /// <summary>
    /// Turns the door on if the player is near and the door turns on by proximity, and keeps animation members updated.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer)
    {
        // Important: This method must not interfere with running async tasks that are opening or closing the door.

        if (_proximityTurnsOn)
        {
            float distance = Maths.Boxes.Distance(
                _world.Player.Position.ToVector2(),
                Entity.Position.ToVector2(),
                _world.Player.HalfSize + Entity.HalfSize);
            if (distance < Features.Current.DoorAutoTurnOnDistance)
            {
                State.IsOn = true;
            }
        }
        // Update animations.
        Entity.IsOn = State.IsOn;
    }

    /// <summary>Turns the door on at once, even during a move.</summary>
    public TickTask TurnOn(ITick tick) => Switch(true);

    /// <summary>
    /// Turns the door off at once, even during a move, which continues. A door that turns on by proximity turns on
    /// again if the player is near.
    /// </summary>
    public TickTask TurnOff(ITick tick) => Switch(false);

    /// <summary>Turns the door off if it is on, and on otherwise, as the other two actions do.</summary>
    public TickTask ToggleOnOff(ITick tick) => Switch(!State.IsOn);

    private TickTask Switch(bool on)
    {
        State.IsOn = on;
        return TickTask.Finished;
    }

    // Queues each open or close behind the one in progress.
    private readonly ReentrantTask _reentry = new(Reentry.Queue);

    /// <summary>
    /// Opens the door if it is closed, and closes it otherwise. Whether the door counts as closed is decided by its
    /// last saved action, or by <c>startsClosed</c> when it has none. Returns a task that finishes when the move ends.
    /// Supply the tick that schedules the move.
    /// </summary>
    public TickTask ToggleOpenClose(ITick tick) => _reentry.Run(() =>
    {
        var lastAction = State.LastAction;
        var closed = lastAction == OpenableAction.None ? _startsClosed : lastAction == OpenableAction.Close;
        return closed ? OpenRun(tick) : CloseRun(tick);
    });

    /// <summary>Opens the door, after any move in progress. Returns a task that finishes when the move ends.</summary>
    public TickTask Open(ITick tick) => _reentry.Run(() => OpenRun(tick));

    /// <summary>Closes the door, after any move in progress. Returns a task that finishes when the move ends.</summary>
    public TickTask Close(ITick tick) => _reentry.Run(() => CloseRun(tick));

    private TickTask OpenRun(ITick tick) => OpenOrClose(tick, 1, OpenableAction.Open, EntityCue.DoorOpened);
    private TickTask CloseRun(ITick tick) => OpenOrClose(tick, -1, OpenableAction.Close, EntityCue.DoorClosed);

    /// <summary>
    /// Moves the door up or down until it stops or runs out of time, and then freezes it. Records the action first, so
    /// that the saved state is right even if the move is interrupted.
    /// </summary>
    private async TickTask OpenOrClose(ITick tick, float move, OpenableAction action, EntityCue cue)
    {
        State.LastAction = action;

        // Stop the move when the door stops being live.
        tick = tick.Scoped(Entity.IsLive);

        // The move begins only after all the entities have stepped in this tick.
        await tick.NextTick();
        float totalTime = tick.Dt;

        // Unfreeze the door, so that the force can move it.
        Entity.Freeze = false;

        bool hadNonzeroVelocity = false;
        Entity.Strain = action == OpenableAction.Open ? OpenStrain : CloseStrain;
        try
        {
            while (totalTime < Features.Current.DoorMaxOpenOrCloseTime)
            {
                // Thrust against gravity, so the door rises (to open) or sinks (to close) with a fraction of its
                // weight. The thrust doesn't change from step to step, so it is a constant force, which lasts until it
                // is removed.
                Entity.ConstantForce = -move * Features.Current.DoorThrustFrac * Entity.Mass * Entity.GetGravity();

                await tick.NextTick();
                totalTime += tick.Dt;

                float speed = Entity.LinearVelocity.Length();
                if (speed >= 0.001f)
                {
                    hadNonzeroVelocity = true;
                }
                // Stop pushing once the door stops moving.
                if (speed < 0.001f)
                {
                    break;
                }
            }
        }
        finally
        {
            Entity.ConstantForce = Vector3.Zero;
            Entity.Freeze = true;
            Entity.Strain = DefaultStrain;
        }

        // Play the cue only if the door moved, so that a door that never moves stays silent.
        if (hadNonzeroVelocity)
        {
            Entity.RaiseCue(cue);
        }
    }
}
