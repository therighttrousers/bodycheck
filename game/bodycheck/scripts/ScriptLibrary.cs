using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Music;
using BodyCheck.State;

namespace BodyCheck.Scripts;

/// <summary>
/// Finds and creates scripts by class name. A script is a non-abstract class in this namespace that implements
/// <see cref="IScript"/>. A level names a script by its class name without the namespace, matched case-sensitively,
/// so that levels can name scripts briefly.
/// <para>
/// A script needs exactly one public constructor. It receives the entities it runs on, matched to its parameters as
/// <see cref="ScriptArguments"/> defines. A parameter of type <see cref="GameState"/> or <see cref="MusicCues"/>
/// receives the library's, so that a script can read the story and cue music.
/// </para>
/// </summary>
/// <param name="gameState">The game's state, for the scripts that read or change it.</param>
/// <param name="musicCues">The event cues, for the scripts that cue music.</param>
public sealed class ScriptLibrary(GameState gameState, MusicCues musicCues) : IScriptLibrary
{
    /// <summary>
    /// Reports whether the named script exists and can receive entities of these types. Check with this before calling
    /// <see cref="Create"/>.
    /// </summary>
    public bool Contains(string className, IReadOnlyList<Type> entityTypes) =>
        Find(className) is Type type && ScriptArguments.Constructor(type, entityTypes, Service) is not null;

    /// <summary>
    /// Creates the named script, giving it the entities that its constructor receives. Throws when the script doesn't
    /// exist or can't receive these entities.
    /// </summary>
    public IScript Create(string className, IReadOnlyList<Entity> entities)
    {
        Type type = Find(className) ?? throw new ArgumentException($"{className} isn't a script.", nameof(className));
        var constructor = ScriptArguments.Constructor(type, [.. entities.Select(entity => entity.GetType())], Service)
            ?? throw new ArgumentException($"{className} can't receive these entities.", nameof(entities));
        return (IScript)constructor.Invoke(ScriptArguments.For(constructor, entities, Service));
    }

    /// <summary>Returns the service that a script's parameter of <paramref name="type"/> receives, or null.</summary>
    private object? Service(Type type) =>
        type == typeof(GameState) ? gameState : type == typeof(MusicCues) ? musicCues : null;

    /// <summary>Finds the script class with this name in this namespace, or returns null when there is none.</summary>
    private static Type? Find(string className)
    {
        Type? type = typeof(ScriptLibrary).Assembly.GetType($"{typeof(ScriptLibrary).Namespace}.{className}");
        return type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IScript)) ? type : null;
    }
}
