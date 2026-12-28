using System;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;
using BodyCheck.Music;
using BodyCheck.Scripts;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>Tests <see cref="PlacePowerCell"/> with the dock's own scene.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PowerCellTest
{
    private const string DockId = "dock";

    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
    }

    /// <summary>Starts a run of a room with a dock, whose script runs when the player interacts at the start.</summary>
    private static RoomRun Start(GameState state)
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        Room room = RoomRun.RoomOf(rows);
        EntityConfig[] configs =
        [
            new BodyConfig.BackgroundProp
            {
                Placement = new() { Id = DockId, MapOrigin = new Vector2I(4, 1), MapSize = new Vector2I(2, 2) },
                Model = BackgroundPropModel.PowerCellDock,
                ProximityTurnsOn = true,
            },
            new ControlConfig.Script
            {
                Placement = new() { Id = "script", MapOrigin = Vector2I.Zero, MapSize = Vector2I.One },
                ClassName = nameof(PlacePowerCell),
                Entities = [DockId],
            },
            new ControlConfig.Trigger
            {
                Placement = new() { Id = "trigger", MapOrigin = new Vector2I(1, 1), MapSize = new Vector2I(2, 2) },
                Step = new Step("script", TriggerAction.Run),
                StartsOn = true,
                FiredBy = TriggerFiredBy.Interact,
                Prompt = "Interact",
            },
        ];
        return new RoomRun(
            new Room(room.Name, room.Origin, TileGrid.FromText(rows), [.. room.EntityConfigs, .. configs]),
            scripts: new ScriptLibrary(state, new MusicCues()),
            state: state);
    }

    /// <summary>
    /// Interacting puts one power cell at the dock's marker, however often the player interacts, and a loaded game has
    /// it there from the start.
    /// </summary>
    [TestCase]
    public async Task A_power_cell_is_placed_in_its_dock_and_is_there_after_a_load()
    {
        var state = new GameState();
        _run = Start(state);
        string id = PlacePowerCell.PowerCellId(DockId);
        await _run.Tick(RoomRun.Idle, 10);
        AssertThat(_run.Node.Entities.ContainsKey(id)).IsFalse();

        await Interact();
        Entity cell = _run.Node.Entities[id];
        AssertAtMarker(cell);
        await Interact();
        AssertThat(_run.Node.EntitiesOf(BodyKind.PowerCell)).ContainsExactly(cell);
        AssertAtMarker(cell);

        SaveData save = state.ToSave(DateTimeOffset.Now, areaName: null);
        _run.Free();
        _run = Start(new GameState(save));
        AssertAtMarker(_run.Node.Entities[id]);
    }

    private async Task Interact()
    {
        await _run!.Tick(new PlayerInput(InteractHeld: true), 2);
        await _run.Tick(RoomRun.Idle, 2);
    }

    private void AssertAtMarker(Entity cell)
    {
        var marker = (Node3D)_run!.Node.Entities[DockId].FindChild("PowerCellMarker", owned: false);
        AssertThat(cell.GlobalPosition.DistanceTo(marker.GlobalPosition)).IsLess(0.001f);
    }
}
