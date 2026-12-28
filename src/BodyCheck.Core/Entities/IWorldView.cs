namespace BodyCheck.Core.Entities;

/// <summary>
/// The parts of the world that a controller reads and changes. It is given to <see cref="IController{Entity}.Ready"/>
/// once the world is built. A controller reads it each time it needs it, and never once and kept, so that what it sees
/// is current, even in an action that waits across ticks.
/// </summary>
public interface IWorldView
{
    /// <summary>The player in this world.</summary>
    PlayerEntity Player { get; }

    /// <summary>The block that the player spawns and carries.</summary>
    Entity PlayerBlock { get; }

    /// <summary>The mode the game is in, such as playing or in a cutscene.</summary>
    GameMode GameMode { get; }

    /// <summary>
    /// Whether <paramref name="entity"/> takes part in the cutscene that is playing or about to play, such as a dialogue
    /// that is about it. Use this to stop an entity from leaving, or to make it attend to the player.
    /// </summary>
    bool IsCutsceneParticipant(Entity entity);

    /// <summary>The game state, which outlives this world. Read and write entity state through it.</summary>
    IGameState GameState { get; }

    /// <summary>
    /// Removes <paramref name="entity"/> from the world. The entity must be in this world, and can't be the player or
    /// the player's block; otherwise this throws <see cref="ArgumentException"/>. It may be called at any point in a
    /// tick, by a controller or a script, even about the entity whose controller or script calls it, and more than
    /// once. From then on the entity isn't stepped, and scopes about it end. Its <see cref="Entity.IsLive"/> returns
    /// false at once. At the end of the tick, the world unwinds what ran in those scopes while the entity is still
    /// whole, then removes the entity and frees it.
    /// </summary>
    void RemoveEntity(Entity entity);
}
