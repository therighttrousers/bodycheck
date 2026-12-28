using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Dialogue;
using BodyCheck.Input;
using BodyCheck.Modes;
using BodyCheck.State;
using BodyCheck.Visuals;

using DialogueManagerRuntime;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests dialogue through Dialogue Manager, the <see cref="DialogueBox"/>, and the cutscene mode of the
/// <see cref="GameModeManager"/>, using the game's debug dialogue.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class DialogueTest
{
    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private RoomRun? _run;
    private DialogueBox? _box;
    private GameModeManager? _manager;

    [AfterTest]
    public void TearDown()
    {
        _manager?.Free();
        _manager = null;
        _box?.Free();
        _box = null;
        // The time scale and the pause are global, so restore them for the next test.
        Engine.TimeScale = 1;
        Tree.Paused = false;
        _run?.Free();
        _run = null;
    }

    /// <summary>
    /// Garbled letters are drawn as tofu, at private-use code points. The dialogue theme must draw them from a fallback
    /// font, and the base font must lack them, or the code points would never reach the fallback. Each must be as wide
    /// as the letters it replaces, or garbling a line would change where it wraps.
    /// </summary>
    [TestCase]
    public void The_dialogue_font_draws_a_tofu_of_each_width_only_from_its_fallback()
    {
        Theme theme = GD.Load<Theme>("res://assets/dialogue/dialogue_theme.tres");
        var font = (FontVariation)theme.DefaultFont;
        for (int width = 1; width <= Garble.MaxTofuWidth; width++)
        {
            int tofu = Garble.TofuOf(width).Value;
            AssertThat(((FontFile)font.BaseFont).HasChar(tofu)).IsFalse();
            AssertThat(font.Fallbacks.Any(fallback => fallback.HasChar(tofu))).IsTrue();
            AssertThat(font.GetCharSize(tofu, theme.DefaultFontSize).X).IsEqual(width);
        }
    }

    [TestCase]
    public async Task A_dialogue_plays_a_cutscene_until_it_ends_and_what_waits_resumes_in_the_next_tick()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "#.P.#",
            "#####"));
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);
        // The game adds the GameModeManager after the world, so this test does too.
        _manager = new GameModeManager { World = _run.Node };
        Tree.Root.AddChild(_manager);
        // Two ticks, so the room is running before the dialogue starts.
        await _run.Tick(RoomRun.Idle, 2);

        bool resumed = false;
        async TickTask Waits(ITick tick)
        {
            await new DialogueRunner(_box, _run.Node, "debug", "start", []).Show(tick);
            resumed = true;
        }
        // Show the dialogue as a trigger would: a DialogueRunner on the world's tick.
        _ = Waits(_run.Node.Tick);

        await _run.Tick(RoomRun.Idle);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Cutscene);
        // A dialogue is a cutscene, not a pause.
        AssertThat(Tree.Paused).IsFalse();

        // Each tick advances the box, as a press of its input would. Dialogue Manager fetches each line a frame or more after
        // it is asked for, so the loop moves on whenever a line is shown. The cap of 300 ticks (5 seconds) makes a
        // stuck dialogue fail the test rather than hang it.
        for (int i = 0; i < 300 && _box.IsPresenting; i++)
        {
            _box.Advance();
            await _run.Tick(RoomRun.Idle);
        }
        AssertThat(_box.IsPresenting).IsFalse();

        // Code awaiting the dialogue resumes in the world's next tick. Then, after the world's tick, the game goes back
        // to playing.
        await _run.Tick(RoomRun.Idle);
        AssertThat(resumed).IsTrue();
        AssertThat(_manager.GameMode).IsEqual(GameMode.Playing);
    }

    /// <summary>
    /// A room with a door at column 6, inside a room that runs from column 1 to column 8, named <paramref name="name"/>
    /// if one is given. The door's id is `door`, and it is 3 tiles high. Closed, it rests on the floor, and it opens
    /// upward to its stop, 3 tiles above where it starts. Callers rely on these facts. The room also contains
    /// <paramref name="others"/>.
    /// </summary>
    private static Room RoomWithDoor(string? name = null, params EntityConfig[] others)
    {
        string[] rows =
        [
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#P.......#",
            "##########",
        ];
        Room room = RoomRun.RoomOf(rows);
        // The door's stops: it closes at the floor and opens near the ceiling.
        var doorConfig = new BodyConfig.VerticalDoor
        {
            Placement = new() { Id = "door", MapOrigin = new Vector2I(6, 1), MapSize = new Vector2I(1, 3) },
            Name = name,
            OpenStop = new Vector2I(6, 7),
            CloseStop = new Vector2I(6, 0),
            ProximityTurnsOn = true,
        };
        return new Room(room.Name, room.Origin, TileGrid.FromText(rows), [.. room.EntityConfigs, doorConfig, .. others]);
    }

    /// <summary>
    /// Entity names are translated when they are read. A lookup also accepts the name as it is written in the data.
    /// </summary>
    [TestCase]
    public void A_name_is_translated_when_it_is_read_and_one_given_in_data_finds_its_entity()
    {
        _run = new RoomRun(RoomWithDoor(name: "Gate"));
        var translation = new Translation { Locale = "eo" };
        translation.AddMessage("Gate", "Pordego", "entity name");
        translation.AddMessage("B-CON", "B-KON", "entity kind");
        // Add the translation for this test only. The locale is restored and the translation removed in finally, so
        // other tests see the usual names.
        string locale = TranslationServer.GetLocale();
        TranslationServer.AddTranslation(translation);
        TranslationServer.SetLocale("eo");
        try
        {
            EntityState door = _run.State.GetEntity("door");
            AssertThat(door.Name).IsEqual("Pordego");
            AssertThat(door.UntranslatedName).IsEqual("Gate");
            AssertThat(_run.State.GetEntityNamed("Gate")).IsSame(door);
            AssertThat(_run.State.Player.Name).IsEqual("B-KON");
            AssertThat(_run.State.GetEntityNamed("B-CON")).IsSame(_run.State.Player);
            // GetSpeaker receives the translated name, since that is how a dialogue line names its speaker.
            AssertThat(_run.State.GetSpeaker("Pordego")).IsSame(door);
        }
        finally
        {
            TranslationServer.SetLocale(locale);
            TranslationServer.RemoveTranslation(translation);
        }
    }

    [TestCase]
    public async Task A_dialogue_names_its_speaker_and_waits_for_an_action_it_asks_of_it()
    {
        _run = new RoomRun(RoomWithDoor());
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);
        Entity door = _run.Node.EntitiesOf(BodyKind.VerticalDoor).Single();
        // The door's bottom when closed, to measure how far it rises by each line.
        float closed = door.Bottom();

        var lines = new List<(string Character, float Bottom)>();
        void Got(DialogueLine line) => lines.Add((line.Character, door.Bottom()));
        DialogueManager.GotDialogue += Got;
        try
        {
            TickTask presented = _box.Show(_run.Node.Tick, "debug", "act", [door]);
            // Ten seconds at most, so a dialogue that never ends fails the test rather than hanging it.
            for (int i = 0; i < 600 && _box.IsPresenting; i++)
            {
                _box.Advance();
                await _run.Tick(RoomRun.Idle);
            }
            AssertThat(presented.IsFinished).IsTrue();
        }
        finally
        {
            DialogueManager.GotDialogue -= Got;
        }

        // Lines name their speaker by the door's translated name.
        string name = _run.State.GetEntity("door").Name;
        AssertThat(lines.Select(line => line.Character)).ContainsExactly(name, name);
        // The door opens after the first line. The dialogue waits until the door has finished opening, so the second
        // line finds it raised by about three tiles.
        AssertFloat(lines[0].Bottom).IsEqualApprox(closed, 0.05f);
        AssertFloat(lines[1].Bottom).IsEqualApprox(closed + 3, 0.05f);
        AssertThat(_run.State.GetEntity<DoorState>("door").LastAction).IsEqual("Open");
    }

    /// <summary>
    /// Two robots walk right, away from the player. The dialogue is about the first one only. The robots are far enough
    /// from each other and from the wall that neither would turn around by itself.
    /// </summary>
    [TestCase]
    public async Task A_robot_that_a_dialogue_is_about_faces_the_player_and_stands_still_until_it_ends()
    {
        var state = new GameState { Facility = { RobotDisposition = nameof(RobotDisposition.Awake) } };
        _run = new RoomRun(
            RoomRun.RoomOf(
                "########################",
                "#......................#",
                "#P..R.......R..........#",
                "########################"),
            state: state);
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);
        _manager = new GameModeManager { World = _run.Node };
        Tree.Root.AddChild(_manager);
        int modeChanges = 0;
        _manager.GameModeChanged += () => modeChanges++;
        RobotEntity[] robots = [.. _run.Node.EntitiesOf(BodyKind.Robot).Cast<RobotEntity>().OrderBy(r => r.Position.X)];
        await _run.Tick(RoomRun.Idle, 30);
        AssertThat(robots[0].Facing).IsEqual(1);

        TickTask shown = new DialogueRunner(_box, _run.Node, "debug", "start", [robots[0]]).Show(_run.Node.Tick);
        // Ten ticks to stop walking.
        await _run.Tick(RoomRun.Idle, 10);
        float[] stopped = [.. robots.Select(r => r.Position.X)];
        await _run.Tick(RoomRun.Idle, 30);
        AssertThat(robots[0].Position.X).IsEqualApprox(stopped[0], 0.01f);
        AssertThat(robots[0].Facing).IsEqual(-1);
        AssertThat(robots[1].Position.X).IsGreater(stopped[1] + 0.1f);
        // The cutscene starts once, not on each tick.
        AssertThat(modeChanges).IsEqual(1);

        // Ten seconds at most, so a dialogue that never ends fails the test rather than hanging it.
        for (int i = 0; i < 600 && !shown.IsFinished; i++)
        {
            _box.Advance();
            await _run.Tick(RoomRun.Idle);
        }
        // The robot goes on the way it was going, away from the player.
        await _run.Tick(RoomRun.Idle, 30);
        AssertThat(robots[0].Facing).IsEqual(1);
        AssertThat(robots[0].Position.X).IsGreater(stopped[0] + 0.1f);
    }

    /// <summary>A trigger has no body, so the dialogue can't find it among the world's bodies.</summary>
    [TestCase]
    public async Task A_dialogue_can_turn_on_a_trigger_by_its_name()
    {
        var trigger = new ControlConfig.Trigger
        {
            Placement = new() { Id = "trigger", MapOrigin = new Vector2I(3, 1), MapSize = Vector2I.One },
            Name = "Door Trigger",
            Step = new Step("door", TriggerAction.Open),
            StartsOn = false,
            FiredBy = TriggerFiredBy.Interact,
            Prompt = "Interact",
        };
        _run = new RoomRun(RoomWithDoor(name: null, trigger));
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);
        _ = _box.Show(_run.Node.Tick, "debug", "start", []);
        await _run.Tick(RoomRun.Idle, 5);
        AssertThat(_run.State.GetEntity<SwitchState>("trigger").IsOn).IsFalse();

        Task done = _box.RequestAction(_run.State.GetEntityNamed("Door Trigger"), "TurnOn");
        await _run.Tick(RoomRun.Idle, 5);
        AssertThat(done.IsCompletedSuccessfully).IsTrue();
        AssertThat(_run.State.GetEntity<SwitchState>("trigger").IsOn).IsTrue();
    }

    /// <summary>
    /// The first line of the debug dialogue <c>start</c> has no responses, and the second has two. The prompt shows only
    /// once the first has typed out, and again, with another word, once the responses show.
    /// </summary>
    [TestCase]
    public async Task A_prompt_shows_what_advances_only_when_the_player_can_go_on()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "#.P.#",
            "#####"));
        _box = new DialogueBox { World = _run.Node, GameState = _run.State, Visible = true };
        Tree.Root.AddChild(_box);
        Control shown = _box.GetChildren().OfType<Control>().Single();
        var line = shown.GetNode<GarbledDialogueLabel>("%Line");
        var prompt = shown.GetNode<ActionPrompt>("%NextPrompt");
        var responses = shown.GetNode<Control>("%ResponsesInner");

        _ = _box.Show(_run.Node.Tick, "debug", "start", []);
        // Ten seconds at most for each wait, so a prompt that never shows fails the test rather than hanging it.
        bool sawTyping = false;
        for (int i = 0; i < 600 && !prompt.IsVisibleInTree(); i++)
        {
            sawTyping |= line.IsTyping;
            await _run.Tick(RoomRun.Idle);
        }
        AssertThat(sawTyping).IsTrue();
        AssertThat(prompt.IsVisibleInTree()).IsTrue();
        string next = prompt.TextLabel.Text;

        _box.Advance();
        for (int i = 0; i < 600 && !responses.IsVisibleInTree(); i++)
        {
            // Pressing only while the line types means that no press chooses a response as soon as they show.
            if (line.IsTyping)
            {
                _box.Advance();
            }
            await _run.Tick(RoomRun.Idle);
            AssertThat(prompt.IsVisibleInTree()).IsEqual(responses.IsVisibleInTree());
        }
        AssertThat(prompt.IsVisibleInTree()).IsTrue();
        AssertThat(prompt.TextLabel.Text).IsNotEqual(next);
    }

    /// <summary>
    /// The debug dialogue <c>responses</c> loops until its last response, which is untracked. Before it are a question,
    /// and a response that isn't allowed.
    /// </summary>
    [TestCase]
    public async Task A_player_who_only_advances_is_led_past_what_they_have_chosen_and_what_is_not_allowed()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "#.P.#",
            "#####"));
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);

        TickTask presented = _box.Show(_run.Node.Tick, "debug", "responses", []);
        // Ten seconds at most, so a dialogue that never ends fails the test rather than hanging it.
        for (int i = 0; i < 600 && _box.IsPresenting; i++)
        {
            _box.Advance();
            await _run.Tick(RoomRun.Idle);
        }

        AssertThat(presented.IsFinished).IsTrue();
        AssertThat(_run.State.IsResponseChosen("debug", "responses", "Question?")).IsTrue();
        AssertThat(_run.State.IsResponseChosen("debug", "responses", "Not allowed.")).IsFalse();
        AssertThat(_run.State.IsResponseChosen("debug", "responses", "Never mind.")).IsFalse();
    }

    /// <summary>A scene without a world, such as a cutscene of its own, can present a dialogue on real time.</summary>
    [TestCase]
    public async Task A_dialogue_that_asks_for_no_action_needs_no_world()
    {
        var scheduler = new RealTimeScheduler();
        Tree.Root.AddChild(scheduler);
        try
        {
            _box = new DialogueBox { GameState = new GameState() };
            Tree.Root.AddChild(_box);

            TickTask presented = _box.Show(scheduler.Tick, "debug", "start", []);
            // Ten seconds at most, so a dialogue that never ends fails the test rather than hanging it.
            for (int i = 0; i < 600 && _box.IsPresenting; i++)
            {
                _box.Advance();
                await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
            }

            AssertThat(presented.IsFinished).IsTrue();
            AssertThat(presented.IsCancelled).IsFalse();
        }
        finally
        {
            scheduler.Free();
        }
    }

    [TestCase]
    public void Dropping_the_world_drops_its_dialogue_so_that_the_next_world_presents_its_own_at_once()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#####",
            "#.P.#",
            "#####"));
        _box = new DialogueBox { World = _run.Node, GameState = _run.State };
        Tree.Root.AddChild(_box);

        TickTask dropped = _box.Show(_run.Node.Tick, "debug", "start", []);
        AssertThat(_box.IsPresenting).IsTrue();
        _run.Node.StopAndQueueFree();
        AssertThat(dropped.IsCancelled).IsTrue();
        AssertThat(_box.IsPresenting).IsFalse();

        // The dropped dialogue no longer runs, so a new one presents at once instead of queuing behind it.
        // This scheduler's tick stands in for the next world's tick.
        var next = new TickScheduler(Rethrow);
        _ = _box.Show(next.Tick, "debug", "start", []);
        AssertThat(_box.IsPresenting).IsTrue();
        next.Stop();
    }

    [TestCase]
    public async Task In_a_cutscene_the_player_gets_no_input()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#######",
            "#.....#",
            "#..P..#",
            "#######"));
        _run.Node.GameModeSource = () => GameMode.Cutscene;
        float start = _run.Node.Player.Position.X;

        await _run.Tick(RoomRun.Right, 30);

        AssertThat(Mathf.Abs(_run.Node.Player.Position.X - start)).IsLess(0.01f);
    }

    [TestCase]
    public async Task A_jump_held_as_a_cutscene_ends_jumps_only_when_pressed_again()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "#######",
            "#.....#",
            "#.....#",
            "#.....#",
            "#.....#",
            "#..P..#",
            "#######"));
        GameMode mode = GameMode.Cutscene;
        _run.Node.GameModeSource = () => mode;
        await _run.Tick(RoomRun.Idle, 10);
        float ground = _run.Node.Player.Position.Y;

        // The cutscene ignores the player's input, so holding jump during it does nothing.
        await _run.Tick(RoomRun.Jump, 5);
        // Jump is pressed during the cutscene, as it would be to end a dialogue, and is still held when play resumes.
        mode = GameMode.Playing;
        await _run.Tick(RoomRun.Jump, 10);
        // Holding jump through the end of the cutscene isn't a new press, so the player doesn't jump.
        AssertThat(_run.Node.Player.Position.Y - ground).IsLess(0.01f);

        // Release the button, then press it again to jump.
        await _run.Tick(RoomRun.Idle);
        await _run.Tick(RoomRun.Jump, 10);
        AssertThat(_run.Node.Player.Position.Y - ground).IsGreater(0.5f);
    }

    /// <summary>
    /// The three cases are a title that the file contains, a title it lacks, and a file that doesn't exist.
    /// </summary>
    [TestCase("debug", "start", true)]
    [TestCase("debug", "missing", false)]
    [TestCase("missing", "start", false)]
    public void A_world_builds_only_if_each_dialogue_names_a_title_its_file_holds(string file, string title, bool builds)
    {
        var player = new ControlConfig.PlayerStart
        {
            Placement = new() { Id = "player-start", MapOrigin = Vector2I.Zero, MapSize = new Vector2I(1, 2) },
        };
        var dialogue = new ControlConfig.Dialogue
        {
            Placement = new() { Id = "dialogue", MapOrigin = new Vector2I(1, 0), MapSize = Vector2I.One },
            File = file,
            Title = title,
        };
        var world = new World("Test", [new Room("Test", default, new TileGrid(3, 3), [player, dialogue])]);
        _box = new DialogueBox();
        Tree.Root.AddChild(_box);

        if (builds)
        {
            RoomRun.FreeAndFinalize(WorldNode.Build(world, new GameState(world), new AssetLibrary(), dialogue: _box));
        }
        else
        {
            AssertThrown(() => WorldNode.Build(world, new GameState(world), new AssetLibrary(), dialogue: _box)).IsInstanceOf<ArgumentException>();
        }
    }
}
