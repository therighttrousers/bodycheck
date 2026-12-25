using Godot;

namespace BodyCheck.State;

/// <summary>The state of the beat The Call. Its properties are saved with the story.</summary>
public sealed partial class TheCallBeat : RefCounted
{
    /// <summary>
    /// The index of the next reason that the inner door gives for not closing. Used by <c>TheCall.dialogue</c>.
    /// </summary>
    public int InnerDoorWontCloseReason { get; set; }

    /// <summary>
    /// How many of the Voice's pleas the player has started to hear, from 0 to 3. The first line of each plea in
    /// <c>TheCall.dialogue</c> sets it, and the call's music follows it.
    /// </summary>
    public int PleasHeard { get; set; }
}
