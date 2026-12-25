using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// The data that the player saves: whether it can phase, whether it can spawn its block, whether it can cross between the
/// strips, and its maximum health.
/// </summary>
public sealed record PlayerData : EntityData
{
    /// <summary>Whether the player can phase. Defaults to true.</summary>
    public bool CanPhase { get; set; } = true;

    /// <summary>Whether the player has the ability to spawn its block. Defaults to true.</summary>
    public bool CanSpawn { get; set; } = true;

    /// <summary>Whether the player can cross between the strips. Defaults to true.</summary>
    public bool CanCross { get; set; } = true;

    /// <summary>
    /// The player's health when full, in whole units. Defaults to <see cref="Features.PlayerStartingMaxHealth"/>.
    /// </summary>
    public int MaxHealth { get; set; } = Features.Current.PlayerStartingMaxHealth;
}

/// <summary>
/// The player, the entity that the player controls. Its state is kept in the <see cref="PlayerData"/> that it saves.
/// The game owns the player's abilities and maximum health, so they are public and settable here, and Core reads them
/// only through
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

    /// <summary>
    /// Whether the player can cross between the strips. Setting it changes the ability, which is saved with the game.
    /// </summary>
    public bool CanCross { get => data.CanCross; set => data.CanCross = value; }

    /// <summary>
    /// The player's health when full, in whole units. Setting it changes the maximum, which is saved with the game. It
    /// must be positive. The player heals up to a raised maximum by standing still.
    /// </summary>
    public int MaxHealth { get => data.MaxHealth; set => data.MaxHealth = value; }

    /// <summary>Gives Core read access to <see cref="CanPhase"/>.</summary>
    bool IGameState.IPlayerState.CanPhase => CanPhase;

    /// <summary>Gives Core read access to <see cref="CanSpawn"/>.</summary>
    bool IGameState.IPlayerState.CanSpawn => CanSpawn;

    /// <summary>Gives Core read access to <see cref="CanCross"/>.</summary>
    bool IGameState.IPlayerState.CanCross => CanCross;

    /// <summary>Gives Core read access to <see cref="MaxHealth"/>.</summary>
    int IGameState.IPlayerState.MaxHealth => MaxHealth;
}
