using System.Diagnostics;

using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Maths;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// A simulated world: its tiles, drawn room by room, and its entities with their controllers. Each physics tick it
/// steps every entity that can process, before the engine's own step, so that an entity's controller stops with
/// whatever pauses or disables its body. It has no camera or input of its own, so tests can use it as it is. The game
/// gives it what to draw through <see cref="IAssetLibrary"/>, so that Core doesn't know the game's assets.
/// </summary>
/// <remarks>
/// The tile colliders are one mesh for the whole world, not one for each room, so that no seam between rooms or between
/// tiles can catch a body.
/// </remarks>
public partial class WorldNode : Node3D, IScriptWorld
{
    /// <summary>
    /// The physics process priority of a world. Code that must run before the world's physics tick uses a lower
    /// priority, and code that must run after it uses a higher one. Code that must be ordered against the world, such
    /// as code that pauses it, sets its priority from this constant. The game's mode manager does so, so that each tick
    /// is either played or paused, never both.
    /// </summary>
    public const int PhysicsPriority = 0;

    /// <summary>
    /// The Z of the front and the back of the world's tile, door-stop and trigger colliders. The back is half a tile
    /// past <see cref="Constants.BackgroundZ"/>, so that they span the background strip.
    /// </summary>
    private const float FrontZ = 1.5f, BackZ = Constants.BackgroundZ - 0.5f;

    /// <summary>The depth, in tiles, of the door-stop and trigger colliders, which span both strips.</summary>
    private const float Depth = FrontZ - BackZ;

    /// <summary>The Z of the middle of the door-stop and trigger colliders.</summary>
    private const float MiddleZ = (FrontZ + BackZ) / 2;

    /// <summary>The entities in the world, by id. Ordered, so that entities step in the same order each time.</summary>
    private readonly OrderedDictionary<string, Entity> _entities = [];

    /// <summary>The configs of the world's bodies, by id, except the player and its block.</summary>
    private readonly OrderedDictionary<string, EntityConfig> _configs = [];

    /// <summary>
    /// The entities that <see cref="Remove"/> has marked. <see cref="FlushRemovals"/> takes them out of the world.
    /// </summary>
    private readonly List<Entity> _removed = [];

    /// <summary>The static body that contains the colliders of the world's tiles.</summary>
    private readonly StaticBody3D _tiles;

    /// <summary>
    /// Whether the features have changed since they were last applied. Starts true, so they apply on the first step.
    /// </summary>
    private bool _featuresChanged = true;

    /// <summary>Queues the actions that entities request during a step.</summary>
    private readonly Defer _defer = new();

    /// <summary>Whether a physics tick has run. Triggers are fired and tasks run only after the first tick.</summary>
    private bool _stepped;

    /// <summary>
    /// Whether the first trigger check has run. That check fires the <see cref="TriggerFiredBy.WorldStart"/>
    /// triggers, and no other check does.
    /// </summary>
    private bool _started;

    /// <summary>
    /// Runs the world's tasks. A task that throws is logged as an error. A run that a scope's end cut short, and that
    /// nothing awaited, is logged as a warning.
    /// </summary>
    private readonly TickScheduler _scheduler = new(
        e => GD.PushError(e.ToString()),
        e => GD.PushWarning($"A scope's ending cut short a run that nothing awaited: {e}"));

    /// <summary>
    /// The game mode on the last tick on which the controllers stepped, or null before the first.
    /// <see cref="NotifyGameModeChanged"/> compares it with the current mode.
    /// </summary>
    private GameMode? _steppedGameMode;

    /// <summary>
    /// The areas of the world's triggers, in the order of the world's controls. That order decides the order in which
    /// triggers touched in the same tick are fired, and it breaks ties in <see cref="ChooseInteractTrigger"/>.
    /// </summary>
    private readonly List<TriggerArea> _triggerAreas = [];

    /// <summary>The scripts that the world's script runners have started.</summary>
    private readonly RunningScripts _runningScripts = new();

    /// <summary>The cutscene requests that are open.</summary>
    private readonly HashSet<CutsceneRequest> _cutsceneHolds = [];

    /// <summary>
    /// Builds a node for <paramref name="world"/>. The caller adds the node to the scene tree.
    /// </summary>
    /// <remarks>
    /// It validates the dialogues and scripts before it builds anything, so that a world that fails validation builds
    /// no nodes. Godot creates a node's engine object before its constructor's body runs, so a failed validation would
    /// leave that object unfreed.
    /// </remarks>
    /// <param name="world">The world to build.</param>
    /// <param name="gameState">
    /// The game's state, which the caller must have populated from <paramref name="world"/>. The world's switches and
    /// doors read and write it, and the player's controller reads the player's abilities from it.
    /// </param>
    /// <param name="assets">Supplies the visuals for the world's player, tiles, rooms, and bodies.</param>
    /// <param name="playerBody">The player's body tuning, or null for <see cref="BodyTuning.Player"/>.</param>
    /// <param name="savePointId">
    /// The id of the save point to start at, or null to start at the player start. The save point becomes
    /// <see cref="CurrentSavePoint"/>. An id that isn't a save point in the world is ignored.
    /// </param>
    /// <param name="dialogue">Presents the world's dialogues. Required if the world has any.</param>
    /// <param name="scripts">Supplies the world's scripts. Required if the world has any.</param>
    /// <returns>The new node, which isn't yet in a scene tree.</returns>
    /// <exception cref="ArgumentException">
    /// The world has a dialogue or script that <paramref name="dialogue"/> or <paramref name="scripts"/> can't present
    /// or run.
    /// </exception>
    public static WorldNode Build(
        World world,
        IGameState gameState,
        IAssetLibrary assets,
        BodyTuning? playerBody = null,
        string? savePointId = null,
        IDialoguePresenter? dialogue = null,
        IScriptLibrary? scripts = null)
    {
        ValidateDialogues(world, dialogue);
        ValidateScripts(world, scripts);
        return new WorldNode(world, gameState, assets, playerBody, savePointId, dialogue, scripts);
    }

