using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Modes;
using BodyCheck.State;
using BodyCheck.Visuals;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>Tests the scripts that the world runs from a <see cref="EntityConfig.Script"/> entity.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScriptTest
{
    /// <summary>How many ticks a test script runs for: half a second at 60 ticks a second.</summary>
    private const int RunTicks = 30;

    private RoomRun? _run;
    private GameModeManager? _manager;

    [AfterTest]
    public void TearDown()
    {
        if (_manager is not null)
        {
            RoomRun.FreeAndFinalize(_manager);
            _manager = null;
        }
        _run?.Free();
        _run = null;
    }

    /// <summary>Walks the player right for <see cref="RunTicks"/> ticks, inside a cutscene.</summary>
    private sealed class RunRight : IScript
    {
        public async TickTask Run(IScriptWorld world)
        {
            using IDisposable cutscene = world.RequestCutscene();
            world.PlayerController.ScriptedInput = RoomRun.Right;
            for (int i = 0; i < RunTicks; i++)
            {
                await world.Tick.NextTick();
            }
        }
    }

    /// <summary>
    /// Receives one entity and runs nothing. The tests use it to check which entity the library passes.
    /// </summary>
    private sealed class TakesABlock(Entity block) : IScript
    {
        public Entity Block { get; } = block;

        public TickTask Run(IScriptWorld world) => TickTask.Finished;
    }

    /// <summary>
    /// A script library that contains <see cref="RunRight"/>, which receives no entities, and
    /// <see cref="TakesABlock"/>, which receives one plain entity. It records each script it makes.
    /// </summary>
    private sealed class Library : IScriptLibrary
    {
        public List<IScript> Made { get; } = [];

        public bool Contains(string className, IReadOnlyList<Type> entityTypes) => className switch
        {
            nameof(RunRight) => entityTypes.Count == 0,
            nameof(TakesABlock) => entityTypes is [Type type] && type == typeof(Entity),
            _ => false,
        };

        public IScript Create(string className, IReadOnlyList<Entity> entities)
        {
            IScript script = className == nameof(RunRight) ? new RunRight() : new TakesABlock(entities[0]);
            Made.Add(script);
            return script;
        }
    }

    /// <summary>
    /// A room with a trigger over the player's start that runs a script of class <paramref name="className"/>, which
    /// receives the entities named by <paramref name="entities"/>. The other parameters set how the trigger is fired
    /// and whether it starts on.
    /// </summary>
    private static Room RoomWithScript(
        string className,
        TriggerFiredBy setOffBy = TriggerFiredBy.Touch,
        IReadOnlyList<string>? entities = null,
        bool startsOn = true)
    {
        string[] rows =
        [
            "##############################",
            "#............................#",
            "#............................#",
            "#P..........................B#",
            "##############################",
        ];
        Room room = RoomRun.RoomOf(rows);
        EntityConfig player = room.EntityConfigs.Single(config => config.Kind == EntityKind.PlayerStart);
        var script = new EntityConfig.Script
        {
            Id = "Script",
            MapOrigin = new Vector2I(1, 1),
            MapSize = Vector2I.One,
            MapColor = Colors.White,
            ClassName = className,
            Entities = entities ?? [],
        };
        // The trigger covers the player's start, so a touch trigger goes off on the first tick.
        var trigger = new EntityConfig.Trigger
        {
            Id = "Trigger",
            MapOrigin = player.MapOrigin,
            MapSize = player.MapSize,
            MapColor = Colors.White,
            Step = new Step(script.Id, TriggerAction.Run),
            StartsOn = startsOn,
            FiredBy = setOffBy,
            Prompt = "Interact",
        };
        return new Room(room.Name, room.Origin, TileGrid.FromText(rows), room.EntityConfigs.Append(trigger).Append(script));
    }

    /// <summary>
    /// The script's input moves the player during its cutscene, and the input is cleared when the script ends.
    /// </summary>
    [TestCase]
    public async Task The_player_runs_on_a_scripts_input_while_the_script_requests_a_cutscene()
    {
        _run = new RoomRun(RoomWithScript(nameof(RunRight)), scripts: new Library());
        WorldNode world = _run.Node;
        world.GameModeSource = () => world.CutsceneOptions is null ? GameMode.Playing : GameMode.Cutscene;
        float start = world.Player.Position.X;

        // Half of the script's run: the player must already be moving.
        await _run.Tick(RoomRun.Idle, RunTicks / 2);
        AssertThat(world.RunningScripts.Count).IsEqual(1);
        AssertThat(world.CutsceneOptions).IsNotNull();
        // The scripted run moves the player more than half a tile in that time.
        AssertThat(world.Player.Position.X - start).IsGreater(0.5f);

        // The script ends after RunTicks, so its cutscene and its input are gone.
        await _run.Tick(RoomRun.Idle, RunTicks);
        AssertThat(world.RunningScripts.Count).IsEqual(0);
        AssertThat(world.CutsceneOptions).IsNull();
        AssertThat(world.PlayerController.ScriptedInput).IsEqual(default(PlayerInput));
    }

    [TestCase]
    public async Task A_start_trigger_runs_its_script_once_given_its_entities()
    {
        var library = new Library();
        // A text room names each entity by its room's name and its cell, so the block's B, at column 28 and row 3, is
        // "Test 28,3".
        _run = new RoomRun(RoomWithScript(nameof(TakesABlock), TriggerFiredBy.WorldStart, ["Test 28,3"]), scripts: library);

        // A world-start trigger fires on the world's first step. Three ticks show that it runs only once.
        await _run.Tick(RoomRun.Idle, 3);
        AssertThat(library.Made).HasSize(1);
        AssertThat(((TakesABlock)library.Made[0]).Block).IsSame(_run.Node.Entities["Test 28,3"]);
    }

    /// <summary>
    /// Removing an entity ends the scopes that depend on it while the entity is still in the tree. Only then is it
    /// taken out.
    /// </summary>
    [TestCase]
    public async Task Removing_an_entity_ends_its_scopes_while_it_is_whole_then_takes_it_out()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "######",
            "#P..B#",
            "######"));
        WorldNode world = _run.Node;
        Entity block = world.EntitiesOf(EntityKind.Block).Single();
        bool wasInTree = false;
        // This tick is scoped to the block being live, so waits made on it are cancelled once the block is removed.
        ITick tick = world.Tick.Scoped(block.IsLive);

        async TickTask Hovers()
        {
            try
            {
                while (true)
                {
                    await tick.NextTick();
                }
            }
            finally
            {
                // Record the block's state at the moment its scope ends.
                wasInTree = block.IsInsideTree();
            }
        }

        bool cancelled = false;
        // Awaits Hovers and catches its cancellation, as a script's route would, so the world doesn't warn of a
        // cut-short task.
        async TickTask Awaits()
        {
            try
            {
                await Hovers();
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }
        }

        _ = Awaits();
        await _run.Tick(RoomRun.Idle, 2);
        world.Remove(block);
        // Removing a second time is harmless and changes nothing.
        world.Remove(block);
        AssertThat(block.IsLive()).IsFalse();

        // The block leaves the tree on the next step, after its scopes have ended.
        await _run.Tick(RoomRun.Idle);
        AssertThat(wasInTree).IsTrue();
        AssertThat(cancelled).IsTrue();
        AssertThat(world.EntitiesOf(EntityKind.Block)).IsEmpty();
        // Removal takes the block out of the tree at once but frees it only by the end of the frame, so either state
        // passes.
        AssertThat(!GodotObject.IsInstanceValid(block) || !block.IsInsideTree()).IsTrue();
        // The player and its block can't be removed.
        AssertThrown(() => world.Remove(world.Player)).IsInstanceOf<ArgumentException>();
        AssertThrown(() => world.Remove(world.PlayerBlock)).IsInstanceOf<ArgumentException>();
    }

    /// <summary>A world-start trigger that starts off would never fire, so the room refuses it.</summary>
    [TestCase]
    public void A_room_rejects_a_world_start_trigger_that_starts_off() =>
        AssertThrown(() => RoomWithScript(nameof(RunRight), TriggerFiredBy.WorldStart, startsOn: false))
            .IsInstanceOf<ArgumentException>();

    /// <summary>A script's constructor receives entities in order, and a trailing list receives the rest.</summary>
    [TestCase]
    public void A_script_takes_entities_through_its_constructor_in_order_with_a_list_for_the_rest()
    {
        Type[] none = [];
        Type[] robotAndBlocks = [typeof(RobotEntity), typeof(Entity), typeof(Entity)];

        AssertThat(ScriptArguments.Constructor(typeof(RunRight), none)).IsNotNull();
        AssertThat(ScriptArguments.Constructor(typeof(RunRight), [typeof(Entity)])).IsNull();
        AssertThat(ScriptArguments.Constructor(typeof(RobotThenRest), robotAndBlocks)).IsNotNull();
        AssertThat(ScriptArguments.Constructor(typeof(RobotThenRest), [typeof(RobotEntity)])).IsNotNull();
        AssertThat(ScriptArguments.Constructor(typeof(RobotThenRest), [typeof(Entity)])).IsNull();
        // A list must come last, so the robot can't follow it.
        AssertThat(ScriptArguments.Constructor(typeof(RestThenRobot), robotAndBlocks)).IsNull();
        // TakesABlock receives exactly one entity.
        AssertThat(ScriptArguments.Constructor(typeof(TakesABlock), [typeof(Entity), typeof(Entity)])).IsNull();
    }

    /// <summary>A parameter that isn't an entity receives the service for its type, and with none, fails the match.</summary>
    [TestCase]
    public void A_script_takes_services_through_its_constructor_by_type()
    {
        var story = new StoryState();
        object? Services(Type type) => type == typeof(StoryState) ? story : null;

        AssertThat(ScriptArguments.Constructor(typeof(ReadsTheStory), [])).IsNull();
        ConstructorInfo constructor = ScriptArguments.Constructor(typeof(ReadsTheStory), [], Services)!;
        AssertThat(constructor).IsNotNull();
        AssertThat(ScriptArguments.For(constructor, [], Services)).IsEqual(new object[] { story });
    }

    private sealed class ReadsTheStory(StoryState story) : IScript
    {
        public StoryState Story { get; } = story;

        public TickTask Run(IScriptWorld world) => TickTask.Finished;
    }

    private sealed class RobotThenRest(RobotEntity robot, IReadOnlyList<Entity> rest) : IScript
    {
        public IReadOnlyList<Entity> Entities { get; } = [robot, .. rest];

        public TickTask Run(IScriptWorld world) => TickTask.Finished;
    }

    /// <summary>Has its list first, which <see cref="ScriptArguments.Constructor"/> must reject.</summary>
    private sealed class RestThenRobot(IReadOnlyList<Entity> rest, RobotEntity robot) : IScript
    {
        public IReadOnlyList<Entity> Entities { get; } = [robot, .. rest];

        public TickTask Run(IScriptWorld world) => TickTask.Finished;
    }

    /// <summary>
    /// A cutscene request keeps the game in a cutscene until it is disposed. The letterbox shows while any undisposed
    /// request asks for it.
    /// </summary>
    [TestCase]
    public async Task A_cutscene_has_a_letterbox_while_any_open_request_has_one()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "#.P.#",
            "#####"));
        WorldNode world = _run.Node;
        // The game adds the GameModeManager after the world, so this test does too.
        _manager = new GameModeManager { World = world };
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_manager);
        GameModeState? state = null;
        _manager.GameModeChanged += changed => state = changed;
        bool Letterbox() => ((GameModeState.Cutscene)state!).Options.Letterbox;
        await _run.Tick(RoomRun.Idle, 2);

        IDisposable plain = world.RequestCutscene();
        await _run.Tick(RoomRun.Idle);
        AssertThat(Letterbox()).IsFalse();

        // The two requests share one set of options, but each one counts on its own.
        var letterbox = new CutsceneOptions(Letterbox: true);
        IDisposable first = world.RequestCutscene(letterbox);
        IDisposable second = world.RequestCutscene(letterbox);
        await _run.Tick(RoomRun.Idle);
        AssertThat(Letterbox()).IsTrue();
        // The second request still asks for a letterbox, so it stays up.
        first.Dispose();
        await _run.Tick(RoomRun.Idle);
        AssertThat(Letterbox()).IsTrue();
        second.Dispose();
        await _run.Tick(RoomRun.Idle);
        AssertThat(Letterbox()).IsFalse();

        plain.Dispose();
        await _run.Tick(RoomRun.Idle);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void A_world_doesnt_build_with_a_script_its_library_doesnt_hold(bool hasLibrary)
    {
        var world = new World(RoomWithScript("Missing"));
        AssertThrown(() => WorldNode.Build(world, new GameState(world), new AssetLibrary(), scripts: hasLibrary ? new Library() : null))
            .IsInstanceOf<ArgumentException>();
    }
}
