using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;
using BodyCheck.State;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests saves, written and read through a store, and the game's state made from them.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SaveTest
{
    /// <summary>The directory for this test's saves, which is unique to the test.</summary>
    private string _directory = null!;
    /// <summary>The store under test, which saves to the test's directory.</summary>
    private SaveStore _store = null!;

    /// <summary>
    /// Gives each test a new save directory, named with a GUID, so one test cannot read another's saves.
    /// </summary>
    [BeforeTest]
    public void Setup()
    {
        _directory = Path.Combine(Path.GetTempPath(), "bodycheck-save-test-" + Guid.NewGuid());
        _store = new SaveStore(_directory);
    }

    /// <summary>Deletes the test's save directory, with any saves and kept-aside files in it.</summary>
    [AfterTest]
    public void Teardown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    /// <summary>
    /// A world of one room, with the player at its left, a door, and a trigger that opens the door when fired. The
    /// door's id is door, and the trigger's id is trigger. The tests look them up by those ids.
    /// </summary>
    private static World WorldWithDoor()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        Room room = RoomRun.RoomOf(rows);
        EntityConfig[] configs =
        [
            new BodyConfig.VerticalDoor
            {
                Placement = new() { Id = "door", MapOrigin = new Vector2I(6, 1), MapSize = new Vector2I(1, 2) },
                OpenStop = new Vector2I(6, 4),
                CloseStop = new Vector2I(6, 0),
                ProximityTurnsOn = true,
            },
            new ControlConfig.Trigger
            {
                Placement = new() { Id = "trigger", MapOrigin = new Vector2I(2, 1), MapSize = Vector2I.One },
                Step = new Step("door", TriggerAction.Open),
                StartsOn = true,
                FiredBy = TriggerFiredBy.Touch,
                Prompt = "Interact",
            },
        ];
        return new World(new Room(room.Name, room.Origin, TileGrid.FromText(rows), room.EntityConfigs.Concat(configs)));
    }

    /// <summary>
    /// The test saves a game and loads it back, checking that what it set survives, and that an entity from a world not
    /// entered yet is kept. One check reads the story's JSON, so the file's layout for the story is fixed as well as
    /// the values loaded from it.
    /// </summary>
    [TestCase]
    public void A_saved_game_comes_back_and_keeps_what_belongs_to_worlds_not_entered_yet()
    {
        World world = WorldWithDoor();
        var state = new GameState(world) { WorldName = world.Name };
        // Set what the save must carry: a door opened, a trigger switched off, a save point, a player who cannot phase,
        // and the story's beat, `InnerDoorWontCloseReason`.
        IGameState core = state;
        core.GetEntity<IGameState.IDoorState>("door").LastAction = OpenableAction.Open;
        core.GetEntity<IGameState.ISwitchState>("trigger").IsOn = false;
        state.SetSavePointId(world.Name, "save-point");
        state.Player.CanPhase = false;
        state.Story.TheCall.InnerDoorWontCloseReason = 2;
        state.ChooseResponse("TheCall", "SecondDoor", "Am I trapped?");
        state.PlayClock = new PlayClock(TimeSpan.FromHours(1));
        SaveData saved = state.ToSave(DateTimeOffset.Now, areaName: "Entrance");
        // A door from a world not entered yet, which the save must keep.
        saved = saved with
        {
            Entities = new Dictionary<string, EntityData>(saved.Entities)
            {
                ["elsewhere"] = new DoorData { LastAction = OpenableAction.Close },
            },
        };
        _store.Save(SaveStore.FirstSlot, saved);
        string file = File.ReadAllText(Path.Combine(_directory, "game-00.json"));
        AssertThat(JsonNode.Parse(file)!["Story"]!.ToJsonString())
            .IsEqual("""{"TheCall":{"InnerDoorWontCloseReason":2,"PleasHeard":0},"FirstRepair":{"SystemConsoleAskedForPower":false,"DoorRefusedToOpen":false}}""");

        var loaded = new GameState(_store.Load(SaveStore.FirstSlot)!);
        loaded.Populate(world);

        AssertThat(loaded.Started).IsEqual(state.Started);
        AssertThat(loaded.PlayClock.PlayTime).IsEqual(TimeSpan.FromHours(1));
        AssertThat(loaded.PlayClock.IsRunning).IsFalse();
        AssertThat(_store.Load(SaveStore.FirstSlot)!.AreaName).IsEqual("Entrance");
        AssertThat(loaded.WorldName).IsEqual(world.Name);
        AssertThat(loaded.GetSavePointId(world.Name)).IsEqual("save-point");
        AssertThat(loaded.Player.CanPhase).IsFalse();
        AssertThat(loaded.Story.TheCall.InnerDoorWontCloseReason).IsEqual(2);
        AssertThat(loaded.IsResponseChosen("TheCall", "SecondDoor", "Am I trapped?")).IsTrue();
        AssertThat(loaded.IsResponseChosen("TheCall", "DoorRefusal", "Am I trapped?")).IsFalse();
        AssertThat(loaded.GetEntity<DoorState>("door").LastAction).IsEqual("Open");
        AssertThat(loaded.GetEntity<SwitchState>("trigger").IsOn).IsFalse();
        AssertThat(loaded.ToSave(DateTimeOffset.Now, areaName: null).Entities["elsewhere"]).IsEqual(new DoorData { LastAction = OpenableAction.Close });
    }

    /// <summary>
    /// Walks every type that a save contains. Each enum must be read by name only, each object property must be the
    /// game's own, and each init-only property must be required. So a save can be read from a file, without the engine.
    /// </summary>
    [TestCase]
    public void Everything_a_save_holds_is_the_games_own_and_reads_from_a_file_without_it()
    {
        List<string> problems = [];
        HashSet<Type> seen = [];
        void Check(Type type)
        {
            if (!seen.Add(type))
            {
                return;
            }
            if (type.IsEnum && type.GetCustomAttribute<JsonConverterAttribute>()?.ConverterType
                != typeof(StrictEnumConverter<>).MakeGenericType(type))
            {
                problems.Add($"{type.Name} isn't read by name only.");
            }
            JsonTypeInfo info = SaveJson.Info.Options.GetTypeInfo(type);
            foreach (JsonPropertyInfo property in info.Properties)
            {
                if ((property.AttributeProvider as MemberInfo)?.DeclaringType?.Assembly != typeof(SaveData).Assembly
                    && info.Kind == JsonTypeInfoKind.Object)
                {
                    problems.Add($"{type.Name}.{property.Name} isn't the game's own.");
                }
                if (property.AttributeProvider is PropertyInfo { SetMethod: MethodInfo set } member
                    && set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit))
                    && !property.IsRequired)
                {
                    problems.Add($"{type.Name}.{member.Name} is init without required.");
                }
                Check(property.PropertyType);
            }
            foreach (JsonDerivedType derived in info.PolymorphismOptions?.DerivedTypes ?? [])
            {
                Check(derived.DerivedType);
            }
            if (info.ElementType is Type element)
            {
                Check(element);
            }
        }

        Check(typeof(SaveData));

        AssertThat(problems).IsEmpty();
        AssertThat(seen).Contains(typeof(TheCallBeat), typeof(SwitchData), typeof(OpenableAction));
    }

    [TestCase]
    public void A_save_without_a_field_added_since_gets_the_fields_default()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "game-00.json"), """
            { "Version": 1, "Started": "2026-11-26T00:00:00+00:00", "Saved": "2026-11-26T00:00:00+00:00",
              "WorldName": null, "SavePointIds": {},
              // A comment, and a trailing comma, as in a file edited by hand.
              "Entities": { "player": { "Kind": "Player", "CanPhase": false }, "door": { "Kind": "Door" }, }, }
            """);

        SaveData save = _store.Load(SaveStore.FirstSlot)!;

        // The file predates CanSpawn, the story, the area and the play time, so they take their defaults.
        AssertThat(save.Entities["player"]).IsEqual(new PlayerData { CanPhase = false, CanSpawn = true });
        AssertThat(save.AreaName).IsNull();
        AssertThat(save.PlayTime).IsEqual(TimeSpan.Zero);
        AssertThat(save.Entities["door"]).IsEqual(new DoorData { LastAction = OpenableAction.None });
        AssertThat(new GameState(save).Story.TheCall.InnerDoorWontCloseReason).IsEqual(0);
    }

    /// <summary>
    /// The play clock counts only while it runs, from the play time it starts at. A short sleep stands in for play.
    /// </summary>
    [TestCase]
    public void The_play_clock_counts_only_while_it_runs()
    {
        var clock = new PlayClock(TimeSpan.FromMinutes(5));
        System.Threading.Thread.Sleep(10);
        AssertThat(clock.PlayTime).IsEqual(TimeSpan.FromMinutes(5));

        clock.IsRunning = true;
        System.Threading.Thread.Sleep(10);
        clock.IsRunning = false;
        TimeSpan stopped = clock.PlayTime;
        System.Threading.Thread.Sleep(10);

        AssertThat(stopped > TimeSpan.FromMinutes(5)).IsTrue();
        AssertThat(clock.PlayTime).IsEqual(stopped);
    }

    /// <summary>
    /// A save with a property that no longer exists still loads, and the unknown property is skipped. So removing a
    /// property does not break saves that were written before it was removed.
    /// </summary>
    [TestCase]
    public void A_property_removed_since_a_save_was_written_is_skipped()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "game-00.json"), """
            { "Version": 1, "Started": "2026-11-26T00:00:00+00:00", "Saved": "2026-11-26T00:00:00+00:00",
              "Gone": 1, "SavePointIds": {}, "Story": { "TheCall": { "Gone": true } },
              "Entities": { "door": { "Kind": "Door", "LastAction": "Open", "Gone": [] } } }
            """);

        SaveData save = _store.Load(SaveStore.FirstSlot)!;

        AssertThat(save.Entities["door"]).IsEqual(new DoorData { LastAction = OpenableAction.Open });
    }

    /// <summary>
    /// Each case is a save that the game cannot read: unfinished JSON, a switch with no IsOn, null, a save with missing
    /// fields, or an enum given as a number. The file is kept aside as .bad.json, with its text unchanged, so the next
    /// game starts new.
    /// </summary>
    [TestCase("{")]
    [TestCase("""{ "Version": 1, "Started": "2026-11-26T00:00:00+00:00", "Saved": "2026-11-26T00:00:00+00:00", "SavePointIds": {}, "Entities": { "t": { "Kind": "Switch" } } }""")]
    [TestCase("null")]
    [TestCase("""{ "Version": 1 }""")]
    [TestCase("""{ "Version": 1, "Started": "2026-11-26T00:00:00+00:00", "Saved": "2026-11-26T00:00:00+00:00", "SavePointIds": {}, "Entities": { "d": { "Kind": "Door", "LastAction": 1 } } }""")]
    public void A_save_that_cant_be_read_is_kept_aside_so_that_the_next_game_starts_new(string text)
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, "game-00.json");
        File.WriteAllText(path, text);

        Thrown<StateFileException>(() => _store.Load(SaveStore.FirstSlot));

        AssertThat(File.ReadAllText(Path.Combine(_directory, "game-00.bad.json"))).IsEqual(text);
        AssertThat(_store.Load(SaveStore.FirstSlot)).IsNull();
    }

    [TestCase]
    public void A_save_of_another_version_is_kept_aside()
    {
        // A save from another version, which the game does not read.
        _store.Save(SaveStore.FirstSlot, new GameState().ToSave(DateTimeOffset.Now, areaName: null) with { Version = 2 });

        Thrown<StateFileException>(() => _store.Load(SaveStore.FirstSlot));
        AssertThat(_store.Load(SaveStore.FirstSlot)).IsNull();
    }

    [TestCase]
    public void The_used_slots_are_listed_up_to_the_highest()
    {
        // Before the first save, the directory doesn't exist.
        AssertThat(_store.GetGameSaveSlots()).IsEmpty();

        SaveData save = new GameState().ToSave(DateTimeOffset.Now, areaName: null);
        _store.Save(0, save);
        _store.Save(2, save);
        // A file kept aside doesn't count as a save.
        File.WriteAllText(Path.Combine(_directory, "game-03.bad.json"), "");

        AssertThat(_store.GetGameSaveSlots()).IsEqual(new[] { true, false, true });
    }

    [TestCase]
    public void Deleting_a_save_empties_its_slot_and_no_other()
    {
        SaveData save = new GameState().ToSave(DateTimeOffset.Now, areaName: null);
        _store.Save(0, save);
        _store.Save(1, save);

        AssertThat(_store.Delete(0)).IsTrue();

        AssertThat(_store.Load(0)).IsNull();
        AssertThat(_store.GetGameSaveSlots()).IsEqual(new[] { false, true });
        // The slot is already empty.
        AssertThat(_store.Delete(0)).IsFalse();
    }

    [TestCase]
    public void Leaving_a_game_saves_its_play_time_and_nothing_else_the_player_did()
    {
        var game = new SavedGame(_store, SaveStore.FirstSlot);
        GameState state = game.Load();
        state.WorldName = "Saved";
        AssertThat(game.Save(state, areaName: "Entrance")).IsTrue();
        SaveData saved = _store.Load(SaveStore.FirstSlot)!;

        state.WorldName = "Not saved";
        game.SavePlayTime(TimeSpan.FromHours(1));

        SaveData left = _store.Load(SaveStore.FirstSlot)!;
        AssertThat(left.PlayTime).IsEqual(TimeSpan.FromHours(1));
        AssertThat(left.Saved >= saved.Saved).IsTrue();
        AssertThat(left.WorldName).IsEqual("Saved");
        AssertThat(left.AreaName).IsEqual("Entrance");
        AssertThat(game.Load().PlayClock.PlayTime).IsEqual(TimeSpan.FromHours(1));
    }

    [TestCase]
    public void Leaving_a_game_that_was_never_saved_leaves_its_slot_empty()
    {
        new SavedGame(_store, SaveStore.FirstSlot).SavePlayTime(TimeSpan.FromHours(1));

        AssertThat(_store.Load(SaveStore.FirstSlot)).IsNull();
    }

    /// <summary>
    /// A file that another program has locked can't be read, moved aside, replaced or deleted. Each operation reports
    /// that in the same way, and leaves the save in its slot.
    /// </summary>
    [TestCase]
    public void A_locked_save_fails_every_operation_and_stays_in_its_slot()
    {
        SaveData save = new GameState().ToSave(DateTimeOffset.Now, areaName: null);
        _store.Save(0, save);

        using (new FileStream(Path.Combine(_directory, "game-00.json"), FileMode.Open, System.IO.FileAccess.Read, FileShare.None))
        {
            Thrown<StateFileException>(() => _store.Load(0));
            Thrown<StateFileException>(() => _store.Save(0, save));
            Thrown<StateFileException>(() => _store.Delete(0));
        }

        AssertThat(_store.Load(0)).IsNotNull();
    }
}
