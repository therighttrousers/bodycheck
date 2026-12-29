using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

/// <summary>
/// Creates the entities of a world: the player, the player's block, and an entity for each <see cref="BodyConfig"/>.
/// </summary>
/// <param name="assets">Supplies the entities' visuals.</param>
public sealed class EntityFactory(IAssetLibrary assets)
{
    /// <summary>
    /// Creates the entity that <paramref name="config"/> describes, with its visual and its controller. The caller
    /// places it, adds it to the scene tree and readies its controller.
    /// </summary>
    public Entity Create(BodyConfig config) => BuilderOf(config.Kind).Build(this, config);

    /// <summary>Returns the <see cref="Entity"/> class that a body of <paramref name="kind"/> is built as.</summary>
    public static Type EntityClassOf(BodyKind kind) => BuilderOf(kind).EntityClass;

    /// <summary>
    /// Returns the class that a body of <paramref name="kind"/> is built as, and the function that builds it. The class
    /// comes from the function's return type, so the two can't disagree.
    /// </summary>
    private static (Type EntityClass, Func<EntityFactory, BodyConfig, Entity> Build) BuilderOf(BodyKind kind)
    {
        return kind switch
        {
            BodyKind.Robot => Builder((EntityFactory factory, BodyConfig.Robot config) => factory.CreateRobot(config)),
            BodyKind.Platform =>
                Builder((EntityFactory factory, BodyConfig.Platform config) => factory.CreatePlatform(config)),
            BodyKind.Block => Builder((EntityFactory factory, BodyConfig.Block config) => factory.CreateBlock(config)),
            BodyKind.VerticalDoor =>
                Builder((EntityFactory factory, BodyConfig.VerticalDoor config) => factory.CreateVerticalDoor(config)),
            BodyKind.Lampfly =>
                Builder((EntityFactory factory, BodyConfig.Lampfly config) => factory.CreateLampfly(config)),
            BodyKind.BackgroundProp => Builder(
                (EntityFactory factory, BodyConfig.BackgroundProp config) => factory.CreateBackgroundProp(config)),
            BodyKind.PowerCell =>
                Builder((EntityFactory factory, BodyConfig.PowerCell config) => factory.CreatePowerCell(config)),
        };

        static (Type, Func<EntityFactory, BodyConfig, Entity>) Builder<TConfig, TEntity>(
            Func<EntityFactory, TConfig, TEntity> build)
            where TConfig : BodyConfig
            where TEntity : Entity =>
            (typeof(TEntity), (factory, config) => build(factory, (TConfig)config));
    }

    /// <summary>
    /// Creates the block that the player spawns. It starts hidden and disabled, until the player's controller spawns
    /// it.
    /// </summary>
    public Entity CreatePlayerBlock()
    {
        // The block starts disabled, until the player spawns it, because a disabled body is out of the engine's space
        // and isn't stepped.
        var block = new StrainingEntity(
            Constants.PlayerBlockId,
            BodyTuning.PlayerBlock,
            assets.GetPlayerBlockVisual(BodyTuning.PlayerBlock.HalfSize))
        {
            ProcessMode = Node.ProcessModeEnum.Disabled,
            Visible = false,
            IsOn = true,
            Strain = 1, // Make it frown :(
        };
        return block;
    }

    /// <summary>
    /// Creates the player, with its controller and the light that follows it.
    /// </summary>
    /// <param name="playerBody">The player's body tuning, or null for <see cref="BodyTuning.Player"/>.</param>
    /// <param name="playerLightZ">The Z of the light, relative to the player.</param>
    /// <param name="gameState">The game's state, which the controller reads the player's abilities from.</param>
    public (PlayerEntity Player, OmniLight3D PlayerLight, PlayerController Controller) CreatePlayer(
        BodyTuning? playerBody, float playerLightZ, IGameState gameState)
    {
        var player = new PlayerEntity(Constants.PlayerId, playerBody ?? BodyTuning.Player, assets.GetPlayerVisual());
        var playerLight = new OmniLight3D { OmniRange = 15, ShadowEnabled = true, Position = new Vector3(0, 0, playerLightZ) };
        var playerController = new PlayerController(player, gameState);
        player.Controller = playerController;
        player.AddChild(playerLight);
        return (player, playerLight, playerController);
    }

    /// <summary>Creates a robot with a <see cref="RobotController"/>.</summary>
    private RobotEntity CreateRobot(BodyConfig.Robot config)
    {
        var visual = assets.GetEntityVisual(config);
        var robot = new RobotEntity(config.Id, BodyTuning.Robot, visual);
        robot.Controller = new RobotController(robot);
        return robot;
    }

    /// <summary>Creates a platform that moves between the two ends of its range.</summary>
    private StrainingEntity CreatePlatform(BodyConfig.Platform config)
    {
        var visual = assets.GetEntityVisual(config);
        var platform = new StrainingEntity(config.Id, BodyTuning.Platform(config.MapSize), visual);
        // The range ends are cells, so the platform moves between the centres of those cells.
        var cellMiddle = new Vector2(0.5f, 0.5f);
        platform.Controller = new PlatformController(platform, config.RangeA + cellMiddle, config.RangeB + cellMiddle);
        return platform;
    }

    /// <summary>Creates a block, which is a body with no controller.</summary>
    private Entity CreateBlock(BodyConfig.Block config)
    {
        var visual = assets.GetEntityVisual(config);
        return new Entity(config.Id, BodyTuning.Block, visual);
    }

    /// <summary>Creates a vertical door, which its controller moves between its stops.</summary>
    private StrainingEntity CreateVerticalDoor(BodyConfig.VerticalDoor config)
    {
        var visual = assets.GetEntityVisual(config);
        // Frozen, so that physics leaves the door to its controller. The door can travel the height of the space between
        // its stops' cells, less its own height.
        var door = new StrainingEntity(config.Id, BodyTuning.VerticalDoor(config.MapSize), visual) { Freeze = true };
        door.Controller = new VerticalDoorController(
            door,
            startsClosed: config.StartsClosed(),
            travel: Math.Abs(config.OpenStop.Y - config.CloseStop.Y) - 1 - config.MapSize.Y,
            proximityTurnsOn: config.ProximityTurnsOn);
        return door;
    }

    /// <summary>Creates a lampfly, which its controller flies once it is on.</summary>
    private SwitchEntity CreateLampfly(BodyConfig.Lampfly config)
    {
        var visual = assets.GetEntityVisual(config);
        var lampfly = new SwitchEntity(config.Id, BodyTuning.Lampfly, visual);
        lampfly.Controller = new LampflyController(lampfly);
        return lampfly;
    }

    /// <summary>Creates a background prop, which stays where it is. Its controller turns it on and off.</summary>
    private SwitchEntity CreateBackgroundProp(BodyConfig.BackgroundProp config)
    {
        var visual = assets.GetEntityVisual(config);
        var prop = new SwitchEntity(config.Id, BodyTuning.BackgroundProp(config.MapSize), visual) { Freeze = true };
        prop.Controller = new ProximitySwitchController(prop, config.ProximityTurnsOn);
        return prop;
    }

    /// <summary>Creates a power cell, which stays where it is and has no controller.</summary>
    private Entity CreatePowerCell(BodyConfig.PowerCell config)
    {
        var visual = assets.GetEntityVisual(config);
        return new Entity(config.Id, BodyTuning.PowerCell, visual) { Freeze = true };
    }
}
