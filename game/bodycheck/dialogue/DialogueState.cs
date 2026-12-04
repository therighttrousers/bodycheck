using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.State;

using Godot;
using Godot.Collections;

namespace BodyCheck.Dialogue;

/// <summary>
/// The state that a dialogue file receives while it runs, beside the world's <see cref="GameState"/>. Its scripts read
/// the speaker and the entities through it, and call <see cref="Act"/> to make an entity act. It is a script of its
/// own, not a class nested in <see cref="DialogueBox"/>, because Dialogue Manager finds a C# method only on an object
/// whose script is a C# file.
/// </summary>
public sealed partial class DialogueState : RefCounted
{
    /// <summary>The box that runs the dialogue. Set when the dialogue starts.</summary>
    internal DialogueBox Box { get; init; } = null!;

    /// <summary>
    /// The entities that the dialogue was given, as <see cref="EntityState"/>s. The first one is the speaker.
    /// </summary>
    public Array<EntityState> Entities { get; init; } = [];

    /// <summary>The first entity, which speaks. Null when the dialogue has no entities.</summary>
    public EntityState? Speaker => Entities.Count > 0 ? Entities[0] : null;

    /// <summary>
    /// Requests that an entity run an action, and returns a task that finishes when the action does. The action is a
    /// <see cref="TriggerAction"/>, given by name, such as <c>"Open"</c>. Dialogue files call this to make an entity
    /// act. With <c>$&gt; Act(Speaker, "Open")</c>, the dialogue waits for the action to finish; <c>$&gt;&gt;</c>
    /// doesn't wait.
    /// </summary>
    public Task Act(EntityState entity, string action) => Box.RequestAction(entity, action);
}
