using Godot;

namespace BodyCheck.State;

/// <summary>The state of the story's call. Its properties are saved with the story.</summary>
public sealed partial class TheCallBeat : RefCounted
{
    /// <summary>
    /// The index of the next reason that the inner door gives for not closing. The dialogue (<c>TheCall.dialogue</c>)
    /// sets it. It cycles through 0, 1 and 2, then back to 0, so 0 means the first reason comes next.
    /// </summary>
    public int InnerDoorWontCloseReason { get; set; }
}
