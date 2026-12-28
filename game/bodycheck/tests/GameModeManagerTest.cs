using System;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Camera;
using BodyCheck.Core;
using BodyCheck.Core.Scripts;
using BodyCheck.Modes;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests the stack of modes in <see cref="GameModeManager"/>, and that <see cref="CameraRig"/> follows the map in it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GameModeManagerTest
{
    /// <summary>More ticks than the camera takes to move to or from the map.</summary>
    private const int MapMoveTicks = 40;

    private static readonly PlayerInput Aim = new(1, 0, PhaseHeld: true);

    private RoomRun _run = null!;
    private GameModeManager _manager = null!;
    private CameraRig? _rig;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task SetUp()
    {
        _run = new RoomRun(RoomRun.RoomOf(
            "##########",
            "#........#",
            "#...PR...#",
            "##########"));
        _manager = new GameModeManager { World = _run.Node };
        Tree.Root.AddChild(_manager);
        await _run.Tick(RoomRun.Idle, 3);
    }

    [AfterTest]
    public void TearDown()
    {
        _rig?.Free();
        _rig = null;
        _manager.Free();
        _run.Free();
    }

    private GameMode[] Modes => [.. _manager.ModeStates.Select(state => state.Mode)];

    /// <summary>Makes <paramref name="request"/> of the manager, and runs the tick that applies it.</summary>
    private async Task Apply(Action request, PlayerInput? input = null)
    {
        request();
        await _run.Tick(input ?? RoomRun.Idle);
    }

    [TestCase]
    public async Task The_menu_opens_over_the_map_and_closes_to_it()
    {
        await Apply(_manager.OpenMap);
        await Apply(_manager.OpenMenu);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Map, GameMode.Menu);

        // The map neither opens nor closes under the menu.
        await Apply(_manager.OpenMap);
        await Apply(_manager.CloseMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Map, GameMode.Menu);

        await Apply(_manager.CloseMenu);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Map);
        AssertThat(Tree.Paused).IsTrue();

        await Apply(_manager.CloseMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.EndingMap);
        await Apply(_manager.NotLookingAtMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing);
        AssertThat(Tree.Paused).IsFalse();
    }

    [TestCase]
    public async Task The_map_does_not_open_over_the_menu()
    {
        await Apply(_manager.OpenMenu);
        await Apply(_manager.OpenMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Menu);
    }

    [TestCase]
    public async Task A_closing_map_opens_again()
    {
        await Apply(_manager.OpenMap);
        await Apply(_manager.CloseMap);
        await Apply(_manager.OpenMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Map);
    }

    /// <summary>The camera reports its arrival only once, so the manager can't ignore a report made under the menu.</summary>
    [TestCase]
    public async Task A_map_that_finishes_closing_as_the_menu_opens_ends_under_it()
    {
        await Apply(_manager.OpenMap);
        await Apply(_manager.CloseMap);
        _manager.OpenMenu();
        await Apply(_manager.NotLookingAtMap);
        AssertThat(Modes).ContainsExactly(GameMode.Playing, GameMode.Menu);
        AssertThat(Tree.Paused).IsTrue();

        await Apply(_manager.CloseMenu);
        AssertThat(Modes).ContainsExactly(GameMode.Playing);
        AssertThat(Tree.Paused).IsFalse();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_cutscene_goes_on_after_the_menu_closes(bool overMap)
    {
        IDisposable cutscene = _run.Node.RequestCutscene(new CutsceneOptions(Letterbox: true));
        await _run.Tick(RoomRun.Idle);
        GameModeState state = _manager.ModeStates[0];
        AssertThat(state.Mode).IsEqual(GameMode.Cutscene);

        if (overMap)
        {
            await Apply(_manager.OpenMap);
        }
        await Apply(_manager.OpenMenu);
        AssertObject(_manager.ModeStates[0]).IsSame(state);
        await Apply(_manager.CloseMenu);
        if (overMap)
        {
            await Apply(_manager.CloseMap);
            await Apply(_manager.NotLookingAtMap);
        }
        AssertThat(Modes).ContainsExactly(GameMode.Cutscene);
        AssertObject(_manager.ModeStates[0]).IsSame(state);

        cutscene.Dispose();
        await _run.Tick(RoomRun.Idle);
        AssertThat(Modes).ContainsExactly(GameMode.Playing);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_slowdown_goes_on_where_it_stopped_after_the_menu_closes(bool overMap)
    {
        for (int i = 0; i < 60 && _manager.SlowdownFactor > 0.7; i++)
        {
            await _run.Tick(Aim);
        }
        AssertThat(_manager.GameMode).IsEqual(GameMode.SlowingForPhase);
        double factor = _manager.SlowdownFactor;

        if (overMap)
        {
            await Apply(_manager.OpenMap, Aim);
        }
        await Apply(_manager.OpenMenu, Aim);
        await _run.Tick(Aim, 30);
        AssertThat(_manager.SlowdownFactor).IsEqual(1.0);
        await Apply(_manager.CloseMenu, Aim);
        if (overMap)
        {
            await Apply(_manager.CloseMap, Aim);
            await Apply(_manager.NotLookingAtMap, Aim);
        }

        // The slowdown has gone one tick further, which is about 0.03.
        AssertThat(_manager.GameMode).IsEqual(GameMode.SlowingForPhase);
        AssertThat(_manager.SlowdownFactor).IsBetween(factor - 0.04, factor - 0.02);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task The_menu_freezes_the_maps_move_until_it_closes(bool closing)
    {
        _rig = new CameraRig(_manager);
        Tree.Root.AddChild(_rig);
        _rig.Follow(_run.Node);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        float play = _rig.Camera.GlobalPosition.Z;
        await Apply(_manager.OpenMap);
        if (closing)
        {
            await _run.Tick(RoomRun.Idle, MapMoveTicks);
            await Apply(_manager.CloseMap);
        }
        await _run.Tick(RoomRun.Idle, 5);

        await Apply(_manager.OpenMenu);
        Vector3 position = _rig.Camera.GlobalPosition;
        float amount = _rig.MapAmount;
        AssertThat(amount).IsBetween(0.1f, 0.9f);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        AssertThat(Modes).ContainsExactly(
            GameMode.Playing, closing ? GameMode.EndingMap : GameMode.Map, GameMode.Menu);
        AssertThat(_rig.Camera.GlobalPosition).IsEqual(position);
        AssertThat(_rig.MapAmount).IsEqual(amount);

        await Apply(_manager.CloseMenu);
        AssertThat(_manager.GameMode).IsEqual(closing ? GameMode.EndingMap : GameMode.Map);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        AssertThat(_manager.GameMode).IsEqual(closing ? GameMode.Playing : GameMode.Map);
        AssertThat(_rig.MapAmount).IsEqual(closing ? 0f : 1f);
        AssertThat(Mathf.IsEqualApprox(_rig.Camera.GlobalPosition.Z, play, 0.01f)).IsEqual(closing);
    }

    [TestCase]
    public async Task The_map_stays_where_it_is_under_the_menu()
    {
        _rig = new CameraRig(_manager);
        Tree.Root.AddChild(_rig);
        _rig.Follow(_run.Node);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        await Apply(_manager.OpenMap);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        Vector3 position = _rig.Camera.GlobalPosition;

        await Apply(_manager.OpenMenu);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        AssertThat(_rig.Camera.GlobalPosition).IsEqual(position);
        await Apply(_manager.CloseMenu);
        await _run.Tick(RoomRun.Idle, MapMoveTicks);
        AssertThat(_rig.Camera.GlobalPosition).IsEqual(position);
        AssertThat(_manager.GameMode).IsEqual(GameMode.Map);
    }
}
