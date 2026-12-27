using System.Diagnostics;

using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Simulation;

public sealed class EntityFactory(IAssetLibrary assets)
{
    public Entity Create(EntityConfig config)
    {
        var entity = config.Kind switch
        {
            EntityKind.Robot => CreateRobot((EntityConfig.Robot)config),
            EntityKind.Platform => CreatePlatform((EntityConfig.Platform)config),
            EntityKind.Block => CreateBlock((EntityConfig.Block)config),
            EntityKind.VerticalDoor => CreateVerticalDoor((EntityConfig.VerticalDoor)config),
            EntityKind.Lampfly => CreateLampfly((EntityConfig.Lampfly)config),
            EntityKind.BackgroundProp => CreateBackgroundProp((EntityConfig.BackgroundProp)config),

            EntityKind.PlayerStart or EntityKind.SavePoint or EntityKind.HazardRespawn or EntityKind.Trigger
                or EntityKind.Sequence or EntityKind.Fanout or EntityKind.Once or EntityKind.Dialogue
                or EntityKind.Script =>
                    throw new ArgumentException($"A {config.Kind} has no body."),
        };
        Debug.Assert(entity.GetType() == EntityClassOf(config.Kind), "EntityClassOf agrees with what is built.");
        return entity;
    }

    /// <summary>
    /// Returns the <see cref="Entity"/> class that a body of <paramref name="kind"/> is built as. Keep it in step with
    /// the Create methods, such as <see cref="CreateRobot"/>, since the constructor asserts that they agree.
    /// </summary>
    public static Type EntityClassOf(EntityKind kind) => kind switch
    {
        EntityKind.Robot => typeof(RobotEntity),
        EntityKind.Platform => typeof(StrainingEntity),
        EntityKind.VerticalDoor => typeof(StrainingEntity),
        EntityKind.Block => typeof(Entity),
        EntityKind.Lampfly => typeof(SwitchEntity),
        EntityKind.BackgroundProp => typeof(SwitchEntity),
        _ => throw new ArgumentException($"A {kind} has no body.", nameof(kind)),
    };

    public Entity CreatePlayerBlock()
    {
        // The block starts disabled, until the player spawns it, because a disabled body is out of the engine's space
        // and isn't stepped.
        return new Entity(
            Constants.PlayerBlockId,
            BodyTuning.PlayerBlock,
            assets.GetPlayerBlockVisual(BodyTuning.PlayerBlock.HalfSize))
        {
            ProcessMode = Node.ProcessModeEnum.Disabled,
            Visible = false,
        };
    }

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
    private RobotEntity CreateRobot(EntityConfig.Robot config)
    {
        var visual = assets.GetEntityVisual(config);
        var robot = new RobotEntity(config.Id, BodyTuning.Robot, visual);
        robot.Controller = new RobotController(robot);
        return robot;
    }

    /// <summary>Creates a platform that moves between the two ends of its range.</summary>
    private StrainingEntity CreatePlatform(EntityConfig.Platform config)
    {
        var visual = assets.GetEntityVisual(config);
        var platform = new StrainingEntity(config.Id, BodyTuning.Platform(config.MapSize), visual);
        // The range ends are cells, so the platform moves between the centres of those cells.
        var cellMiddle = new Vector2(0.5f, 0.5f);
        platform.Controller = new PlatformController(platform, config.RangeA + cellMiddle, config.RangeB + cellMiddle);
        return platform;
    }

    /// <summary>Creates a block, which is a body with no controller.</summary>
    private Entity CreateBlock(EntityConfig.Block config)
    {
        var visual = assets.GetEntityVisual(config);
        return new Entity(config.Id, BodyTuning.Block, visual);
    }

    /// <summary>Creates a vertical door, which its controller moves between its stops.</summary>
    private StrainingEntity CreateVerticalDoor(EntityConfig.VerticalDoor config)
    {
        var visual = assets.GetEntityVisual(config);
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
    private SwitchEntity CreateLampfly(EntityConfig.Lampfly config)
    {
        var visual = assets.GetEntityVisual(config);
        var lampfly = new SwitchEntity(config.Id, BodyTuning.Lampfly, visual);
        lampfly.Controller = new LampflyController(lampfly);
        return lampfly;
    }

    /// <summary>Creates a background prop, which stays where it is. Its controller turns it on and off.</summary>
    private SwitchEntity CreateBackgroundProp(EntityConfig.BackgroundProp config)
    {
        var visual = assets.GetEntityVisual(config);
        var prop = new SwitchEntity(config.Id, BodyTuning.BackgroundProp(config.MapSize), visual) { Freeze = true };
        prop.Controller = new ProximitySwitchController(prop, config.ProximityTurnsOn);
        return prop;
    }
}
