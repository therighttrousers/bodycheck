using System;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.State;
using BodyCheck.Visuals;

using Godot;

namespace BodyCheck.Tests;

/// <summary>
/// A test's world. It builds a <see cref="WorldNode"/> for a room and steps it one physics tick at a time, with the
/// input that the test gives. <see cref="Tick"/> steps the game, and <see cref="PausedTick"/> steps it while the game
/// is paused. Free the run when the test ends.
/// </summary>
public sealed class RoomRun
{
    /// <summary>Input that presses nothing.</summary>
    public static readonly PlayerInput Idle = new(0, 0, false);

    /// <summary>Input that presses right.</summary>
    public static readonly PlayerInput Right = new(1, 0, false);

    /// <summary>Input that presses left.</summary>
    public static readonly PlayerInput Left = new(-1, 0, false);

    /// <summary>Input that presses jump.</summary>
    public static readonly PlayerInput Jump = new(0, 0, true);

    /// <summary>
    /// The input that the player controller reads on each tick. <see cref="Tick"/> and <see cref="PausedTick"/> set it.
    /// </summary>
    private PlayerInput _input = Idle;

    /// <summary>
    /// Builds a world for <paramref name="room"/> and adds it to the scene tree. The controllers run unless
    /// <paramref name="controllersEnabled"/> is false.
    /// </summary>
    /// <param name="savePointId">
    /// The save point that the player starts at, as <see cref="WorldNode.Build"/> receives it.
    /// </param>
    /// <param name="scripts">
    /// The scripts that the room's Script entities run, as <see cref="WorldNode.Build"/> receives them.
    /// </param>
    /// <param name="state">
    /// The game state, which is populated for the room as a world built again receives its state, so entities it
    /// already contains keep their state. If null, a new game's state is used, but with the robots awake and attacking.
    /// </param>
    public RoomRun(
        Room room,
        bool controllersEnabled = true,
        string? savePointId = null,
        IScriptLibrary? scripts = null,
        GameState? state = null)
    {
        var world = new World(room);
        State = state ?? new GameState { Facility = { RobotDisposition = nameof(RobotDisposition.Attacking) } };
        State.Populate(world);
        Node = WorldNode.Build(world, State, new AssetLibrary(), savePointId: savePointId, scripts: scripts);
        Node.PlayerController.UserInputSource = () => _input;
        Node.ControllersEnabled = controllersEnabled;
        Tree.Root.AddChild(Node);
    }

    /// <summary>The world node that the run steps.</summary>
    public WorldNode Node { get; }

    /// <summary>The game state that the world uses.</summary>
    public GameState State { get; }

    /// <summary>The room's player.</summary>
    public Entity Player => Node.Player;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    /// <summary>
    /// Makes a room named "Test" from rows of text, one row of tiles and entities per line, with the top row first.
    /// </summary>
    public static Room RoomOf(params string[] rows) => Room.FromText("Test", string.Join('\n', rows));

    /// <summary>Frees the run's world node. See <see cref="FreeAndFinalize"/>.</summary>
    public void Free() => FreeAndFinalize(Node);

    /// <summary>
    /// Frees <paramref name="node"/>, then collects garbage and waits for finalizers. Godot crashes if a finalizer runs
    /// while it shuts down, so no finalizer may be left when the last test ends. Every test that frees a world must
    /// free it with this. The finalizers are those of the C# objects that the node leaves behind, such as the wrappers
    /// of its meshes and shapes. The node is checked first, since a world the test has dropped may already be freed.
    /// </summary>
    public static void FreeAndFinalize(Node node)
    {
        if (GodotObject.IsInstanceValid(node))
        {
            node.Free();
        }
        Finalizers.RunPending();
    }

    /// <summary>
    /// Steps the game by <paramref name="ticks"/> physics ticks with <paramref name="input"/> applied.
    /// <paramref name="eachTick"/>, when given, runs after each tick, for tests that change something between ticks.
    /// </summary>
    public async Task Tick(PlayerInput input, int ticks = 1, Action? eachTick = null)
    {
        _input = input;
        for (int i = 0; i < ticks; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
            eachTick?.Invoke();
        }
    }

    /// <summary>
    /// Runs the room's controllers for <paramref name="ticks"/> ticks with <paramref name="input"/> applied, as the
    /// game does while it is paused because a controller asked for the pause (<see cref="WorldNode.PauseRequested"/>).
    /// The bodies get no physics step. Pause the tree before calling this.
    /// </summary>
    public async Task PausedTick(PlayerInput input, int ticks = 1)
    {
        _input = input;
        for (int i = 0; i < ticks; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
            Node.StepPaused();
        }
    }
}

/// <summary>Edges of an entity's box, and its momentum along x, for measuring entities in tests.</summary>
public static class EntityExtensions
{
    public static float Left(this Entity node) => node.Position.X - node.HalfSize.X;
    public static float Right(this Entity node) => node.Position.X + node.HalfSize.X;
    public static float Bottom(this Entity node) => node.Position.Y - node.HalfSize.Y;
    public static float Top(this Entity node) => node.Position.Y + node.HalfSize.Y;
    public static float MomentumX(this Entity node) => node.Mass * node.LinearVelocity.X;
}
