using Godot;

namespace BodyCheck.State;

/// <summary>The state of the beat First Repair. Its properties are saved with the story.</summary>
public sealed partial class FirstRepairBeat : RefCounted
{
    public bool SystemConsoleAskedForPower { get; set; }
    public bool PowerCellDocked { get; set; }
    public bool DoorRefusedToOpen { get; set; }
}
