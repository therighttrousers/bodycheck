using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Levels;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class LdtkReaderTest
{
    /// <summary>
    /// A project file with one world, named Test, that contains the given levels. The project has multi-worlds on, and
    /// it is the only file there is to read.
    /// </summary>
    private static Func<string, string> Project(string levels) => Project([("Test", levels)]);

    /// <summary>
    /// A project file with one world for each name received, and each world contains its levels. The project has
    /// multi-worlds on, and it is the only file there is to read.
    /// </summary>
    private static Func<string, string> Project((string Name, string Levels)[] worlds) =>
        ProjectFile(string.Join(", ", worlds.Select(world =>
            $$"""{ "identifier": "{{world.Name}}", "levels": [ {{world.Levels}} ] }""")), levels: "");

    /// <summary>A reader that serves test.ldtk, with the given worlds and levels, and no other file.</summary>
    private static Func<string, string> ProjectFile(string worlds, string levels) =>
        new Dictionary<string, string>
        {
            ["test.ldtk"] = $$"""{ "jsonVersion": "1.5.3", "worlds": [ {{worlds}} ], "levels": [ {{levels}} ] }""",
        }.GetValueOrDefault!;

    /// <summary>Reads the project, and returns its only world.</summary>
    private static World ReadOne(Func<string, string> readFile) =>
        LdtkReader.ReadWorlds("test.ldtk", readFile).Single();

    /// <summary>
    /// The JSON for a level of <paramref name="width"/> by <paramref name="height"/> tiles, at
    /// <paramref name="worldX"/> and <paramref name="worldY"/> pixels. Its layers are in the project file, not in a
    /// separate level file. Its pixel width is width times 16, unless <paramref name="pxWid"/> is given, for a level
    /// whose width in pixels differs from its layers' width. The indices in <paramref name="solid"/> and
    /// <paramref name="boundary"/> are the tiles that are set, counted from the top left in reading order.
    /// <paramref name="exceptions"/> are the values of every tile of the BackgroundExceptions layer, which has none by
    /// default. The level contains the entities and control entities it receives, and its Environment,
    /// EnvironmentBlend, Area and MusicVolume fields have the values given, which default to Default, 6, None and 1.
    /// </summary>
    private static string Level(
        int worldX, int worldY, string entities = "", int[]? solid = null, int width = 20, int height = 15,
        int? pxWid = null, int worldDepth = 0, string identifier = "Test", string control = "", int[]? boundary = null,
        string environment = "Default", string environmentBlend = "6", string area = "None",
        string musicVolume = "1", int[]? exceptions = null)
    {
        string Grid(int[]? set)
        {
            int[] values = new int[width * height];
            foreach (int i in set ?? [])
            {
                values[i] = 1;
            }
            return string.Join(", ", values);
        }
        return $$"""
            { "identifier": "{{identifier}}", "pxWid": {{pxWid ?? width * 16}}, "pxHei": {{height * 16}}, "worldX": {{worldX}}, "worldY": {{worldY}},
              "worldDepth": {{worldDepth}}, "externalRelPath": null,
              "fieldInstances": [
                { "__identifier": "Environment", "__value": "{{environment}}" },
                { "__identifier": "EnvironmentBlend", "__value": {{environmentBlend}} },
                { "__identifier": "Area", "__value": "{{area}}" },
                { "__identifier": "MusicVolume", "__value": {{musicVolume}} } ],
              "layerInstances": [
                { "__identifier": "SolidGeometry", "__type": "IntGrid", "__cWid": {{width}}, "__cHei": {{height}}, "__gridSize": 16,
                  "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                  "intGridCsv": [{{Grid(solid)}}], "entityInstances": [] },
                { "__identifier": "BackgroundExceptions", "__type": "IntGrid", "__cWid": {{width}}, "__cHei": {{height}}, "__gridSize": 16,
                  "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                  "intGridCsv": [{{string.Join(", ", exceptions ?? new int[width * height])}}], "entityInstances": [] },
                { "__identifier": "CameraBoundary", "__type": "IntGrid", "__cWid": {{width}}, "__cHei": {{height}}, "__gridSize": 16,
                  "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                  "intGridCsv": [{{Grid(boundary)}}], "entityInstances": [] },
                { "__identifier": "Entities", "__type": "Entities", "__cWid": {{width}}, "__cHei": {{height}}, "__gridSize": 16,
                  "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                  "intGridCsv": [], "entityInstances": [ {{entities}} ] },
                { "__identifier": "Control", "__type": "Entities", "__cWid": {{width}}, "__cHei": {{height}}, "__gridSize": 16,
                  "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                  "intGridCsv": [], "entityInstances": [ {{control}} ] } ] }
            """;
    }

    /// <summary>
    /// A player start in the top row, one tile in from the left. A world needs exactly one, so most tests include it.
    /// </summary>
    private const string PlayerStart =
        """{ "__identifier": "PlayerStart", "__pivot": [0, 0], "px": [16, 0], "width": 16, "height": 16, "__smartColor": "#2CE8F5", "iid": "p", "fieldInstances": [] }""";

    /// <summary>Reads the game's own project file, so that a broken level in it fails here.</summary>
    [TestCase]
    public void Reads_the_game_worlds()
    {
        string path = ProjectSettings.GlobalizePath("res://levels/main.ldtk");

        AssertArray(LdtkReader.ReadWorlds(path, File.ReadAllText)).IsNotEmpty();
    }

    /// <summary>
    /// Each world's rooms are placed from that world's own origin, so the second world's only room starts at 0, 0.
    /// </summary>
    [TestCase]
    public void Reads_each_world_named_after_it()
    {
        IReadOnlyList<World> worlds = LdtkReader.ReadWorlds("test.ldtk", Project(
            [("First", Level(0, 0, PlayerStart)), ("Second", Level(320, 0, PlayerStart))]));

        AssertArray(worlds.Select(world => world.Name)).ContainsExactly("First", "Second");
        AssertThat(worlds[1].Rooms.Single().Origin).IsEqual(Vector2I.Zero);
    }

    /// <summary>
    /// Checks where two levels are placed, and how their tiles, camera boundary and entities are read, in room
    /// coordinates. The upper level is to the left of and above the lower one, so the world is 2 by 2 levels, two of
    /// them missing. LDtk counts pixels down from the top, so each room's origin counts up from the bottom of the
    /// world.
    /// </summary>
    [TestCase]
    public void Reads_each_level_into_a_room_at_its_place_on_the_grid()
    {
        // The robot's pivot is at the bottom middle of its box, so its foot is on the level's bottom edge.
        const string robot =
            """{ "__identifier": "RobotBasic", "__pivot": [0.5, 1], "px": [8, 240], "width": 16, "height": 16, "__smartColor": "#FEAE34", "iid": "r", "fieldInstances": [] }""";
        World world = ReadOne(Project(
            Level(-320, 0, robot, solid: [0], boundary: [1], identifier: "Upper") + ", "
            + Level(0, 240, PlayerStart, identifier: "Lower")));

        AssertArray(world.Rooms.Select(room => room.Name)).ContainsExactly("Upper", "Lower");
        Room upper = world.Rooms[0];
        Room lower = world.Rooms[1];

        AssertThat(upper.Origin).IsEqual(new Vector2I(0, 15));
        AssertThat(upper.GetTileIndex(Strip.Foreground, 0, 14)).IsEqual(TileIndex.Ground); // Its top left tile
        AssertThat(upper.GetTileIndex(Strip.Foreground, 1, 14)).IsEqual(TileIndex.Empty);
        AssertThat(upper.IsCameraBoundary(1, 14)).IsTrue(); // Its top row's second tile
        AssertThat(upper.IsCameraBoundary(0, 14)).IsFalse();
        AssertThat(world.IsCameraBoundary(1, 29)).IsTrue(); // The same, in the world
        var robotConfig = (BodyConfig)upper.EntityConfigs.Single();
        AssertThat((robotConfig.Kind, robotConfig.MapOrigin)).IsEqual((BodyKind.Robot, new Vector2I(0, 0)));

        AssertThat(lower.Origin).IsEqual(new Vector2I(20, 0));
        var playerConfig = (ControlConfig)lower.EntityConfigs.Single();
        AssertThat((playerConfig.Kind, playerConfig.MapOrigin)).IsEqual((ControlKind.PlayerStart, new Vector2I(1, 14)));
    }

    /// <summary>
    /// Levels can be any size, and sit on any whole tiles. Each room keeps its own size and grid. The big level is 40
    /// by 30 tiles. A small one, 7 by 5, sits beside it, one tile to the right of the big one and three tiles down from
    /// its top.
    /// </summary>
    [TestCase]
    public void Reads_levels_of_any_size_anywhere_on_whole_tiles()
    {
        World world = ReadOne(Project(
            Level(0, 0, width: 40, height: 30, solid: [40 * 29], identifier: "Big") + ", "
            + Level(656, 48, PlayerStart, width: 7, height: 5, identifier: "Small")));

        Room big = world.Rooms[0];
        Room small = world.Rooms[1];
        AssertThat((big.Origin, big.Size)).IsEqual((Vector2I.Zero, new Vector2I(40, 30)));
        AssertThat(big.GetTileIndex(Strip.Foreground, 0, 0)).IsEqual(TileIndex.Ground); // Its bottom left tile
        // Pixel 656 is tile 41. Pixel 480 is the world's bottom, 30 tiles down. The small level's bottom is at pixel
        // 128 (48 plus 5 tiles), which is 22 tiles above the world's bottom.
        AssertThat((small.Origin, small.Size)).IsEqual((new Vector2I(41, 22), new Vector2I(7, 5)));
        AssertThat(small.EntityConfigs.Single().MapOrigin).IsEqual(new Vector2I(1, 4));
    }

    [TestCase]
    public void Reads_each_levels_environment_by_name_and_its_blend()
    {
        Room room = ReadOne(Project(Level(0, 0, PlayerStart, environment: "Outside", environmentBlend: "0"))).Rooms.Single();

        AssertThat((room.Environment, room.EnvironmentBlend)).IsEqual((RoomEnvironment.Outside, 0f));
        // Each of these levels is invalid: an unknown environment, a negative blend, and a blend with no value.
        foreach (string level in (string[])[
            Level(0, 0, PlayerStart, environment: "Moon"),
            Level(0, 0, PlayerStart, environmentBlend: "-1"),
            Level(0, 0, PlayerStart, environmentBlend: "null")])
        {
            var e = Thrown<InvalidDataException>(() => ReadOne(Project(level)));
            AssertThat(e.Message).StartsWith("test.ldtk: ");
        }
    }

    [TestCase]
    public void Reads_each_levels_area_by_name()
    {
        Room room = ReadOne(Project(Level(0, 0, PlayerStart, area: "Entrance"))).Rooms.Single();

        AssertThat(room.Area).IsEqual(Area.Entrance);
        var e = Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, PlayerStart, area: "Moon"))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    [TestCase]
    public void Reads_each_levels_music_volume_from_0_to_1()
    {
        Room room = ReadOne(Project(Level(0, 0, PlayerStart, musicVolume: "0.5"))).Rooms.Single();

        AssertThat(room.MusicVolume).IsEqual(0.5f);
        foreach (string volume in (string[])["-0.1", "1.1", "null"])
        {
            var e = Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, PlayerStart, musicVolume: volume))));
            AssertThat(e.Message).StartsWith("test.ldtk: ");
        }
    }

    /// <summary>
    /// A save point and a hazard respawn are each read with their iid as their Id, and their box as a tile position and
    /// size. Their pivot is at the bottom middle.
    /// </summary>
    [TestCase("SavePoint", ControlKind.SavePoint)]
    [TestCase("HazardRespawn", ControlKind.HazardRespawn)]
    public void Reads_a_save_point_or_hazard_respawn_identified_by_its_iid(string identifier, ControlKind kind)
    {
        string entity = $$"""
            { "__identifier": "{{identifier}}", "__pivot": [0.5, 1], "px": [40, 240], "width": 16, "height": 32,
              "__smartColor": "#43CCD7", "iid": "a1b2", "fieldInstances": [] }
            """;
        World world = ReadOne(Project(Level(0, 0, PlayerStart, control: entity)));

        var read = (ControlConfig)world.ConfigsById["a1b2"];
        AssertThat((read.Kind, read.MapOrigin, read.MapSize))
            .IsEqual((kind, new Vector2I(2, 0), new Vector2I(1, 2)));
    }

    /// <summary>
    /// A platform with the given fields, in the top row at x pixels from the left. By default it is three tiles wide
    /// and one tile high.
    /// </summary>
    private static string Platform(string fields, int x = 16, int width = 48, int height = 16) => $$"""
        { "__identifier": "Platform", "__pivot": [0, 0], "px": [{{x}}, 0], "width": {{width}}, "height": {{height}},
          "__smartColor": "#63C74D", "iid": "h", "fieldInstances": [ {{fields}} ] }
        """;

    /// <summary>
    /// A platform range point at column 2 of the top row. The point is at the middle of the default platform's box,
    /// which covers tiles 1 to 3.
    /// </summary>
    private const string RangeA = """{ "__identifier": "RangeA", "__value": { "cx": 2, "cy": 0 } }""";

    /// <summary>A platform range point at column 2, ten rows down from the top.</summary>
    private const string RangeB = """{ "__identifier": "RangeB", "__value": { "cx": 2, "cy": 10 } }""";

    /// <summary>
    /// LDtk counts a range point's row from the top of the level, but the reader counts rows from the bottom. So row 0
    /// of a 15-row level becomes row 14.
    /// </summary>
    [TestCase]
    public void Reads_a_platforms_ranges_directly()
    {
        World world = ReadOne(Project(Level(0, 0, PlayerStart + ", " + Platform(RangeA + ", " + RangeB))));

        var platform = world.Rooms.Single().EntityConfigs.OfType<BodyConfig.Platform>().Single();
        AssertThat((platform.RangeA, platform.RangeB)).IsEqual((new Vector2I(2, 14), new Vector2I(2, 4)));
    }

    /// <summary>
    /// Each platform is missing a point, has two points that are the same, or has a point with a null value or a
    /// missing coordinate.
    /// </summary>
    [TestCase("")]
    [TestCase(RangeA)]
    [TestCase(RangeA + """, { "__identifier": "RangeB", "__value": null }""")]
    [TestCase(RangeA + """, { "__identifier": "RangeB", "__value": { "cx": 2 } }""")]
    [TestCase(RangeA + """, { "__identifier": "RangeB", "__value": { "cx": 2, "cy": 0 } }""")] // The same as RangeA
    public void Rejects_a_platform_without_two_different_points(string fields)
    {
        var e = Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, PlayerStart + ", " + Platform(fields)))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    /// <summary>Each platform has a box that is not on whole tiles, is not one tile high, or has no width.</summary>
    [TestCase(8, 48, 16)] // Not on a tile
    [TestCase(16, 40, 16)] // Not a whole number of tiles wide
    [TestCase(16, 48, 8)] // Not a whole number of tiles high
    [TestCase(16, 48, 32)] // Not one tile high
    [TestCase(16, 0, 16)] // Of no width
    public void Rejects_a_platform_with_a_box_it_cant_have(int x, int width, int height)
    {
        string platform = Platform(RangeA + ", " + RangeB, x, width, height);
        var e = Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, PlayerStart + ", " + platform))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    /// <summary>A control entity with the given name, iid and fields, in the top left corner of its level.</summary>
    private static string Control(string name, string iid, string fields) => $$"""
        { "__identifier": "{{name}}", "__pivot": [0, 0], "px": [0, 0], "width": 16, "height": 16,
          "__smartColor": "#FFFFFF", "iid": "{{iid}}", "fieldInstances": [ {{fields}} ] }
        """;

    /// <summary>
    /// A reference to the entity with the given iid. The reader reads only the iid, so the layer, level and world are
    /// placeholders.
    /// </summary>
    private static string Ref(string iid) =>
        $$"""{ "entityIid": "{{iid}}", "layerIid": "l", "levelIid": "v", "worldIid": "w" }""";

    /// <summary>A dialogue control that opens the file File with the title Title, and refers to the door.</summary>
    private static readonly string Dialogue = Control("Dialogue", "dialogue", $$"""
        { "__identifier": "DialogueFile", "__value": "File" }, { "__identifier": "DialogueTitle", "__value": "Title" },
        { "__identifier": "Entities", "__value": [ {{Ref("door")}} ] }
        """);

    /// <summary>
    /// A vertical door, 1 tile wide and 3 high, with the iid door. Its open stop is in the top row, and its close stop
    /// is six rows down from the top.
    /// </summary>
    private const string Door = """
        { "__identifier": "VerticalDoor", "__pivot": [0, 0], "px": [32, 16], "width": 16, "height": 48, "__smartColor": "#FFFFFF", "iid": "door", "fieldInstances": [
            { "__identifier": "OpenStop", "__value": { "cx": 2, "cy": 0 } },
            { "__identifier": "CloseStop", "__value": { "cx": 2, "cy": 6 } },
            { "__identifier": "ProximityTurnsOn", "__value": true }
        ] }
        """;

    /// <summary>
    /// A sequence control with the targets and actions it receives. Each is the inside of an LDtk array, without
    /// brackets.
    /// </summary>
    private static string Sequence(string targets, string actions) => Control("Sequence", "sequence", $$"""
        { "__identifier": "Targets", "__value": [ {{targets}} ] }, { "__identifier": "Actions", "__value": [ {{actions}} ] }
        """);

    /// <summary>
    /// Each route step names its target by iid, and the reader keeps a sequence's steps in order by pairing each target
    /// with the action in the same position. The trigger's prompt, an LDtk identifier, has spaces for underscores.
    /// </summary>
    [TestCase]
    public void Reads_routes_as_steps_that_name_their_targets_by_iid()
    {
        string trigger = Control("Trigger", "trigger", $$"""
            { "__identifier": "Target", "__value": {{Ref("once")}} }, { "__identifier": "Action", "__value": "Run" },
            { "__identifier": "StartsOn", "__value": false }, { "__identifier": "FiredBy", "__value": "Interact" },
            { "__identifier": "Prompt", "__value": "Insert_battery" }, { "__identifier": "MovesWith", "__value": {{Ref("door")}} }
            """);
        string once = Control("Once", "once", $$"""
            { "__identifier": "Target", "__value": {{Ref("sequence")}} }, { "__identifier": "Action", "__value": "Run" }
            """);
        string sequence = Sequence($"{Ref("dialogue")}, {Ref("door")}", "\"Show\", \"Close\"");
        World world = ReadOne(Project(Level(0, 0, PlayerStart + ", " + Door, control: $"{trigger}, {once}, {sequence}, {Dialogue}")));

        var readTrigger = (ControlConfig.Trigger)world.ConfigsById["trigger"];
        AssertThat(readTrigger.Step).IsEqual(new Step("once", TriggerAction.Run));
        AssertThat((readTrigger.StartsOn, readTrigger.FiredBy, readTrigger.Prompt, readTrigger.MovesWith))
            .IsEqual((false, TriggerFiredBy.Interact, "Insert battery", "door"));
        AssertThat(((ControlConfig.Once)world.ConfigsById["once"]).Step).IsEqual(new Step("sequence", TriggerAction.Run));
        AssertArray(((ControlConfig.Sequence)world.ConfigsById["sequence"]).Steps).ContainsExactly(
            new Step("dialogue", TriggerAction.Show), new Step("door", TriggerAction.Close));
        var readDialogue = (ControlConfig.Dialogue)world.ConfigsById["dialogue"];
        AssertThat((readDialogue.File, readDialogue.Title)).IsEqual(("File", "Title"));
        AssertArray(readDialogue.Entities).ContainsExactly("door");
    }

    [TestCase]
    public void Reads_a_script_by_its_class_name_with_its_entities()
    {
        string script = Control("Script", "script", $$"""
            { "__identifier": "ClassName", "__value": "RunRight" }, { "__identifier": "Entities", "__value": [ {{Ref("door")}} ] }
            """);
        World world = ReadOne(Project(Level(0, 0, PlayerStart + ", " + Door, control: script)));

        var config = (ControlConfig.Script)world.ConfigsById["script"];
        AssertThat(config.ClassName).IsEqual("RunRight");
        AssertThat(config.Entities).ContainsExactly("door");
    }

    /// <summary>
    /// A save point with the given iid and a Name field whose JSON value is name, which may be null.
    /// </summary>
    private static string NamedSavePoint(string iid, string name) =>
        Control("SavePoint", iid, $$"""{ "__identifier": "Name", "__value": {{name}} }""");

    /// <summary>
    /// A Name field gives the entity its name. A null Name, or no Name field, leaves the entity unnamed.
    /// </summary>
    [TestCase]
    public void Reads_an_entitys_name_if_it_has_one()
    {
        World world = ReadOne(Project(
            Level(0, 0, PlayerStart, control: $"{NamedSavePoint("gate", "\"Gate\"")}, {NamedSavePoint("other", "null")}")));

        AssertThat(world.ConfigsById["gate"].Name).IsEqual("Gate");
        AssertThat(world.ConfigsById["other"].Name).IsNull();
        AssertThat(world.ConfigsById["p"].Name).IsNull(); // With no Name field
    }

    /// <summary>
    /// Names must be unique across the whole project, not only within a world, because dialogue finds entities by name,
    /// and dialogue files belong to the game, not to one world.
    /// </summary>
    [TestCase]
    public void Rejects_two_entities_with_the_same_name_even_in_different_worlds()
    {
        var e = Thrown<InvalidDataException>(() => LdtkReader.ReadWorlds("test.ldtk", Project(
        [
            ("First", Level(0, 0, PlayerStart, control: NamedSavePoint("a", "\"Gate\""))),
            ("Second", Level(0, 0, PlayerStart, control: NamedSavePoint("b", "\"Gate\""))),
        ])));
        AssertThat(e.Message).StartsWith("test.ldtk: ").Contains("'Gate'");
    }

    [TestCase("\"\"")]
    [TestCase("\" \"")]
    [TestCase("\" Gate\"")]
    [TestCase("\"Gate \"")]
    public void Rejects_a_blank_name_or_one_with_white_space_at_an_end(string name)
    {
        var e = Thrown<InvalidDataException>(
            () => ReadOne(Project(Level(0, 0, PlayerStart, control: NamedSavePoint("gate", name)))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    /// <summary>Control entities that the reader must reject, each one wrong in a different way.</summary>
    public static IEnumerable<string> BadControlEntities =>
    [
        Sequence(Ref("dialogue"), "\"Show\", \"Show\""), // More actions than targets
        Sequence(Ref("dialogue"), "\"Shout\""), // Not an action
        Sequence("null", "\"Show\""), // A target with no value
        Sequence(Ref("dialogue"), "\"Default\""), // Not an action any more
        Sequence(Ref("door"), "\"Run\""), // An action the door doesn't respond to
    ];

    /// <summary>
    /// Each entity is in a level with a valid door and dialogue, so the entity alone causes the rejection.
    /// </summary>
    [TestCase]
    [DataPoint(nameof(BadControlEntities))]
    public void Rejects_control_entity(string entity)
    {
        var e = Thrown<InvalidDataException>(
            () => ReadOne(Project(Level(0, 0, PlayerStart + ", " + Door, control: $"{entity}, {Dialogue}"))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    /// <summary>
    /// Each entity is one that the reader cannot read: an unknown kind, a missing or null position or size, an
    /// identifier that is not text, or a level with no player start.
    /// </summary>
    [TestCase("""{ "__identifier": "Dragon","__pivot": [0, 0], "px": [16, 0], "width": 16, "height": 16 }""")]
    [TestCase("""{ "__identifier": "PlayerStart", "__pivot": [0, 0], "px": [16, 0], "width": 16 }""")]
    [TestCase("""{ "__identifier": "PlayerStart", "__pivot": [0, 0], "px": null, "width": 16, "height": 16 }""")]
    [TestCase("""{ "__identifier": 0, "__pivot": [0, 0], "px": [16, 0], "width": 16, "height": 16 }""")]
    [TestCase("")] // No player
    public void Rejects_entity(string entity)
    {
        var e = Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, entity))));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    /// <summary>Layouts that the reader must reject, one mistake in each.</summary>
    public static IEnumerable<string> BadLayouts =>
    [
        Level(0, 0, PlayerStart, pxWid: 336), // Wider than its layers
        Level(0, 0, PlayerStart, pxWid: 328), // Not a whole number of tiles
        Level(8, 0, PlayerStart), // Not a whole number of tiles from the origin
        // A level at depth 1, not 0.
        Level(0, 0, PlayerStart, worldDepth: 1),
        // Two levels in the same place.
        Level(0, 0, PlayerStart) + ", " + Level(0, 0),
        Level(0, 0, PlayerStart) + ", " + Level(304, 224), // Overlapping by a tile
        // Two player starts.
        Level(0, 0, PlayerStart) + ", " + Level(320, 0, PlayerStart),    ];

    [TestCase]
    [DataPoint(nameof(BadLayouts))]
    public void Rejects_layout(string levels)
    {
        var e = Thrown<InvalidDataException>(() => ReadOne(Project(levels)));
        AssertThat(e.Message).StartsWith("test.ldtk: ");
    }

    [TestCase]
    public void Rejects_a_project_without_multi_worlds() =>
        Thrown<InvalidDataException>(
            () => LdtkReader.ReadWorlds("test.ldtk", ProjectFile(worlds: "", levels: Level(0, 0, PlayerStart))));

    [TestCase]
    public void Rejects_a_world_without_levels() =>
        Thrown<InvalidDataException>(() => ReadOne(Project("")));

    /// <summary>
    /// The background strip has the foreground's tiles, except where the exceptions layer specifies another: 1 is an
    /// empty tile, and any other value is one more than its tile index.
    /// </summary>
    [TestCase]
    public void Reads_the_background_as_exceptions_to_the_foreground()
    {
        int[] exceptions = new int[20 * 15];
        exceptions[1] = 1;
        exceptions[2] = 1 + (int)TileIndex.Spikes;

        Room room = ReadOne(Project(Level(0, 0, PlayerStart, solid: [0, 1], exceptions: exceptions))).Rooms.Single();

        AssertArray(Enumerable.Range(0, 4).Select(x => room.GetTileIndex(Strip.Foreground, x, 14)))
            .ContainsExactly(TileIndex.Ground, TileIndex.Ground, TileIndex.Empty, TileIndex.Empty);
        AssertArray(Enumerable.Range(0, 4).Select(x => room.GetTileIndex(Strip.Background, x, 14)))
            .ContainsExactly(TileIndex.Ground, TileIndex.Empty, TileIndex.Spikes, TileIndex.Empty);
    }

    [TestCase]
    public void Rejects_an_exception_that_isnt_a_tile()
    {
        int[] exceptions = new int[20 * 15];
        exceptions[3] = 1 + (int)TileIndex.Count;

        AssertThat(Thrown<InvalidDataException>(() => ReadOne(Project(Level(0, 0, PlayerStart, exceptions: exceptions)))).Message)
            .Contains("BackgroundExceptions at 3,0");
    }
}
