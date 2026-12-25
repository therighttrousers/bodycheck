using System;

using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.State;

/// <summary>What a save contains of the facility's state.</summary>
public sealed record FacilityData
{
    /// <summary>What the robots do. A new game starts with them asleep.</summary>
    public RobotDisposition RobotDisposition { get; set; } = RobotDisposition.Asleep;
}

/// <summary>
/// The state of the facility as a whole, rather than of one entity in it. Dialogue reads and sets it, as in
/// <c>Facility.RobotDisposition = "Awake"</c>. It is kept in the <see cref="FacilityData"/> that it saves.
/// </summary>
public sealed partial class FacilityState(FacilityData data) : RefCounted, IGameState.IFacilityState
{
    /// <summary>The facility's data, so that the save file contains the facility's state.</summary>
    internal FacilityData Saved => data;

    // A string, because GDScript and dialogue files can't use C# enums.
    /// <summary>
    /// What every robot does: the name of a <see cref="Core.Entities.RobotDisposition"/>. Setting it takes effect on
    /// the robots' next tick. Setting it to any other name throws <see cref="ArgumentException"/>.
    /// </summary>
    public string RobotDisposition
    {
        get => data.RobotDisposition.ToString();
        set => data.RobotDisposition = Enum.Parse<RobotDisposition>(value);
    }

    /// <summary>Gives Core read access to <see cref="RobotDisposition"/>.</summary>
    RobotDisposition IGameState.IFacilityState.RobotDisposition => Saved.RobotDisposition;
}
