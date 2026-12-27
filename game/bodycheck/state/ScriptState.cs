using BodyCheck.Core.Entities;

namespace BodyCheck.State;

/// <summary>The saved state of a script entity: whether its script has finished.</summary>
public sealed record ScriptData : EntityData
{
    /// <summary>Whether a run of the script has finished since the game started.</summary>
    public bool HasFinished { get; set; }
}

/// <summary>
/// The state of a script entity, contained in the <see cref="ScriptData"/> that it saves. The entity's runner is its
/// only writer, through Core's view (<see cref="IGameState.IScriptState"/>). The game's own view only reads it.
/// </summary>
public sealed partial class ScriptState(string id, string kindName, ScriptData data)
    : EntityState(id, kindName), IGameState.IScriptState
{
    /// <summary>The script's data, so that the save file contains the script's state.</summary>
    internal override EntityData Saved => data;

    /// <inheritdoc cref="IGameState.IScriptState.HasFinished"/>
    public bool HasFinished => data.HasFinished;

    /// <summary>Gives Core access to <see cref="HasFinished"/>, which it reads and sets.</summary>
    bool IGameState.IScriptState.HasFinished { get => data.HasFinished; set => data.HasFinished = value; }
}
