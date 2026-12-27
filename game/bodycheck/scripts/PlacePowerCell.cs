using System;

using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Scripts;

/// <summary>
/// Creates a power cell in a dock, where the dock's model has a node named <see cref="MarkerName"/>. It does nothing if
/// the dock already has one. The power cell is back in the dock when a saved game is loaded.
/// </summary>
/// <param name="dock">The dock, whose model must have the marker.</param>
public class PlacePowerCell(SwitchEntity dock) : IScript
{
    /// <summary>The name of the node in the dock's model that is where the power cell goes.</summary>
    private const string MarkerName = "PowerCellMarker";

    /// <summary>The id of the power cell in the dock with id <paramref name="dockId"/>.</summary>
    public static string PowerCellId(string dockId) => $"{dockId}_power_cell";

    public TickTask Run(IScriptWorld world)
    {
        Place(world);
        return TickTask.Finished;
    }

    public void Restore(IScriptWorld world) => Place(world);

    private void Place(IScriptWorld world)
    {
        string id = PowerCellId(dock.Id);
        if (world.Entities.ContainsKey(id))
        {
            return;
        }
        // The model was added by code, so it has no owner, and a search of owned nodes would skip it.
        var marker = dock.FindChild(MarkerName, owned: false) as Node3D
            ?? throw new InvalidOperationException($"The model of {dock.Id} has no {MarkerName}.");
        world.CreateEntity(
            new BodyConfig.PowerCell
            {
                Placement = new()
                {
                    Id = id,
                    // The marker decides where the power cell starts, so the box only has to be valid.
                    MapOrigin = Vector2I.Zero,
                    MapSize = Vector2I.One,
                },
            },
            marker.GlobalTransform);
    }
}
