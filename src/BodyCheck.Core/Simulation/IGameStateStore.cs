using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// The game state as the simulation sees it, which can also create the states of entities that are created while a
/// world runs. The game implements it. Controllers and scripts receive it as an <see cref="IGameState"/>, so only the
/// world creates states.
/// </summary>
public interface IGameStateStore : IGameState
{
    /// <summary>
    /// Creates the state of the entity that <paramref name="config"/> describes, from its saved data if there is any.
    /// If the state already exists, it is left as it is. Afterwards, <see cref="IGameState.GetEntity"/> returns it.
    /// </summary>
    void Populate(EntityConfig config);
}
