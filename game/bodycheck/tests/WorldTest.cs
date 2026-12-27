using System;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class WorldTest
{
    [TestCase]
    public void Refuses_rooms_that_overlap_but_not_rooms_that_touch()
    {
        Room first = Room.FromText("First", "P..\n...");
        // Touching starts at x = 3, against first's right edge. Overlapping starts at x = 2, sharing a tile with first.
        Room touching = Room.FromText("Touching", "...", new Vector2I(3, 1));
        Room overlapping = Room.FromText("Overlapping", "...", new Vector2I(2, 1));

        _ = new World("Touch", [first, touching]);
        AssertThrown(() => new World("Overlap", [first, overlapping])).IsInstanceOf<ArgumentException>();
    }

    [TestCase("...", "..P", true)] // The only player is in the second room
    [TestCase("...", "...", false)]
    [TestCase("P..", "..P", false)]
    public void Has_exactly_one_player_across_its_rooms(string first, string second, bool valid)
    {
        World Create() => new("Test", [Room.FromText("First", first), Room.FromText("Second", second, new Vector2I(3, 0))]);

        if (valid)
        {
            _ = Create();
        }
        else
        {
            AssertThrown(() => Create()).IsInstanceOf<ArgumentException>();
        }
    }

    /// <summary>
    /// Two 10 by 10 rooms that meet, each with the default blend of 6 tiles. The point is in the middle of the rows.
    /// </summary>
    [TestCase(10, "Left", 0.5f, "Right", 0.5f)] // On the edge, each room weighs a half
    [TestCase(5, "Left", 1f, null, 0f)] // Beyond the blend, only the left room weighs
    [TestCase(100, "Right", 1f, null, 0f)] // Beyond every blend, the nearest room weighs everything
    public void Weighs_rooms_by_how_far_a_point_is_into_them(
        float x, string first, float firstWeight, string? second, float secondWeight)
    {
        string rows = string.Join("\n", Enumerable.Repeat("..........", 9));
        var world = new World(
            "Test", [Room.FromText("Left", "P.........\n" + rows), Room.FromText("Right", rows + "\n..........", new Vector2I(10, 0))]);

        var weights = world.RoomWeights(new Vector2(x, 5)).Select(near => (near.Room.Name, near.Weight)).ToArray();

        (string, float)[] expected = second is null ? [(first, firstWeight)] : [(first, firstWeight), (second, secondWeight)];
        AssertThat(weights).IsEqual(expected);
    }

    /// <summary>
    /// The left room is 3 by 2, and the right room is also 3 by 2. The second is one tile to the right of the first,
    /// with an empty column between them, and one tile up.
    /// </summary>
    [TestCase]
    public void Puts_tiles_and_starts_at_their_rooms_origins_with_empty_tiles_between()
    {
        Room left = Room.FromText("Left", "#..\n.P.");
        Room right = Room.FromText("Right", "...\nB.#", new Vector2I(4, 1));
        var world = new World("Test", [left, right]);

        AssertThat((world.Size.X, world.Size.Y)).IsEqual((7, 3));
        AssertThat(world.GetTileIndex(Strip.Foreground, 0, 1)).IsEqual(TileIndex.Ground); // Left's '#'
        AssertThat(world.GetTileIndex(Strip.Foreground, 1, 0)).IsEqual(TileIndex.Empty);
        AssertThat(world.GetTileIndex(Strip.Foreground, 6, 1)).IsEqual(TileIndex.Ground); // Right's '#'
        AssertThat(world.GetTileIndex(Strip.Foreground, 5, 2)).IsEqual(TileIndex.Empty);
        AssertThat(world.GetTileIndex(Strip.Foreground, 3, 1)).IsEqual(TileIndex.Empty); // Between the rooms
        AssertThat(world.GetTileIndex(Strip.Foreground, 0, 2)).IsEqual(TileIndex.Empty); // Above the left room

        AssertArray(world.Bodies.Select(config => (config.Kind, config.MapOrigin))).ContainsExactly(
            (BodyKind.Block, new Vector2I(4, 1)));
        AssertThat(world.PlayerStart.MapOrigin).IsEqual(new Vector2I(1, 0));
    }

    /// <summary>
    /// A platform's range ends are the centres at which it touches each wall. Each end is two tiles in from its wall,
    /// since the platform is three tiles wide. The range moves with the room. In its room, the platform's middle can
    /// move from 2.5 to 6.5, which is tiles 2 to 6. The room's origin at (3, 1) puts the range at 5 and 9 in the world.
    /// </summary>
    [TestCase]
    public void Puts_a_platforms_range_at_its_rooms_origin()
    {
        Room platformRoom = Room.FromText("Platform", "#...H...#", new Vector2I(3, 1));
        var world = new World("Test", [Room.FromText("Player", "P.."), platformRoom]);

        var platform = world.Bodies.OfType<BodyConfig.Platform>().Single();
        AssertThat((platform.RangeA, platform.RangeB)).IsEqual((new Vector2I(5, 1), new Vector2I(9, 1)));
    }

    /// <summary>A player start at the origin, one tile wide and two high.</summary>
    private static ControlConfig.PlayerStart Player => new()
    {
        Placement = new() { Id = "player-start", MapOrigin = Vector2I.Zero, MapSize = new Vector2I(1, 2) },
    };

    /// <summary>
    /// A vertical door in column 2, with an open stop above it and a close stop below it, as <see cref="Room"/>
    /// requires.
    /// </summary>
    private static BodyConfig.VerticalDoor Door => new()
    {
        Placement = new() { Id = "door", MapOrigin = new Vector2I(2, 1), MapSize = new Vector2I(1, 3) },
        OpenStop = new Vector2I(2, 4),
        CloseStop = new Vector2I(2, -1),
        ProximityTurnsOn = true,
    };

    /// <summary>A dialogue in column 1, which presents the file File under the title Title.</summary>
    private static ControlConfig.Dialogue Dialogue => new()
    {
        Placement = new() { Id = "dialogue", MapOrigin = new Vector2I(1, 0), MapSize = Vector2I.One },
        File = "File",
        Title = "Title",
    };

    /// <summary>A trigger that starts on and is fired by touch, with a step to the target.</summary>
    private static ControlConfig.Trigger Trigger(string target, TriggerAction action = TriggerAction.Show) => new()
    {
        Placement = new() { Id = "trigger", MapOrigin = new Vector2I(1, 0), MapSize = Vector2I.One },
        Step = new Step(target, action),
        StartsOn = true,
        FiredBy = TriggerFiredBy.Touch,
        Prompt = "Interact",
    };

    /// <summary>A once with a step to the target.</summary>
    private static ControlConfig.Once Once(string target, TriggerAction action = TriggerAction.Show) => new()
    {
        Placement = new() { Id = "once", MapOrigin = new Vector2I(1, 0), MapSize = Vector2I.One },
        Step = new Step(target, action),
    };

    /// <summary>A sequence of the given steps.</summary>
    private static ControlConfig.Sequence Sequence(params Step[] steps) => new()
    {
        Placement = new() { Id = "sequence", MapOrigin = new Vector2I(1, 0), MapSize = Vector2I.One },
        Steps = steps,
    };

    /// <summary>A world of one 3 by 3 room that contains the given configs.</summary>
    private static World WorldOf(params EntityConfig[] configs) =>
        new("Test", [new Room("Test", default, new TileGrid(3, 3), configs)]);

    [TestCase]
    public void Keeps_bodies_apart_from_control_entities_and_finds_each_by_id()
    {
        World world = WorldOf(
            Trigger("sequence", TriggerAction.Run),
            Player,
            Sequence(new Step("dialogue", TriggerAction.Show), new Step("door", TriggerAction.Close)),
            Door,
            Dialogue);

        AssertArray(world.Bodies.Select(config => config.Kind)).ContainsExactly(BodyKind.VerticalDoor);
        AssertArray(world.Controls.Select(config => config.Kind)).ContainsExactly(
            ControlKind.Trigger, ControlKind.PlayerStart, ControlKind.Sequence, ControlKind.Dialogue);
        AssertThat(world.ConfigsById["door"]).IsInstanceOf<BodyConfig.VerticalDoor>();
    }

    /// <summary>
    /// A route is refused when its target is missing, when its target does not respond to the action, or when it leads
    /// back to itself, as the last case does: from the once, through the sequence, and back to the once.
    /// </summary>
    [TestCase("missing", TriggerAction.Show)] // Not in the world
    [TestCase("door", TriggerAction.Show)] // Doesn't respond to Show
    [TestCase("dialogue", TriggerAction.Run)] // Responds to Show only
    [TestCase("trigger", TriggerAction.Run)] // Responds to being turned on and off only
    [TestCase("sequence", TriggerAction.Run)] // Back to the once, through the sequence
    public void Refuses_a_route_that_its_target_cant_run(string target, TriggerAction action) =>
        AssertThrown(() => WorldOf(
                Player, Door, Dialogue, Trigger("dialogue"), Once(target, action),
                Sequence(new Step("once", TriggerAction.Run))))
            .IsInstanceOf<ArgumentException>();

    /// <summary>
    /// A route may lead back to where it started by an action other than Run, since only Run runs an entity's steps.
    /// </summary>
    [TestCase]
    public void Accepts_routes_that_switch_the_entities_they_started_from() =>
        WorldOf(
            Player,
            Trigger("once", TriggerAction.Run),
            Once("sequence", TriggerAction.Run),
            Sequence(new Step("once", TriggerAction.TurnOff), new Step("trigger", TriggerAction.TurnOff)));

    /// <summary>A save point in column 1, one tile wide and two high.</summary>
    private static ControlConfig.SavePoint SavePoint => new()
    {
        Placement = new()
        {
            Id = "save",
            MapOrigin = new Vector2I(1, 0),
            MapSize = new Vector2I(1, 2),
            MapColor = Colors.Cyan,
        },
    };

    /// <summary>A hazard respawn in column 2, one tile wide and two high.</summary>
    private static ControlConfig.HazardRespawn HazardRespawn => new()
    {
        Placement = new()
        {
            Id = "hazard",
            MapOrigin = new Vector2I(2, 0),
            MapSize = new Vector2I(1, 2),
            MapColor = Colors.Purple,
        },
    };

    /// <summary>
    /// The save point gets a trigger, just after it, that activates it when the player comes within reach from the side
    /// or above, so the trigger's bottom is the save point's. The hazard
    /// respawn gets none, because a route already activates it.
    /// </summary>
    [TestCase]
    public void Adds_a_trigger_for_each_save_point_and_hazard_respawn_that_no_route_activates()
    {
        World world = WorldOf(Player, SavePoint, HazardRespawn, Trigger("hazard", TriggerAction.Activate));

        AssertArray(world.Controls.Select(config => config.Id))
            .ContainsExactly("player-start", "save", "save_trigger", "hazard", "trigger");
        var added = (ControlConfig.Trigger)world.ConfigsById["save_trigger"];
        int reach = World.ActivationReach;
        AssertThat((added.MapOrigin, added.MapSize, added.MapColor))
            .IsEqual((new Vector2I(1 - reach, 0), new Vector2I(1 + 2 * reach, 2 + reach), Colors.Cyan));
        AssertThat((added.Step, added.StartsOn, added.FiredBy))
            .IsEqual((new Step("save", TriggerAction.Activate), true, TriggerFiredBy.Touch));
    }

    [TestCase]
    public void Refuses_a_hazard_respawn_that_stands_on_spikes()
    {
        var e = Exceptions.Thrown<ArgumentException>(() => new World(Room.FromText("Test", "....\nZ..P\n^###")));
        AssertString(e.Message).StartsWith("In world 'Test', the hazard respawn 'Test 0,1' in room 'Test' stands on spikes.");
    }

    [TestCase]
    public void Refuses_an_entity_with_the_id_of_an_added_trigger() =>
        AssertThrown(() => WorldOf(
                Player,
                SavePoint,
                Dialogue with { Placement = Dialogue.Placement with { Id = "save_trigger" } }))
            .IsInstanceOf<ArgumentException>();

    [TestCase]
    public void Refuses_two_entities_with_one_id() =>
        AssertThrown(() => WorldOf(Player, Dialogue, Dialogue)).IsInstanceOf<ArgumentException>();


    [TestCase]
    public void Refuses_an_entity_with_an_empty_box() =>
        AssertThrown(() => WorldOf(
                Player with { Placement = Player.Placement with { MapSize = new Vector2I(1, 0) } }))
            .IsInstanceOf<ArgumentException>();
}
