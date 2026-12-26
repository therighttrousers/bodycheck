namespace BodyCheck.Core.Entities;

/// <summary>
/// Drives an entity each tick, such as the player's or a robot's behaviour. A controller is built for one entity. It
/// acts on that entity only with forces, impulses, the motors its kind of body has, and actions it defers. It
/// implements the actions in <see cref="IActionTarget"/> that the entity responds to.
/// </summary>
public interface IController<out TEntity> : IActionTarget where TEntity : Entity
{
    /// <summary>
    /// The entity this controller drives. It is the entity whose
    /// <see cref="BodyCheck.Core.Entities.Entity.Controller"/> is set to this controller.
    /// </summary>
    public TEntity Entity { get; }

    /// <summary>
    /// Called once, as soon as the whole world has entered the scene tree, or at once for an entity added to a world
    /// in the tree. It comes before any animation tree advances, and before any <see cref="Apply"/>,
    /// <see cref="ApplyPaused"/> or action. Receives the world, which the controller reads other entities and the game
    /// state from. Store the world if the controller needs it later, and read it each time, rather than copying what it
    /// sees once, so that what it sees is current.
    /// </summary>
    /// <remarks>
    /// Put all initialization that depends on the game state here, such as an entity's animation properties, or a
    /// door's open or closed position. The game state outlives the world, and a rebuilt world starts from its data, so
    /// put back what the state says has happened, rather than replaying it. Move the entity at once, to where it is at
    /// rest, because the next frame shows it there. It can collide with every other entity, but only those that started
    /// lower are sure to be in their final places.
    /// </remarks>
    public void Ready(IWorldView world)
    {
    }

    /// <summary>
    /// Called on the tick, before the controller steps, when the game mode differs from the one the world last stepped
    /// its controllers in, changing from <paramref name="from"/> to <paramref name="to"/>. Going to the menu or the map
    /// and back is no change. It is called for every change, including the slowdown and pause for a phase, so a
    /// controller should test for the modes it cares about. Override this to reset state that must not carry across the
    /// change.
    /// </summary>
    public void GameModeChanged(GameMode from, GameMode to)
    {
    }

    /// <summary>
    /// Steps the entity's behaviour once per tick, before the engine's step. Receives the tick's length in game time,
    /// which the time scale shortens, and in real time, which it doesn't, and the defer for changes that must wait
    /// until the entities have stepped. Called only while controllers are enabled.
    /// </summary>
    public void Apply(float gameDt, float realDt, IDefer defer);

    /// <summary>
    /// Whether the controller asks the game to pause, such as while a phase is aimed. While it does, the pause calls
    /// <see cref="ApplyPaused"/> instead of <see cref="Apply"/>.
    /// </summary>
    public bool RequestsPause => false;

    /// <summary>
    /// Steps the entity once while the game is paused because a controller asked, when game time doesn't pass. The
    /// engine doesn't step then, so forces and impulses applied wait until play resumes. Receives the tick's length in
    /// real time and the defer. Override this for input that must still work while paused, such as aiming.
    /// </summary>
    public void ApplyPaused(float realDt, IDefer defer)
    {
    }
}