    /// <summary>
    /// Builds the node's children and entities from the arguments of <see cref="Build"/>. Only <see cref="Build"/>
    /// should call this, since <see cref="Build"/> validates the dialogues and scripts first.
    /// </summary>
    private WorldNode(
        World world,
        IGameState gameState,
        IAssetLibrary assets,
        BodyTuning? playerBody,
        string? savePointId,
        IDialoguePresenter? dialogue,
        IScriptLibrary? scripts)
    {
        World = world;
        GameState = gameState;
        CurrentSavePoint =
            savePointId is null ? null : world.ConfigsById.GetValueOrDefault(savePointId) as EntityConfig.SavePoint;
        // Where the player starts is where a hazard moves it back to, until it activates a hazard respawn. So a hazard
        // respawn missing from a level, or out of the player's way, can't send the player farther back than this.
        CurrentHazardRespawn = (EntityConfig?)CurrentSavePoint ?? world.PlayerStart;
        ProcessPhysicsPriority = PhysicsPriority;

        _tiles = new StaticBody3D
        {
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = Features.Current.TileDefaultFriction, Bounce = 0 },
            CollisionLayer = (uint)PhysicsLayer.Static,
        };
        _tiles.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = TileSurface(World) } });
        AddChild(_tiles);

        // The door-stop body is what doors stop against, because a door passes through tiles to hide in them. Nothing
        // else collides with it.
        var doorStops = new StaticBody3D { CollisionLayer = (uint)PhysicsLayer.DoorStop };
        foreach (Vector2I cell in DoorStopCells(World))
        {
            var position = new Vector3(cell.X + 0.5f, cell.Y + 0.5f, MiddleZ);
            doorStops.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1, 1, Depth) }, Position = position });
        }
        AddChild(doorStops);

        foreach (var room in world.Rooms)
        {
            AddChild(assets.GetRoomVisual(room));
        }

        // The block starts disabled, until the player spawns it, because a disabled body is out of the engine's space
        // and isn't stepped.
        PlayerBlock = new Entity(
            Constants.PlayerBlockId,
            BodyTuning.PlayerBlock,
            assets.GetPlayerBlockVisual(BodyTuning.PlayerBlock.HalfSize))
        {
            ProcessMode = ProcessModeEnum.Disabled,
            Visible = false,
        };

        Player = new PlayerEntity(Constants.PlayerId, playerBody ?? BodyTuning.Player, assets.GetPlayerVisual());
        PlayerLight = new OmniLight3D { OmniRange = 15, ShadowEnabled = true, Position = new Vector3(0, 0, PlayerLightZ) };
        Player.AddChild(PlayerLight);
        Player.Position = StartPosition(Player, CurrentHazardRespawn);
        AddChild(Player);
        // Entities step in the order they were added, so the player steps first and the player block last.
        _entities[Player.Id] = Player;

        var bodies = new Dictionary<string, Entity>();
        foreach (EntityConfig config in world.Bodies)
        {
            Entity entity = config.Kind switch
            {
                EntityKind.Robot => CreateRobot((EntityConfig.Robot)config, assets.GetEntityVisual(config)),
                EntityKind.Platform => CreatePlatform((EntityConfig.Platform)config, assets.GetEntityVisual(config)),
                EntityKind.Block => CreateBlock((EntityConfig.Block)config, assets.GetEntityVisual(config)),
                EntityKind.VerticalDoor => CreateVerticalDoor((EntityConfig.VerticalDoor)config, assets.GetEntityVisual(config)),
                EntityKind.Lampfly => CreateLampfly((EntityConfig.Lampfly)config, assets.GetEntityVisual(config)),
                EntityKind.BackgroundProp => CreateBackgroundProp((EntityConfig.BackgroundProp)config, assets.GetEntityVisual(config)),

                EntityKind.PlayerStart or EntityKind.SavePoint or EntityKind.HazardRespawn or EntityKind.Trigger
                    or EntityKind.Sequence or EntityKind.Fanout or EntityKind.Once or EntityKind.Dialogue or EntityKind.Script => throw new UnreachableException($"A {config.Kind} has no body."),
            };

            Debug.Assert(entity.GetType() == EntityClassOf(config.Kind), "EntityClassOf agrees with what is built.");
            entity.Position = StartPosition(entity, config);
            AddChild(entity);
            _entities[config.Id] = entity;
            _configs[config.Id] = config;
            bodies[config.Id] = entity;
        }

        foreach (EntityConfig config in world.Bodies.Concat(world.Controls))
        {
            Node3D marker = assets.GetMapMarkerVisual(config.MapSize, config.MapColor);
            marker.Position = config.MapCenter.ToVector3(Constants.ForegroundZ);
            MapMarkers.AddChild(marker);
        }
        AddChild(MapMarkers);

        AddChild(PlayerBlock);
        _entities[PlayerBlock.Id] = PlayerBlock;

        // Set here, not in CreatePlayer, because only the constructor can set this get-only property.
        PlayerController = new PlayerController(Player, gameState);
        Player.Controller = PlayerController;

        // Routes are built after the bodies and their controllers exist, because a body's controller is the target that
        // runs the actions routed to it.
        Triggers = BuildRoutes(bodies, dialogue, scripts);

        foreach (EntityConfig.Trigger trigger in world.Controls.OfType<EntityConfig.Trigger>())
        {
            // Areas detect only the character layer, because for now only the player fires a trigger.
            var area = new Area3D
            {
                CollisionLayer = (uint)PhysicsLayer.Trigger,
                CollisionMask = (uint)PhysicsLayer.Character,
                Monitorable = false,
            };
            var size = new Vector3(trigger.MapSize.X, trigger.MapSize.Y, Depth);
            area.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            // An area that moves with an entity is that entity's child, so it goes with the entity when the entity is
            // removed. Its position is offset by where the entity starts, so the area begins where the trigger is on
            // the map.
            Entity? movesWith = trigger.MovesWith is string id ? bodies[id] : null;
            area.Position = trigger.MapCenter.ToVector3(MiddleZ) - (movesWith?.Position ?? Vector3.Zero);
            (movesWith ?? (Node)this).AddChild(area);
            _triggerAreas.Add(new TriggerArea(trigger, area, Triggers[trigger.Id], movesWith));
        }
    }

    /// <summary>
    /// Builds the action targets for the world's controls, and returns the trigger runners by id. A body's target is
    /// its controller.
    /// </summary>
    /// <remarks>
    /// The world's data has checked that each step's target is in the world and responds to its action, so finding the
    /// target when the step runs can't fail. <see cref="Build"/> has validated the dialogues and scripts, so this
    /// method can assume that <paramref name="dialogue"/> and <paramref name="scripts"/> are non-null where the world
    /// needs them.
    /// </remarks>
    private Dictionary<string, TriggerRunner> BuildRoutes(
        Dictionary<string, Entity> bodies, IDialoguePresenter? dialogue, IScriptLibrary? scripts)
    {
        var targets = new Dictionary<string, IActionTarget>();
        var triggers = new Dictionary<string, TriggerRunner>();

        // Each step finds its target when it runs, because a route may lead back to an entity that is still being
        // built, such as a trigger that its own route turns off.
        Call CallOf(Step step) => new(() => targets[step.TargetId], step.Action);
        Call[] CallsOf(IReadOnlyList<Step> steps) => [.. steps.Select(CallOf)];
        Func<IGameState.ISwitchState> SwitchStateOf(EntityConfig config) =>
            () => GameState.GetEntity<IGameState.ISwitchState>(config.Id);

        foreach ((string id, Entity body) in bodies)
        {
            if (body.Controller is IActionTarget controller)
            {
                targets[id] = controller;
            }
        }

        foreach (EntityConfig config in World.Controls)
        {
            switch (config)
            {
                case EntityConfig.Trigger trigger:
                    targets[config.Id] = triggers[config.Id] =
                        new TriggerRunner(CallOf(trigger.Step), SwitchStateOf(trigger));
                    break;
                case EntityConfig.Sequence sequence:
                    targets[config.Id] = new SequenceRunner(CallsOf(sequence.Steps));
                    break;
                case EntityConfig.Fanout fanout:
                    targets[config.Id] = new FanoutRunner(CallsOf(fanout.Steps));
                    break;
                case EntityConfig.Once once:
                    targets[config.Id] = new OnceRunner(CallOf(once.Step), SwitchStateOf(once));
                    break;
                case EntityConfig.Dialogue lines:
                    targets[config.Id] = new DialogueRunner(
                        dialogue!, this, lines.File, lines.Title, [.. lines.Entities.Select(id => bodies[id])]);
                    break;
                case EntityConfig.Script script:
                    targets[config.Id] = new ScriptRunner(
                        scripts!, script.ClassName, [.. script.Entities.Select(id => bodies[id])], this, _runningScripts);
                    break;
                case EntityConfig.SavePoint savePoint:
                    targets[config.Id] = new Activation(() =>
                    {
                        CurrentSavePoint = savePoint;
                        SavePointActivated?.Invoke(savePoint);
                    });
                    break;
                case EntityConfig.HazardRespawn hazardRespawn:
                    targets[config.Id] = new Activation(() => CurrentHazardRespawn = hazardRespawn);
                    break;
                case EntityConfig.PlayerStart:
                    // It responds to no action.
                    break;
                default:
                    throw new UnreachableException($"A {config.Kind} isn't a control entity.");
            }
        }
        return triggers;
    }

    /// <summary>
    /// Throws if <paramref name="dialogue"/> is missing for a dialogue in <paramref name="world"/>, or doesn't contain
    /// the dialogue's file and title.
    /// </summary>
    private static void ValidateDialogues(World world, IDialoguePresenter? dialogue)
    {
        foreach (EntityConfig.Dialogue config in world.Controls.OfType<EntityConfig.Dialogue>())
        {
            if (dialogue is null)
            {
                throw new ArgumentException(
                    $"The world {world.Name} has a dialogue, {config.Id}, and nothing to present it.",
                    nameof(dialogue));
            }
            if (!dialogue.Contains(config.File, config.Title))
            {
                throw new ArgumentException(
                    $"The dialogue {config.Id} in the world {world.Name} presents the title {config.Title} of the "
                        + $"dialogue file {config.File}, which doesn't exist or doesn't hold it.",
                    nameof(world));
            }
        }
    }

    /// <summary>
    /// Throws if <paramref name="scripts"/> is missing for a script in <paramref name="world"/>, or doesn't contain the
    /// script's class for the types of its entities.
    /// </summary>
    private static void ValidateScripts(World world, IScriptLibrary? scripts)
    {
        foreach (EntityConfig.Script config in world.Controls.OfType<EntityConfig.Script>())
        {
            if (scripts is null)
            {
                throw new ArgumentException(
                    $"The world {world.Name} has a script, {config.Id}, and no script library to run it from.",
                    nameof(scripts));
            }
            Type[] entityTypes = [.. config.Entities.Select(id => EntityClassOf(world.ConfigsById[id].Kind))];
            if (!scripts.Contains(config.ClassName, entityTypes))
            {
                throw new ArgumentException(
                    $"The script {config.Id} in the world {world.Name} runs {config.ClassName}, which isn't a script "
                        + $"that takes ({string.Join(", ", entityTypes.Select(type => type.Name))}).",
                    nameof(world));
            }
        }
    }

    /// <summary>
    /// Returns the <see cref="Entity"/> class that a body of <paramref name="kind"/> is built as. Keep it in step with
    /// the Create methods, such as <see cref="CreateRobot"/>, since the constructor asserts that they agree.
    /// </summary>
    private static Type EntityClassOf(EntityKind kind) => kind switch
    {
        EntityKind.Robot => typeof(RobotEntity),
        EntityKind.Platform => typeof(StrainingEntity),
        EntityKind.VerticalDoor => typeof(StrainingEntity),
        EntityKind.Block => typeof(Entity),
        EntityKind.Lampfly => typeof(SwitchEntity),
        EntityKind.BackgroundProp => typeof(SwitchEntity),
        _ => throw new ArgumentException($"A {kind} has no body.", nameof(kind)),
    };

    /// <summary>
    /// Returns the position that places <paramref name="entity"/> in <paramref name="box"/>. The entity's anchor sets
    /// where it sits in the box's spare space, and its tuning sets its Z.
    /// </summary>
    private static Vector3 StartPosition(Entity entity, EntityConfig box) =>
        (box.MapCenter + ((Vector2)box.MapSize - 2 * entity.HalfSize) * entity.Tuning.Anchor)
        .ToVector3(entity.Tuning.StartZ);

    /// <summary>Creates a robot with a <see cref="RobotController"/>.</summary>
    private static RobotEntity CreateRobot(EntityConfig.Robot config, Node3D? visual)
    {
        var robot = new RobotEntity(config.Id, BodyTuning.Robot, visual);
        robot.Controller = new RobotController(robot);
        return robot;
    }

    /// <summary>Creates a platform that moves between the two ends of its range.</summary>
    private static StrainingEntity CreatePlatform(EntityConfig.Platform config, Node3D? visual)
    {
        var platform = new StrainingEntity(config.Id, BodyTuning.Platform(config.MapSize), visual);
        // The range ends are cells, so the platform moves between the centres of those cells.
        var cellMiddle = new Vector2(0.5f, 0.5f);
        platform.Controller = new PlatformController(platform, config.RangeA + cellMiddle, config.RangeB + cellMiddle);
        return platform;
    }

    /// <summary>Creates a block, which is a body with no controller.</summary>
    private static Entity CreateBlock(EntityConfig.Block config, Node3D? visual)
    {
        return new Entity(config.Id, BodyTuning.Block, visual);
    }

    /// <summary>Creates a vertical door, which its controller moves between its stops.</summary>
    private static StrainingEntity CreateVerticalDoor(EntityConfig.VerticalDoor config, Node3D? visual)
    {
        // Frozen, so that physics leaves the door to its controller. The door can travel the distance between its
        // stops, less its own height.
        var door = new StrainingEntity(config.Id, BodyTuning.VerticalDoor(config.MapSize), visual) { Freeze = true };
        door.Controller = new VerticalDoorController(
            door,
            startsClosed: config.StartsClosed(),
            travel: Math.Abs(config.OpenStop.Y - config.CloseStop.Y) - config.MapSize.Y,
            proximityTurnsOn: config.ProximityTurnsOn);
        return door;
    }

    /// <summary>Creates a lampfly, which its controller flies once it is on.</summary>
    private static SwitchEntity CreateLampfly(EntityConfig.Lampfly config, Node3D? visual)
    {
        var lampfly = new SwitchEntity(config.Id, BodyTuning.Lampfly, visual);
        lampfly.Controller = new LampflyController(lampfly);
        return lampfly;
    }

    /// <summary>Creates a background prop, which stays where it is. Its controller turns it on and off.</summary>
    private static SwitchEntity CreateBackgroundProp(EntityConfig.BackgroundProp config, Node3D? visual)
    {
        var prop = new SwitchEntity(config.Id, BodyTuning.BackgroundProp(config.MapSize), visual) { Freeze = true };
        prop.Controller = new ProximitySwitchController(prop, config.ProximityTurnsOn);
        return prop;
    }

    /// <summary>
    /// Returns the cells of the open and close stops of each vertical door in <paramref name="world"/>.
    /// </summary>
    private static IEnumerable<Vector2I> DoorStopCells(World world) =>
        world.Bodies.OfType<EntityConfig.VerticalDoor>().SelectMany(door => new[] { door.OpenStop, door.CloseStop });

    /// <summary>
    /// Returns the triangles of a mesh made of the exposed faces of the solid tiles of <paramref name="world"/>. A face
    /// is exposed where a solid tile borders an empty tile of the same strip, or the world's edge, or where it is in
    /// front of or behind an empty tile of the other strip. Each straight run of exposed faces that point the same way
    /// becomes one rectangle, so a flat wall, floor or ceiling has no seams along a strip.
    /// </summary>
    private static Vector3[] TileSurface(World world)
    {
        var triangles = new List<Vector3>();

        AddSides(Strip.Foreground, Constants.StripBoundaryZ, FrontZ);
        AddSides(Strip.Background, BackZ, Constants.StripBoundaryZ);

        // The faces between the strips. They prevent a body from crossing into a tile.
        for (int y = 0; y < world.Size.Y; y++)
        {
            foreach (var (start, end, side) in Runs(
                world.Size.X, x => Side(IsSolid(Strip.Background, x, y), IsSolid(Strip.Foreground, x, y))))
            {
                const float z = Constants.StripBoundaryZ;
                AddRectangle(new(start, y, z), new(end, y, z), new(end, y + 1, z), new(start, y + 1, z), new(0, 0, side));
            }
        }
        return [.. triangles];

        // Adds the faces of a strip's tiles that face along X and Y. They extend along Z from back to front.
        void AddSides(Strip strip, float back, float front)
        {
            // The faces on the lines between rows, where line y is between rows y - 1 and y.
            for (int y = 0; y <= world.Size.Y; y++)
            {
                foreach (var (start, end, side) in Runs(
                    world.Size.X, x => Side(IsSolid(strip, x, y - 1), IsSolid(strip, x, y))))
                {
                    AddRectangle(
                        new(start, y, back), new(start, y, front), new(end, y, front), new(end, y, back), new(0, side, 0));
                }
            }
            // The faces on the lines between columns, where line x is between columns x - 1 and x.
            for (int x = 0; x <= world.Size.X; x++)
            {
                foreach (var (start, end, side) in Runs(
                    world.Size.Y, y => Side(IsSolid(strip, x - 1, y), IsSolid(strip, x, y))))
                {
                    AddRectangle(
                        new(x, start, back), new(x, start, front), new(x, end, front), new(x, end, back), new(side, 0, 0));
                }
            }
        }

        // Tiles outside the world are empty.
        bool IsSolid(Strip strip, int x, int y) => world.GetTileIndex(strip, x, y) != TileIndex.Empty;

        // Returns which way the face between two neighbouring tiles points, along the axis from before to after: 1 if
        // only before is solid, -1 if only after is solid, and 0 if there is no face.
        static int Side(bool before, bool after) => (before, after) switch
        {
            (true, false) => 1,
            (false, true) => -1,
            _ => 0,
        };

        // Adds the rectangle with corners a, b, c and d, in order around it, facing along normal.
        void AddRectangle(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            AddTriangle(a, b, c, normal);
            AddTriangle(a, c, d, normal);
        }

        // The engine collides with a triangle only from the side where its vertices run clockwise, so the triangle is
        // wound to be solid from outside the tiles. A body inside the tiles isn't pushed out through the face.
        void AddTriangle(Vector3 p, Vector3 q, Vector3 r, Vector3 normal)
        {
            bool counterClockwise = (q - p).Cross(r - p).Dot(normal) > 0;
            triangles.AddRange(counterClockwise ? [p, r, q] : [p, q, r]);
        }
    }

    /// <summary>
    /// Returns the runs of equal, nonzero values of <paramref name="sideAt"/> over the indices from 0 to
    /// <paramref name="length"/>. Each run is its first index, the index after its last, and its value.
    /// </summary>
    private static IEnumerable<(int Start, int End, int Side)> Runs(int length, Func<int, int> sideAt)
    {
        int i = 0;
        while (i < length)
        {
            int side = sideAt(i);
            int start = i;
            while (i < length && sideAt(i) == side)
            {
                i++;
            }
            if (side != 0)
            {
                yield return (start, i, side);
            }
        }
    }

    /// <summary>The data that the node was built from.</summary>
    public World World { get; }

    /// <summary>
    /// The game's state. The world's switches and doors read and write it, and the player's controller reads the
    /// player's abilities from it.
    /// </summary>
    public IGameState GameState { get; }

    /// <summary>
    /// The markers that show each body's and control's box on the map. Hidden by default. Set
    /// <see cref="Node3D.Visible"/> to show them.
    /// </summary>
    public Node3D MapMarkers { get; } = new() { Name = "MapMarkers", Visible = false };

    /// <summary>The player's entity.</summary>
    public PlayerEntity Player { get; }

    /// <summary>
    /// The light that follows the player along X and Y. Its Z is fixed, in front of the foreground's tiles. While the
    /// player is in the background strip, those tiles can be between the light and the player, so exclude them from the
    /// light's shadows then.
    /// </summary>
    public OmniLight3D PlayerLight { get; }

    /// <summary>The Z of <see cref="PlayerLight"/>, in the world's coordinates.</summary>
    private const float PlayerLightZ = 2;

    /// <summary>
    /// The entity for the player's block. It starts hidden and disabled. <see cref="Remove"/> throws for it.
    /// </summary>
    public Entity PlayerBlock { get; }

    /// <summary>The player's controller. Set its UserInputSource property to supply the player's input.</summary>
    public PlayerController PlayerController { get; } = null!;

    /// <summary>
    /// The entities in the world by id, in the order they step: the player, then the world's bodies in the order they
    /// are built, then the player's block. A removed entity stays until the end of the tick, but is no longer
    /// <see cref="Entity.IsLive()"/>.
    /// </summary>
    public IReadOnlyDictionary<string, Entity> Entities => _entities;

    /// <summary>
    /// Returns the entities built from configs of <paramref name="kind"/>. The player and its block aren't included.
    /// </summary>
    public IEnumerable<Entity> EntitiesOf(EntityKind kind) =>
        _entities.Values.Where(entity => _configs.TryGetValue(entity.Id, out EntityConfig? config) && config.Kind == kind);

    /// <inheritdoc/>
    public void Remove(Entity entity)
    {
        if (entity == Player || entity == PlayerBlock)
        {
            throw new ArgumentException("The player and the player's block can't be removed.", nameof(entity));
        }
        if (!_entities.ContainsKey(entity.Id))
        {
            throw new ArgumentException("The entity isn't in this world.", nameof(entity));
        }
        if (!entity.IsRemoved)
        {
            entity.IsRemoved = true;
            _removed.Add(entity);
        }
    }

    /// <summary>Takes the removed entities out of the world and frees them. Runs at the end of each step.</summary>
    private void FlushRemovals()
    {
        // Ending scopes can remove more entities, so repeat until none are left.
        while (_removed.Count > 0)
        {
            // End the scopes first, so that tasks tied to a removed entity end before the entity is freed.
            _scheduler.EndScopes();
            List<Entity> removed = [.. _removed];
            _removed.Clear();
            foreach (Entity entity in removed)
            {
                _entities.Remove(entity.Id);
                _configs.Remove(entity.Id);
                // Removed from the tree now, not only queued to be freed, because a queued entity would still collide
                // in the engine's next step.
                RemoveChild(entity);
                entity.QueueFree();
                // Each other entity drops its references to the removed one, so none keeps a reference to a freed
                // entity.
                foreach (Entity other in _entities.Values)
                {
                    other.EntityRemoved(entity);
                }
            }
        }
    }

    /// <summary>
    /// The save point that was last activated, or the one the player started at. It is null until the player starts at
    /// a save point or activates one.
    /// </summary>
    public EntityConfig.SavePoint? CurrentSavePoint { get; private set; }

    /// <summary>
    /// Raised with the save point each time a save point is activated, even if it is already the current one, so that
    /// the game can save each time. Building the world sets <see cref="CurrentSavePoint"/> without raising this. A
    /// player that starts within a save point's reach activates it in the world's first tick of triggers, though.
    /// </summary>
    public event Action<EntityConfig.SavePoint>? SavePointActivated;

    /// <summary>
    /// Raised once when the player's health reaches 0. The world continues to run, with the player frozen in place at 0
    /// health and unharmed by more damage, until the game replaces the world.
    /// </summary>
    public event Action? PlayerDied;

    /// <summary>
    /// Raised each time a hit, such as from spikes, reduces the player's health, including a hit that brings it to 0,
    /// before <see cref="PlayerDied"/>. A hit on an invulnerable player doesn't reduce its health, so it doesn't raise
    /// this. Continuous damage, such as a laser's, doesn't raise this either. The game reads
    /// <see cref="Health.ContinuousDamageTime"/> of the player's health instead.
    /// </summary>
    public event Action? PlayerDamaged;

    /// <summary>
    /// Raised each time a hazard moves the player to <see cref="CurrentHazardRespawn"/>, on the tick of the hazard,
    /// before the move, which happens after the entities step. Raised after <see cref="PlayerDamaged"/> when the hazard
    /// also damages the player.
    /// </summary>
    public event Action? PlayerHazardRespawned;

    /// <summary>
    /// Where a hazard moves the player back to: the hazard respawn that was last activated, or else where the player
    /// started, which is a save point or the world's player start. The world contains it and nothing saves it, because
    /// a load, a death and a restart all build the world again.
    /// </summary>
    public EntityConfig CurrentHazardRespawn { get; private set; }

    /// <summary>
    /// The runners of the world's triggers, by id. Use a runner to check whether its trigger is on, or to fire it.
    /// </summary>
    public IReadOnlyDictionary<string, TriggerRunner> Triggers { get; }

    /// <summary>
    /// Raised with the trigger's config when the world fires the trigger, by touch, by interact, or at the world's
    /// start.
    /// </summary>
    public event Action<EntityConfig.Trigger>? TriggerFired;

    /// <summary>
    /// The trigger that the player can interact with now, or null. It is chosen only while controllers are enabled, and
    /// not on the first tick. It is null when the game isn't in <see cref="GameMode.Playing"/> or the player isn't on
    /// the ground.
    /// </summary>
    /// <remarks>
    /// A trigger qualifies when it is fired by interacting, is on, and contains the player. When several qualify, one
    /// that moves with an entity comes first, and among those, the one whose entity's box is nearest the player's box
    /// wins. Otherwise, the first in the order of the world's controls wins. Only this trigger is fired by
    /// interacting.
    /// </remarks>
    public EntityConfig.Trigger? InteractTrigger => _interactTrigger?.Config;

    /// <summary>The interact trigger from the last trigger check, or null.</summary>
    private TriggerArea? _interactTrigger;

    /// <summary>
    /// The top middle of the area of <see cref="InteractTrigger"/>, in global coordinates (the world's coordinates when
    /// the world isn't transformed), where a prompt for it can be placed. A trigger that moves with an entity has the
    /// entity's Z, and any other is in the foreground strip. Null when there is no live interact trigger.
    /// </summary>
    public Vector3? InteractTriggerTop =>
        _interactTrigger is { IsLive: true } trigger
            ? (trigger.Area.GlobalPosition + new Vector3(0, trigger.Config.MapSize.Y / 2f, 0)) with
            {
                Z = trigger.MovesWith?.GlobalPosition.Z ?? Constants.ForegroundZ,
            }
            : null;

    /// <summary>The scripts that are running, in the order they started.</summary>
    public IReadOnlyList<IScript> RunningScripts => _runningScripts.All;

    /// <inheritdoc/>
    public IDisposable RequestCutscene(CutsceneOptions? request = null)
    {
        return new CutsceneRequest(this, request ?? new CutsceneOptions());
    }

    /// <summary>
    /// The options of the open requests, joined so that the result asks for whatever any request asks for. Null when no
    /// request is open. The game plays a cutscene while this isn't null, and shows it as the options say.
    /// </summary>
    public CutsceneOptions? CutsceneOptions =>
        _cutsceneHolds.Count == 0 ? null : CutsceneOptions.JoinAll(_cutsceneHolds.Select(hold => hold.Options));

    /// <summary>A cutscene request. It counts until it is disposed.</summary>
    private sealed class CutsceneRequest : IDisposable
    {
        private readonly WorldNode _world;

        /// <summary>Opens a request on <paramref name="world"/> for <paramref name="options"/>.</summary>
        public CutsceneRequest(WorldNode world, CutsceneOptions options)
        {
            _world = world;
            Options = options;
            _world._cutsceneHolds.Add(this);
        }

        /// <summary>The options that this request asks of the game.</summary>
        public CutsceneOptions Options { get; }

        /// <summary>Closes the request.</summary>
        public void Dispose() => _world._cutsceneHolds.Remove(this);
    }

    /// <summary>
    /// Supplies the game's current mode. The world uses it to decide whether the player can interact, and to tell
    /// controllers when the mode changes. Null means the mode is <see cref="GameMode.Playing"/>.
    /// </summary>
    public Func<GameMode>? GameModeSource { get; set; }

    /// <inheritdoc/>
    public GameMode GameMode => GameModeSource?.Invoke() ?? GameMode.Playing;

    /// <summary>
    /// The world's tick, which tasks wait on, such as scripts, dialogue, actions and routes. Waits on it count game
    /// time. Tasks that wait on it are cancelled by <see cref="StopAndQueueFree"/>.
    /// </summary>
    /// <remarks>
    /// A waiting task resumes in each played tick, after every entity has stepped and the actions they deferred have
    /// run, and before the engine's step. Ticks run only while <see cref="ControllersEnabled"/> is true, and not on the
    /// first physics tick.
    /// </remarks>
    public ITick Tick => _scheduler.Tick;

    /// <summary>
    /// Whether the world has started: its first trigger check has run, which fires its
    /// <see cref="TriggerFiredBy.WorldStart"/> triggers, so the scripts that the world's start sets off have begun.
    /// </summary>
    public bool Started => _started;

    /// <summary>
    /// Stops the world's tasks, and frees the node at the end of the frame. Whatever replaces a world calls this
    /// instead of freeing the world, so that what runs in it can clean up. It throws when called from code that runs
    /// inside the world's tasks, since they can't stop while they run.
    /// </summary>
    /// <remarks>
    /// Stopping unwinds whatever waits on <see cref="Tick"/>, such as scripts and dialogues, through their using and
    /// finally blocks, while the world is still whole and in the tree. A cleanup that fails is reported, as any
    /// unhandled failure in the world is. The world stops processing at once, so it doesn't step again before it is
    /// freed.
    /// </remarks>
    public void StopAndQueueFree()
    {
        // The node is freed even if stopping the tasks throws.
        try
        {
            _scheduler.Stop();
        }
        finally
        {
            ProcessMode = ProcessModeEnum.Disabled;
            QueueFree();
        }
    }

    /// <summary>
    /// Whether the controllers run. Triggers are fired and tasks run only while this is true. Turn it off to freeze the
    /// world's logic still while its bodies keep their physics. Defaults to true.
    /// </summary>
    public bool ControllersEnabled { get; set; } = true;

    /// <summary>
    /// Whether an entity asks for the game to pause. The game mode uses this to slow the game, and then pause it.
    /// Whatever pauses the game for this must call <see cref="StepPaused"/> on each physics tick until this is false.
    /// </summary>
    public bool PauseRequested => _entities.Values.Any(entity => entity.RequestsPause);

    /// <summary>
    /// Runs the entities' paused steps. Whatever pauses the game calls this once per physics tick, in place of the
    /// world's physics tick, while <see cref="PauseRequested"/> is true. Controllers get real time, not game time.
    /// Nothing moves, and no game time passes, for what waits on <see cref="Tick"/>.
    /// </summary>
    public void StepPaused()
    {
        _defer.DrainAfterPhysicsStepActions();
        UpdateFromFeatures();

        if (!ControllersEnabled)
        {
            return;
        }

        _defer.Clear();
        try
        {
            NotifyGameModeChanged();
            foreach (Entity entity in _entities.Values)
            {
                if (entity.IsLive())
                {
                    entity.StepPaused(RealDt, _defer);
                }
            }
        }
        catch
        {
            // If a step throws, the scene can't be counted on to be in the state that the deferred actions expect, so
            // they are discarded and not run.
            _defer.Clear();
            throw;
        }
        _defer.DrainAfterEntityStepsActions();
        FlushRemovals();
    }

    /// <summary>
    /// Runs the world's physics tick. The entities step, then, while controllers are enabled, triggers are fired and
    /// tasks run.
    /// </summary>
    /// <param name="delta">The physics tick's length in seconds.</param>
    public override void _PhysicsProcess(double delta)
    {
        // Actions that the last tick queued run first, so this tick starts from the state they leave.
        _defer.DrainAfterPhysicsStepActions();
        UpdateFromFeatures();

        _defer.Clear();
        try
        {
            if (ControllersEnabled)
            {
                NotifyGameModeChanged();
            }
            // Hazards are applied before the entities step, so that the player's controller acts on the outcome this
            // tick. Like triggers, they start on the second tick, the first with contacts.
            if (ControllersEnabled && _stepped)
            {
                ApplyHazards((float)delta);
            }
            foreach (Entity entity in _entities.Values)
            {
                if (entity.IsLive() && entity.CanProcess())
                {
                    entity.Step((float)delta, RealDt, _defer, ControllersEnabled);
                }
            }
        }
        catch
        {
            // If a step throws, the scene can't be counted on to be in the state that the deferred actions expect, so
            // they are discarded and not run.
            _defer.Clear();
            throw;
        }
        // Actions from the entity steps run before triggers are fired, so that triggers see their results.
        _defer.DrainAfterEntityStepsActions();
        // Do this after the actions, since they can move the player to the other strip.
        PlayerLight.Position = PlayerLight.Position with { Z = PlayerLightZ - Player.Position.Z };

        // Triggers and tasks start on the second tick, not the first. The engine steps the world after a tick, so the
        // first tick would see no contacts or overlaps. A world built during a physics tick may already have been
        // stepped, and one built before the first tick hasn't, so skipping the first tick makes both start alike.
        if (ControllersEnabled && _stepped)
        {
            FireTriggers();
            _scheduler.Run((float)delta);
        }
        _stepped = true;
        FlushRemovals();
    }

    /// <summary>Tells each controller when the game mode has changed since the last step.</summary>
    private void NotifyGameModeChanged()
    {
        GameMode mode = GameMode;
        if (_steppedGameMode is GameMode from && from != mode)
        {
            foreach (Entity entity in _entities.Values)
            {
                entity.Controller?.GameModeChanged(from, mode);
            }
        }
        _steppedGameMode = mode;
    }

    /// <summary>
    /// Subscribes to feature changes. The world listens only while it is in the tree, so that the static
    /// <see cref="Features.Changed"/> event doesn't keep the world alive.
    /// </summary>
    public override void _EnterTree()
    {
        // Features may have changed while the world was out of the tree, so apply them on the next step.
        _featuresChanged = true;
        Features.Changed += OnFeaturesChanged;
    }

    /// <summary>
    /// Readies the controllers, which restore their entities from the game state, then records each entity's
    /// <see cref="Entity.InitialTransform"/>. An entity added later must be readied as soon as it is in the tree.
    /// </summary>
    /// <remarks>
    /// Controllers are readied here, not in the constructor, because an entity can't collide until it is in the
    /// engine's space. They are readied here, not in the first tick, because a frame can come before that tick, and its
    /// animation trees must see the restored state.
    /// </remarks>
    public override void _Ready()
    {
        // The lowest is readied first, so that an entity that drops lands on what is below it in its final place. The
        // sort is stable, so that entities at the same height are readied in the same order each time.
        foreach (Entity entity in _entities.Values.OrderBy(entity => entity.Position.Y))
        {
            entity.Controller?.Ready(this);
            // Godot would otherwise pass the new transform to the physics engine only later in the frame, and the
            // entities readied next would collide with this one where it was.
            entity.ForceUpdateTransform();
        }
        // Done after every controller is ready, since readying one entity can move another.
        foreach (Entity entity in _entities.Values)
        {
            // The entity starts where it is, so its visual mustn't glide there.
            entity.ResetPhysicsInterpolation();
            entity.InitialTransform = entity.GlobalTransform;
            // A frame can come before the animation trees next advance, and pausing the game then would leave it on the
            // screen.
            entity.PoseVisual();
        }
    }

    /// <summary>Unsubscribes from feature changes. Godot takes a node out of the tree before freeing it.</summary>
    public override void _ExitTree() => Features.Changed -= OnFeaturesChanged;

    /// <summary>Marks the features as changed, so that the next step applies them.</summary>
    private void OnFeaturesChanged() => _featuresChanged = true;

    /// <summary>
    /// Applies the features to the tiles and entities, if they changed since the last step. It runs before any entity
    /// steps, so that a change takes effect at the next tick and every controller sees it.
    /// </summary>
    private void UpdateFromFeatures()
    {
        if (!_featuresChanged)
        {
            return;
        }
        _featuresChanged = false;

        PhysicsMaterial tiles = _tiles.PhysicsMaterialOverride;
        // The friction is compared before it is set, because Godot reloads the body's material on every change, even to
        // the same value.
        if (tiles.Friction != Features.Current.TileDefaultFriction)
        {
            tiles.Friction = Features.Current.TileDefaultFriction;
        }

        foreach (Entity entity in _entities.Values)
        {
            entity.UpdateFromFeatures();
        }
    }

    /// <summary>
    /// Fires the triggers that the player or the world caused this tick: touch triggers that the player has just
    /// reached, the interact trigger when the player interacts, and <see cref="TriggerFiredBy.WorldStart"/> triggers
    /// on the first check. A trigger that is off stays unset.
    /// </summary>
    /// <remarks>
    /// An interact trigger is fired only while the game is in <see cref="GameMode.Playing"/> and the player stands on
    /// the ground, because in a cutscene the player acts on no input of its own. A trigger has contained nothing before
    /// it is first checked, so a player that starts inside a touch trigger fires it. An area finds what overlaps it
    /// only at the end of each engine step, with no continuous detection, so a body that crosses a trigger within one
    /// step is missed. A trigger and the body together must be at least as wide as the distance the body moves in a
    /// tick.
    /// </remarks>
    private void FireTriggers()
    {
        bool canInteract = GameMode is GameMode.Playing && Player.OnGround;
        bool interacts = canInteract && PlayerController.InteractJustPressed;

        foreach (TriggerArea trigger in _triggerAreas)
        {
            trigger.ContainsPlayer = trigger.IsLive && trigger.Area.OverlapsBody(Player);
        }
        _interactTrigger = canInteract ? ChooseInteractTrigger() : null;

        // ContainedPlayer is the value from the last check, so a touch fires a trigger once, when the player arrives.
        foreach (TriggerArea trigger in _triggerAreas)
        {
            bool fired = trigger.Config.FiredBy switch
            {
                TriggerFiredBy.Touch => trigger.ContainsPlayer && !trigger.ContainedPlayer,
                TriggerFiredBy.Interact => interacts && trigger == _interactTrigger,
                TriggerFiredBy.WorldStart => !_started,
            };
            if (fired && trigger.Runner.IsOn)
            {
                trigger.Runner.Fire(_scheduler.Tick);
                TriggerFired?.Invoke(trigger.Config);
            }
            trigger.ContainedPlayer = trigger.ContainsPlayer;
        }
        _started = true;
    }

    /// <summary>
    /// Chooses the trigger that an interact fires, from the interact triggers that are on and contain the player.
    /// Triggers that move with an entity come first, nearest first, by the gap between the player's box and the
    /// entity's box. The others follow, in the order of the world's controls. Returns null if none qualifies.
    /// </summary>
    private TriggerArea? ChooseInteractTrigger() =>
        _triggerAreas
            .Where(trigger =>
                trigger.Config.FiredBy is TriggerFiredBy.Interact && trigger.Runner.IsOn && trigger.ContainsPlayer)
            .OrderBy(trigger => trigger.MovesWith is null)
            .ThenBy(trigger => trigger.MovesWith is Entity entity ? GapToPlayer(entity) : 0)
            .FirstOrDefault();

    /// <summary>
    /// The gap between the player's box and the box of <paramref name="entity"/>, or zero where they overlap.
    /// </summary>
    private float GapToPlayer(Entity entity) =>
        Boxes.Distance(Player.Position.ToVector2(), entity.Position.ToVector2(), Player.HalfSize + entity.HalfSize);

    /// <summary>A trigger's config, area, and runner, and the player contact that the world tracks for it.</summary>
    private sealed class TriggerArea(EntityConfig.Trigger config, Area3D area, TriggerRunner runner, Entity? movesWith)
    {
        /// <summary>The trigger's config.</summary>
        public EntityConfig.Trigger Config { get; } = config;

        /// <summary>The area that detects the player.</summary>
        public Area3D Area { get; } = area;

        /// <summary>The runner that fires the trigger.</summary>
        public TriggerRunner Runner { get; } = runner;

        /// <summary>The body that the area moves with, or null if the area doesn't move with an entity.</summary>
        public Entity? MovesWith { get; } = movesWith;

        /// <summary>
        /// Whether the area can fire its trigger. It can't while the body it moves with is not live.
        /// </summary>
        public bool IsLive => MovesWith?.IsLive() ?? true;

        /// <summary>
        /// Whether the player overlaps the area, as of the engine's last step. False while the area isn't live.
        /// </summary>
        public bool ContainsPlayer { get; set; }

        /// <summary>
        /// The value of <see cref="ContainsPlayer"/> at the last trigger check, which isn't necessarily the previous
        /// tick.
        /// </summary>
        public bool ContainedPlayer { get; set; }
    }

    /// <summary>
    /// How far, in tiles, the bottom of a body's box may be from the top of a row of tiles for the body to count as
    /// standing on them. It covers how far the engine lets a resting body sink in or float above.
    /// </summary>
    private const float StandingTolerance = 0.05f;

    /// <summary>
    /// Applies the hazards to the player for a step of <paramref name="gameDt"/>. A dead player is left alone.
    /// <list type="bullet">
    /// <item>
    /// Each robot's laser that is firing and hits the player damages it continuously, through
    /// <see cref="Health.DamageContinuously"/>, with the robot as the source, so that two beams do twice the damage of
    /// one. The robot's laser is from its last step.
    /// </item>
    /// <item>
    /// Spikes that the player stands on damage it by <see cref="Features.SpikeDamage"/>, and raise
    /// <see cref="PlayerDamaged"/> if that reduced its health. Unless its health reaches 0, they then raise
    /// <see cref="PlayerHazardRespawned"/> and move it to <see cref="CurrentHazardRespawn"/>, after the entities have
    /// stepped, where it is frozen and invulnerable for a time. An invulnerable player is moved too, so that it can't
    /// cross spikes, but takes no damage.
    /// </item>
    /// </list>
    /// If the player's health reaches 0, freezes it in place and raises <see cref="PlayerDied"/>.
    /// </summary>
    private void ApplyHazards(float gameDt)
    {
        Health health = PlayerController.Health;
        if (health.Value == 0)
        {
            return;
        }
        foreach (RobotEntity robot in RobotsFiringOn(Player))
        {
            health.DamageContinuously(robot, gameDt);
            if (health.Value == 0)
            {
                Die();
                return;
            }
        }
        if (!Player.OnGround || !StandsOnSpikes(Player))
        {
            return;
        }
        if (health.Damage(Features.Current.SpikeDamage))
        {
            PlayerDamaged?.Invoke();
        }
        if (health.Value == 0)
        {
            Die();
            return;
        }

        PlayerController.Respawned(_defer);
        PlayerHazardRespawned?.Invoke();
        Vector3 destination = StartPosition(Player, CurrentHazardRespawn);
        _defer.RunAfterEntitySteps(() =>
        {
            Player.MoveTo(destination);
            Player.LinearVelocity = Vector3.Zero;
            Player.AngularVelocity = Vector3.Zero;
        });
    }

    /// <summary>Freezes the dead player in place and raises <see cref="PlayerDied"/>.</summary>
    private void Die()
    {
        // The game shows where the player died until it replaces the world.
        PlayerController.Freeze(float.PositiveInfinity, 0);
        PlayerDied?.Invoke();
    }

    /// <summary>
    /// Returns the live robots whose lasers are firing and whose beams hit <paramref name="entity"/>.
    /// </summary>
    private IEnumerable<RobotEntity> RobotsFiringOn(Entity entity) =>
        _entities.Values.OfType<RobotEntity>()
            .Where(robot => robot.IsLive() && robot.Laser.Stage == LaserStage.Firing && robot.Laser.Hit == entity);

    /// <summary>
    /// Returns whether <paramref name="entity"/> stands on spikes: whether a spike tile is directly under its box. An
    /// entity that also stands on a body, or on a solid tile that isn't spikes, may overlap spike tiles by up to
    /// <see cref="Features.SpikeLeniency"/>, so that it can stand at the edge of spikes, on a block beside them, or
    /// beside a block that doesn't quite cover them. An entity that stands on nothing else gets no leniency, so that it
    /// can't balance on the corner of a spike tile.
    /// </summary>
    private bool StandsOnSpikes(Entity entity)
    {
        IEnumerable<TileIndex> under = TilesUnder(entity, 0).ToList();
        if (!under.Contains(TileIndex.Spikes))
        {
            return false;
        }
        bool onOther = entity.Support is not null
            || under.Any(tile => tile is not (TileIndex.Empty or TileIndex.Spikes));
        return !onOther || TilesUnder(entity, Features.Current.SpikeLeniency).Contains(TileIndex.Spikes);
    }

    /// <summary>
    /// Returns the tiles directly under <paramref name="entity"/>'s box, in the entity's strip, one for each column
    /// that the box spans, when the bottom of the box is level with the tops of a row of tiles, within
    /// <see cref="StandingTolerance"/>. Otherwise returns none. A box that only touches a column at its edge doesn't
    /// span it, nor does a box that overlaps it by at most <paramref name="leniency"/>.
    /// </summary>
    private IEnumerable<TileIndex> TilesUnder(Entity entity, float leniency)
    {
        float bottom = entity.Position.Y - entity.HalfSize.Y;
        int top = (int)MathF.Round(bottom);
        if (MathF.Abs(bottom - top) > StandingTolerance)
        {
            return [];
        }
        float inset = Entity.ContactTolerance + leniency;
        int first = (int)MathF.Floor(entity.Position.X - entity.HalfSize.X + inset);
        int last = (int)MathF.Floor(entity.Position.X + entity.HalfSize.X - inset);
        // A large leniency can inset the box past its own middle, so that it spans no column.
        return Enumerable.Range(first, Math.Max(0, last - first + 1))
            .Select(x => World.GetTileIndex(entity.Strip, x, top - 1));
    }

    /// <summary>
    /// The action target of a save point or a hazard respawn. It responds only to <see cref="IActionTarget.Activate"/>,
    /// which calls <paramref name="activate"/> and finishes at once.
    /// </summary>
    private sealed class Activation(Action activate) : IActionTarget
    {
        public TickTask Activate(ITick tick)
        {
            activate();
            return TickTask.Finished;
        }
    }

    /// <summary>The length of a physics tick in real seconds. The game's time scale doesn't change it.</summary>
    private static float RealDt => 1f / Engine.PhysicsTicksPerSecond;

    /// <summary>Actions to run later, in the order they were added.</summary>
    private sealed class ActionQueue
    {
        /// <summary>The queued actions.</summary>
        private readonly List<Action> _actions = [];

        /// <summary>Discards the queued actions without running them.</summary>
        public void Clear() => _actions.Clear();

        /// <summary>Queues <paramref name="action"/> to run on the next <see cref="Drain"/>.</summary>
        public void Add(Action action) => _actions.Add(action);

        /// <summary>
        /// Runs the queued actions in order, then empties the queue. An action that throws ends the drain, and the
        /// actions after it are dropped. An action must not queue another action on the same queue while the queue is
        /// being drained, because <see cref="Add"/> would throw during the loop.
        /// </summary>
        public void Drain()
        {
            try
            {
                foreach (Action action in _actions)
                {
                    action();
                }
            }
            finally
            {
                _actions.Clear();
            }
        }
    }

    /// <summary>
    /// The <see cref="IDefer"/> that entities get during a step. It queues actions for the world to run after the
    /// entity steps or after the physics step.
    /// </summary>
    private sealed class Defer : IDefer
    {
        /// <summary>The actions to run after the entity steps.</summary>
        private readonly ActionQueue _afterEntityStepsActions = new();

        /// <summary>The actions to run after the physics step.</summary>
        private readonly ActionQueue _afterPhysicsStepActions = new();

        /// <summary>Discards the actions queued for either point.</summary>
        public void Clear()
        {
            _afterEntityStepsActions.Clear();
            _afterPhysicsStepActions.Clear();
        }

        /// <summary>Queues <paramref name="action"/> to run after the entity steps of this tick.</summary>
        public void RunAfterEntitySteps(Action action) => _afterEntityStepsActions.Add(action);

        /// <summary>
        /// Queues <paramref name="action"/> to run after the physics step, at the start of the next tick.
        /// </summary>
        public void RunAfterPhysicsStep(Action action) => _afterPhysicsStepActions.Add(action);

        /// <summary>Runs the actions queued after the entity steps.</summary>
        public void DrainAfterEntityStepsActions() => _afterEntityStepsActions.Drain();

        /// <summary>Runs the actions queued after the physics step.</summary>
        public void DrainAfterPhysicsStepActions() => _afterPhysicsStepActions.Drain();
    }
}
