using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.State;

/// <summary>The data that the player saves: whether it can phase, and whether it can spawn its block.</summary>
public sealed record PlayerData : EntityData
{
    /// <summary>Whether the player can phase. Defaults to true.</summary>
    public bool CanPhase { get; set; } = true;

    /// <summary>Whether the player has the ability to spawn its block. Defaults to true.</summary>
    public bool CanSpawn { get; set; } = true;
}

/// <summary>
/// The player, the entity that the player controls. Its state is kept in the <see cref="PlayerData"/> that it saves.
/// The game owns the player's abilities, so they are public and settable here, and Core reads them only through
/// <see cref="IGameState.IPlayerState"/>.
/// </summary>
public sealed partial class PlayerState(string id, string kindName, PlayerData data)
    : EntityState(id, kindName), IGameState.IPlayerState
{
    /// <summary>The player's data, so that the save file contains the player's state.</summary>
    internal override EntityData Saved => data;

    /// <summary>Whether the player can phase. Setting it changes the ability, which is saved with the game.</summary>
    public bool CanPhase { get => data.CanPhase; set => data.CanPhase = value; }

    /// <summary>
    /// Whether the player has the ability to spawn its block. Setting it changes the ability, which is saved with the
    /// game.
    /// </summary>
    public bool CanSpawn { get => data.CanSpawn; set => data.CanSpawn = value; }

    /// <summary>Gives Core read access to <see cref="CanPhase"/>.</summary>
    bool IGameState.IPlayerState.CanPhase => CanPhase;

    /// <summary>Gives Core read access to <see cref="CanSpawn"/>.</summary>
    bool IGameState.IPlayerState.CanSpawn => CanSpawn;
}
