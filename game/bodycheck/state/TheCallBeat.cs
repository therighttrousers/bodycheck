using Godot;

namespace BodyCheck.State;

/// <summary>The state of the story's call. Its properties are saved with the story.</summary>
public sealed partial class TheCallBeat : RefCounted
{
    /// <summary>
    /// The index of the next reason that the inner door gives for not closing. Used by <c>TheCall.dialogue</c>.
    /// </summary>
    public int InnerDoorWontCloseReason { get; set; }
}
