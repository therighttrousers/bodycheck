using Godot;

namespace BodyCheck.State;

/// <summary>
/// The state of the story. The dialogue reads and sets it, as in <c>Story.TheCall.InnerDoorWontCloseReason</c>. It has
/// one property per beat of the story, and each beat is in its own file. The game saves this object as it is.
/// </summary>
public sealed partial class StoryState : RefCounted
{
    /// <summary>The state of the beat The Call.</summary>
    public TheCallBeat TheCall { get; set; } = new();

    /// <summary>The state of the beat First Repair.</summary>
    public FirstRepairBeat FirstRepair { get; set; } = new();
}
