using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests when the player fires triggers: by touch, by pressing up on the ground, and when a trigger moves with an
/// entity.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TouchTest
{
    private RoomRun? _run;

    [AfterTest]
    public void TearDown()
    {
        _run?.Free();
        _run = null;
    }

    /// <summary>
    /// A script that does nothing, and a library that contains only it. The tests check whether a trigger is fired,
    /// not what it runs.
    /// </summary>
    private sealed class Nothing : IScript, IScriptLibrary
    {
        public TickTask Run(IScriptWorld world) => TickTask.Finished;

        public bool Contains(string className, IReadOnlyList<System.Type> entityTypes) =>
            className == nameof(Nothing) && entityTypes.Count == 0;

        public IScript Create(string className, IReadOnlyList<Entity> entities) => this;
    }

    /// <summary>
    /// A Script entity that runs <see cref="Nothing"/>, which the test triggers' steps name. Its class name makes the
    /// <see cref="Nothing"/> library create the script for it, though the library doesn't contain this entity.
    /// </summary>
    private static readonly EntityConfig.Script NothingScript = new()
    {
        Id = "Nothing",
        MapOrigin = Vector2I.Zero,
        MapSize = Vector2I.One,
        MapColor = Colors.White,
        ClassName = nameof(Nothing),
        Entities = [],
    };

    /// <summary>Starts a run of <paramref name="room"/>, with <see cref="Nothing"/> as its scripts.</summary>
    private static RoomRun RunOf(Room room) => new(room, scripts: new Nothing());

    /// <summary>
    /// Adds a trigger to the room made from rows, and returns the room with it. The trigger covers the tiles from
    /// <paramref name="origin"/>, its lower-left tile, with a size of <paramref name="size"/> tiles. The trigger runs
    /// <see cref="NothingScript"/>, which is added to the room too. The trigger starts on, so firing it runs its
    /// step.
    /// </summary>
    private static Room RoomWithTrigger(
        string[] rows, Vector2I origin, Vector2I size, TriggerFiredBy setOffBy = TriggerFiredBy.Touch)
    {
        Room room = RoomRun.RoomOf(rows);
        var trigger = new EntityConfig.Trigger
        {
            Id = "Trigger",
            MapOrigin = origin,
            MapSize = size,
            MapColor = Colors.White,
            Step = new Step(NothingScript.Id, TriggerAction.Run),
            StartsOn = true,
            FiredBy = setOffBy,
            Prompt = "Interact",
        };
        return new Room(
            room.Name, room.Origin, TileGrid.FromText(rows), room.EntityConfigs.Append(trigger).Append(NothingScript));
    }

    /// <summary>
    /// The player runs right through the trigger, then back left through it. The trigger is 3 tiles wide, 5 tiles right
    /// of the player, and the player takes several ticks to cross it each way. Those several ticks inside make setting
    /// it off once per entry meaningful.
    /// </summary>
    [TestCase]
    public async Task The_player_sets_a_trigger_off_each_time_it_comes_into_it()
    {
        string[] rows =
        [
            "################",
            "#..............#",
            "#..............#",
            "#P............S#",
            "################",
        ];
        _run = RunOf(RoomWithTrigger(rows, new Vector2I(6, 1), new Vector2I(3, 2)));
        var touches = new List<string>();
        _run.Node.TriggerFired += trigger => touches.Add(trigger.Id);

        await _run.Tick(RoomRun.Right, 60);
        AssertArray(touches).ContainsExactly("Trigger");
        await _run.Tick(RoomRun.Left, 60);
        AssertArray(touches).ContainsExactly("Trigger", "Trigger");
    }

    /// <summary>
    /// Pressing up fires an interact trigger only when the player stands on the ground inside it. Coming into the
    /// trigger and standing in it fires nothing, and a press fires it once, however long it is held. The jump
    /// doesn't leave the trigger: it is 3 tiles high around the player, and the press comes 3 ticks into the jump,
    /// still inside it. The press fires nothing because the player is in the air, which is also why the interact
    /// trigger is null.
    /// </summary>
    [TestCase]
    public async Task The_player_sets_off_an_interact_trigger_by_pressing_up_in_it_on_the_ground()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P...S#",
            "##########",
        ];
        _run = RunOf(RoomWithTrigger(rows, new Vector2I(3, 1), new Vector2I(3, 3), TriggerFiredBy.Interact));
        var setOffs = new List<string>();
        _run.Node.TriggerFired += trigger => setOffs.Add(trigger.Id);
        var up = new PlayerInput(0, 1, false);

        await _run.Tick(RoomRun.Idle, 10);
        AssertArray(setOffs).IsEmpty();
        AssertThat(_run.Node.InteractTrigger?.Id).IsEqual("Trigger");

        await _run.Tick(up, 10);
        AssertArray(setOffs).ContainsExactly("Trigger");

        await _run.Tick(RoomRun.Jump, 3);
        await _run.Tick(new PlayerInput(0, 1, true), 1);
        AssertArray(setOffs).ContainsExactly("Trigger");
        AssertThat(_run.Node.InteractTrigger).IsNull();
    }

    /// <summary>
    /// The trigger's route turns the trigger itself off, so after one press, the trigger no longer offers to be fired,
    /// and a second press fires nothing.
    /// </summary>
    [TestCase]
    public async Task An_interact_trigger_whose_route_turns_it_off_is_offered_and_fired_once()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P...S#",
            "##########",
        ];
        Room room = RoomWithTrigger(rows, new Vector2I(3, 1), new Vector2I(3, 3), TriggerFiredBy.Interact);
        EntityConfig.Trigger trigger = room.EntityConfigs.OfType<EntityConfig.Trigger>().Single();
        var fanout = new EntityConfig.Fanout
        {
            Id = "Fanout",
            MapOrigin = Vector2I.Zero,
            MapSize = Vector2I.One,
            MapColor = Colors.White,
            Steps = [trigger.Step, new Step(trigger.Id, TriggerAction.TurnOff)],
        };
        _run = RunOf(new Room(
            room.Name,
            room.Origin,
            TileGrid.FromText(rows),
            room.EntityConfigs
                .Where(config => config != trigger)
                .Append(trigger with { Step = new Step(fanout.Id, TriggerAction.Run) })
                .Append(fanout)));
        var setOffs = new List<string>();
        _run.Node.TriggerFired += fired => setOffs.Add(fired.Id);
        var up = new PlayerInput(0, 1, false);

        await _run.Tick(RoomRun.Idle, 10);
        AssertThat(_run.Node.InteractTrigger?.Id).IsEqual("Trigger");

        await _run.Tick(up, 2);
        AssertArray(setOffs).ContainsExactly("Trigger");
        AssertThat(_run.Node.InteractTrigger).IsNull();

        await _run.Tick(RoomRun.Idle, 2);
        await _run.Tick(up, 2);
        AssertArray(setOffs).ContainsExactly("Trigger");
    }

    /// <summary>
    /// Holding up through a cutscene must not fire the trigger again when play resumes. The test sets the game mode
    /// to a cutscene itself, as a cutscene that the trigger starts would. Only a new press, made after releasing up,
    /// fires it.
    /// </summary>
    [TestCase]
    public async Task Interact_held_through_a_cutscene_is_no_new_press_when_it_ends()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#...P...S#",
            "##########",
        ];
        _run = RunOf(RoomWithTrigger(rows, new Vector2I(3, 1), new Vector2I(3, 3), TriggerFiredBy.Interact));
        GameMode mode = GameMode.Playing;
        // Lets the test set the game mode, so that it can start and end a cutscene.
        _run.Node.GameModeSource = () => mode;
        var setOffs = new List<string>();
        _run.Node.TriggerFired += trigger => setOffs.Add(trigger.Id);
        var up = new PlayerInput(0, 1, false);
        await _run.Tick(RoomRun.Idle, 10);

        await _run.Tick(up, 1);
        AssertArray(setOffs).ContainsExactly("Trigger");
        mode = GameMode.Cutscene;
        await _run.Tick(up, 10);
        mode = GameMode.Playing;
        await _run.Tick(up, 10);
        AssertArray(setOffs).ContainsExactly("Trigger");

        await _run.Tick(RoomRun.Idle, 1);
        await _run.Tick(up, 1);
        AssertArray(setOffs).ContainsExactly("Trigger", "Trigger");
    }

    /// <summary>
    /// Two interact triggers overlap the player. The trigger that moves with the block is chosen over the fixed one,
    /// although the fixed one is first in the room's order. The prompt goes over the top of the trigger's area, 4 tiles
    /// up, at the x where the block is. Once the block is removed, the fixed trigger is chosen, because the moving
    /// trigger's area goes with the block.
    /// </summary>
    [TestCase]
    public async Task Interacting_sets_off_a_trigger_that_moves_with_an_entity_before_one_that_doesnt()
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#..PB...S#",
            "##########",
        ];
        Room room = RoomRun.RoomOf(rows);
        EntityConfig block = room.EntityConfigs.Single(config => config.Kind == EntityKind.Block);
        static EntityConfig.Trigger Trigger(string id, Vector2I origin, string? movesWith) => new()
        {
            Id = id,
            MapOrigin = origin,
            MapSize = new Vector2I(3, 3),
            MapColor = Colors.White,
            Step = new Step(NothingScript.Id, TriggerAction.Run),
            StartsOn = true,
            FiredBy = TriggerFiredBy.Interact,
            Prompt = "Interact",
            MovesWith = movesWith,
        };
        _run = RunOf(new Room(
            room.Name,
            room.Origin,
            TileGrid.FromText(rows),
            room.EntityConfigs.Append(Trigger("Stays", new Vector2I(2, 1), null)).Append(Trigger("Moves", new Vector2I(3, 1), block.Id))
                .Append(NothingScript)));
        var setOffs = new List<string>();
        _run.Node.TriggerFired += trigger => setOffs.Add(trigger.Id);
        Entity blockEntity = _run.Node.EntitiesOf(EntityKind.Block).Single();

        await _run.Tick(RoomRun.Idle, 10);
        AssertThat(_run.Node.InteractTrigger?.Id).IsEqual("Moves");
        Vector3 top = _run.Node.InteractTriggerTop!.Value;
        AssertFloat(top.X).IsEqualApprox(blockEntity.Position.X, 0.01f);
        AssertFloat(top.Y).IsEqualApprox(4, 0.01f);
        await _run.Tick(new PlayerInput(0, 1, false), 1);
        AssertArray(setOffs).ContainsExactly("Moves");

        _run.Node.Remove(blockEntity);
        await _run.Tick(RoomRun.Idle, 2);
        AssertThat(_run.Node.InteractTrigger?.Id).IsEqual("Stays");
        await _run.Tick(new PlayerInput(0, 1, false), 1);
        AssertArray(setOffs).ContainsExactly("Moves", "Stays");
    }

    /// <summary>
    /// The player crosses a one-tile trigger between ticks. Each tick moves the player 1.5 tiles, which is more than
    /// the trigger is wide, so the player can cross it within a tick. That is less than the player and trigger widths
    /// together, 1.8 tiles, so some tick ends with them overlapping, and the trigger must be fired. The eachTick
    /// callback sets the player's speed before each tick's step, holding it up against gravity, so the player crosses
    /// in mid-air.
    /// </summary>
    [TestCase]
    public async Task A_body_that_crosses_a_trigger_within_a_tick_but_moves_less_than_both_are_wide_sets_it_off()
    {
        string[] rows =
        [
            "##############################",
            "#............................#",
            "#............................#",
            "#P...........................#",
            "#............................#",
            "#............................#",
            "#............................#",
            "#............................#",
            "##############################",
        ];
        _run = RunOf(RoomWithTrigger(rows, new Vector2I(20, 1), new Vector2I(1, 7)));
        var touches = new List<string>();
        _run.Node.TriggerFired += trigger => touches.Add(trigger.Id);

        // The speed is 1.5 tiles per tick.
        float speed = 1.5f * Engine.PhysicsTicksPerSecond;
        Entity player = _run.Player;
        await _run.Tick(RoomRun.Idle, 20, () => player.LinearVelocity = new Vector3(speed, 0, 0));

        AssertFloat(player.Position.X).IsGreater(21);
        AssertArray(touches).ContainsExactly("Trigger");
    }
}
