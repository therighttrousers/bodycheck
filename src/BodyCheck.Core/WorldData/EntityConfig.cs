using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// The kinds of entity that a world can hold. A kind with a body is among the world's <see cref="World.Bodies"/>. The
/// other kinds are controls, which have no body. Most controls send or answer requests; <c>PlayerStart</c> does
/// neither.
/// </summary>
public enum EntityKind
{
    Robot,
    Platform,
    Block,
    VerticalDoor,
    Lampfly,
    BackgroundProp,
    PlayerStart,
    SavePoint,
    HazardRespawn,
    Trigger,
    Sequence,
    Fanout,
    Once,
    Dialogue,
    Script,
}

/// <summary>The rules for each <see cref="EntityKind"/>, such as whether it has a body.</summary>
public static class EntityKinds
{
    // Every kind that answers with a list shares that list, so the lists must not be changed.
    private static readonly TriggerAction[] None = [];
    private static readonly TriggerAction[] Run = [TriggerAction.Run];
    private static readonly TriggerAction[] Show = [TriggerAction.Show];
    private static readonly TriggerAction[] Activate = [TriggerAction.Activate];
    private static readonly TriggerAction[] OnOff = [
        TriggerAction.ToggleOnOff,
        TriggerAction.TurnOn,
        TriggerAction.TurnOff
    ];
    private static readonly TriggerAction[] OpenClose = [
        TriggerAction.ToggleOpenClose,
        TriggerAction.Open,
        TriggerAction.Close
    ];
    private static readonly TriggerAction[] Once = [.. Run, .. OnOff];
    private static readonly TriggerAction[] VerticalDoor = [.. OnOff, .. OpenClose];

    extension(EntityKind kind)
    {
        /// <summary>Whether entities of this kind have a body, and so are among a world's bodies.</summary>
        public bool HasBody => kind switch
        {
            EntityKind.Robot or EntityKind.Platform or EntityKind.Block or EntityKind.VerticalDoor
                or EntityKind.Lampfly or EntityKind.BackgroundProp => true,
            EntityKind.PlayerStart or EntityKind.SavePoint or EntityKind.HazardRespawn or EntityKind.Trigger
                or EntityKind.Sequence or EntityKind.Fanout or EntityKind.Once or EntityKind.Dialogue or EntityKind.Script
                => false,
        };

        /// <summary>
        /// The actions that an entity of this kind responds to when another entity asks it to act. A kind that responds
        /// to nothing returns an empty list.
        /// </summary>
        public IReadOnlyList<TriggerAction> Responses => kind switch
        {
            EntityKind.Robot or EntityKind.Platform or EntityKind.Block or EntityKind.Lampfly
                or EntityKind.PlayerStart => None,
            EntityKind.SavePoint or EntityKind.HazardRespawn => Activate,
            EntityKind.Trigger => OnOff,
            EntityKind.VerticalDoor => VerticalDoor,
            EntityKind.BackgroundProp => OnOff,
            EntityKind.Sequence or EntityKind.Fanout or EntityKind.Script => Run,
            EntityKind.Once => Once,
            EntityKind.Dialogue => Show,
        };
    }
}

/// <summary>
/// What fires a trigger: the player touching it, the player interacting with it, or the start of the world.
/// </summary>
public enum TriggerFiredBy
{
    /// <summary>The player comes into the trigger's area.</summary>
    Touch,
    /// <summary>The player presses up in the trigger's area, while on the ground and while playing.</summary>
    Interact,
    /// <summary>
    /// The world's start fires the trigger once, in the world's first played tick, if the trigger is on then. Every
    /// build of a world counts as its start: a new game, a switch between worlds, a restart, a death, or a load.
    /// </summary>
    WorldStart,
}

/// <summary>
/// A request, made by one control, that the entity with id <see cref="TargetId"/> perform <see cref="Action"/>. A
/// <see cref="EntityConfig.Trigger"/>, <see cref="EntityConfig.Sequence"/>, <see cref="EntityConfig.Fanout"/> or
/// <see cref="EntityConfig.Once"/> contains steps. A step's target can be a control too, so steps form routes.
/// </summary>
public sealed record Step(string TargetId, TriggerAction Action);

/// <summary>
/// The configuration of one entity, as read from a level. Each kind is a nested record of this type.
/// </summary>
/// <remarks>
/// Positions in a <see cref="Room"/>'s configs are relative to that room. <see cref="World"/> moves them into world
/// coordinates with <see cref="MovedBy"/>. <see cref="Room"/> checks each entity's own fields, and <see cref="World"/>
/// checks the references between entities.
/// </remarks>
public abstract record EntityConfig
{
    private EntityConfig() { }

    /// <summary>The kind of this entity. Each record returns its own kind.</summary>
    public abstract EntityKind Kind { get; }

    /// <summary>
    /// The entity's id. It must be unique across the world, because other entities refer to it by id. The game keeps
    /// each entity's state, including its saved state, under this id, so it must stay stable when the map is edited.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// An optional name, which is not translated. The game shows it and finds the entity by it, so no other entity in
    /// the game may have the same name. Null means the entity has none, and it is known by its kind's name.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// The bottom-left tile of the entity's box. It is relative to its room until <see cref="MovedBy"/> moves it.
    /// </summary>
    public required Vector2I MapOrigin { get; init; }
    /// <summary>The box's size in tiles. Both sides must be positive.</summary>
    public required Vector2I MapSize { get; init; }
    /// <summary>The colour of the box in debug views.</summary>
    public required Color MapColor { get; init; }

    /// <summary>The centre of the box, in tiles.</summary>
    public Vector2 MapCenter => MapOrigin + (Vector2)MapSize / 2f;

    /// <summary>
    /// Returns a copy of this config moved by <paramref name="offset"/>. Override this in a kind with other positions,
    /// so that all of them move with the entity. <see cref="World"/> calls this to move entities into the world.
    /// </summary>
    public virtual EntityConfig MovedBy(Vector2I offset) => this with { MapOrigin = MapOrigin + offset };

    /// <summary>A robot, which has a body.</summary>
    public sealed record Robot : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Robot;
    }

    /// <summary>A platform, one tile high, that moves between its two range cells.</summary>
    public sealed record Platform : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Platform;
        /// <summary>One end of the platform's path, as a cell. The two ends must be different cells.</summary>
        public required Vector2I RangeA { get; init; }
        /// <summary>
        /// The other end of the platform's path, as a cell. The platform moves toward it first. Must differ from
        /// <see cref="RangeA"/>.
        /// </summary>
        public required Vector2I RangeB { get; init; }

        public override EntityConfig MovedBy(Vector2I offset) =>
            this with { MapOrigin = MapOrigin + offset, RangeA = RangeA + offset, RangeB = RangeB + offset };
    }

    /// <summary>A block, which the player can carry.</summary>
    public sealed record Block : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Block;
    }

    /// <summary>
    /// A door that slides down to close and up to open, between its open stop and its close stop. It may start
    /// anywhere between the stops. Its box must not touch both stops at once, since it could not move.
    /// </summary>
    public sealed record VerticalDoor : EntityConfig
    {
        public override EntityKind Kind => EntityKind.VerticalDoor;
        /// <summary>
        /// The cell above the door that the door stops against when open. It must be in one of the door's columns.
        /// </summary>
        public required Vector2I OpenStop { get; init; }
        /// <summary>
        /// The cell below the door that the door stops against when closed. It must be in one of the door's columns.
        /// </summary>
        public required Vector2I CloseStop { get; init; }
        /// <summary>
        /// Whether the door turns on when the player comes near. Otherwise, only a route or a dialogue turns it on.
        /// </summary>
        public required bool ProximityTurnsOn { get; init; }

        public override EntityConfig MovedBy(Vector2I offset) =>
            this with { MapOrigin = MapOrigin + offset, OpenStop = OpenStop + offset, CloseStop = CloseStop + offset };

        /// <summary>
        /// Returns whether the door starts closed. It does when its close stop is nearer the centre of its box than its
        /// open stop is.
        /// </summary>
        public bool StartsClosed()
        {
            // A stop is a tile, so half a tile is added to reach its centre.
            var half = new Vector2(0.5f, 0.5f);
            var center = MapOrigin + (Vector2)MapSize / 2;
            return (CloseStop + half - center).LengthSquared() < (OpenStop + half - center).LengthSquared();
        }
    }

    /// <summary>
    /// A small flying robot that turns on when the player comes near, rises off the ground and lights what is below it.
    /// It has no fields of its own.
    /// </summary>
    public sealed record Lampfly : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Lampfly;
    }

    /// <summary>
    /// A thing behind the playable area that can be turned on and off, such as a lamp. Nothing collides with it.
    /// Some models, such as the lamp's, are stretched to fit its box, and others keep their size.
    /// </summary>
    public sealed record BackgroundProp : EntityConfig
    {
        public override EntityKind Kind => EntityKind.BackgroundProp;
        /// <summary>The model that the prop is drawn with.</summary>
        public required BackgroundPropModel Model { get; init; }
        /// <summary>
        /// Whether the prop turns on when the player comes near. Otherwise, only a route or a dialogue turns it on.
        /// </summary>
        public required bool ProximityTurnsOn { get; init; }
    }

    /// <summary>
    /// The place where the player starts in a new game. Each world has exactly one. The player itself is not configured
    /// here: the world builds it with the id <see cref="Constants.PlayerId"/>, as the same player in every world.
    /// </summary>
    public sealed record PlayerStart : EntityConfig
    {
        public override EntityKind Kind => EntityKind.PlayerStart;
    }

    /// <summary>
    /// A place where the game is saved when it is activated. A loaded game starts the player at the save point it was
    /// saved at, and so does a death.
    /// </summary>
    public sealed record SavePoint : EntityConfig
    {
        public override EntityKind Kind => EntityKind.SavePoint;
    }

    /// <summary>
    /// A place that a hazard moves the player back to, once it has been activated, so that the player isn't stuck in
    /// the hazard. Moving there restores nothing.
    /// </summary>
    public sealed record HazardRespawn : EntityConfig
    {
        public override EntityKind Kind => EntityKind.HazardRespawn;
    }

    /// <summary>A control that makes its <c>Step</c> when something fires it while it is on.</summary>
    public sealed record Trigger : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Trigger;
        /// <summary>The request the trigger makes when it is fired.</summary>
        public required Step Step { get; init; }
        /// <summary>Whether the trigger starts on. A trigger fired at the world's start must start on.</summary>
        public required bool StartsOn { get; init; }
        /// <summary>What fires the trigger.</summary>
        public required TriggerFiredBy FiredBy { get; init; }
        /// <summary>
        /// The English text of the prompt shown over the trigger while the player can set it off by interacting, such
        /// as "Talk". It is untranslated, so the game must translate it where it is shown. It is unused unless
        /// <see cref="FiredBy"/> is <see cref="TriggerFiredBy.Interact"/>.
        /// </summary>
        public required string Prompt { get; init; }
        /// <summary>
        /// The id of a body that the trigger moves with, or null if the trigger stays in place. The trigger's box
        /// places its area while the body is at its start, and the area moves with the body after that. The player
        /// can't be named, since it has no config.
        /// </summary>
        public string? MovesWith { get; init; }
    }

    /// <summary>A control that runs its steps in order when asked to run. It must have at least one step.</summary>
    public sealed record Sequence : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Sequence;
        /// <summary>
        /// The steps, in the order they run. Each step starts only when the one before it has finished.
        /// </summary>
        public required IReadOnlyList<Step> Steps { get; init; }
    }

    /// <summary>A control that runs all its steps together when asked to run. It must have at least one step.</summary>
    public sealed record Fanout : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Fanout;
        /// <summary>The steps to run together.</summary>
        public required IReadOnlyList<Step> Steps { get; init; }
    }

    /// <summary>
    /// A control with one step. It starts on. When asked to run while it is on, it runs its step and then turns itself
    /// off. Turning it on, off or toggling it doesn't run the step.
    /// </summary>
    /// <remarks>
    /// A run request made while the step runs finishes when that run does. A run request made while it is off finishes
    /// at once.
    /// </remarks>
    public sealed record Once : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Once;
        /// <summary>The request the control makes when it runs its step.</summary>
        public required Step Step { get; init; }
    }

    /// <summary>
    /// A control that presents the dialogue titled <see cref="Title"/> from the file <see cref="File"/>.
    /// </summary>
    public sealed record Dialogue : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Dialogue;
        /// <summary>The file that contains the dialogue.</summary>
        public required string File { get; init; }
        /// <summary>The title of the dialogue within <see cref="File"/>.</summary>
        public required string Title { get; init; }
        /// <summary>
        /// The ids of the bodies the dialogue is about, in order. The dialogue can name them and ask them to act. Each
        /// must have a body.
        /// </summary>
        public IReadOnlyList<string> Entities { get; init; } = [];
    }

    /// <summary>
    /// A control that runs a new script object of the class <see cref="ClassName"/>, given the bodies in
    /// <see cref="Entities"/>.
    /// </summary>
    public sealed record Script : EntityConfig
    {
        public override EntityKind Kind => EntityKind.Script;
        /// <summary>
        /// The name of the script class, as the game's script library knows it. The class must accept the types of the
        /// given entities.
        /// </summary>
        public required string ClassName { get; init; }
        /// <summary>
        /// The ids of the bodies that the script is given, in the order the script receives them. Each must have a
        /// body.
        /// </summary>
        public required IReadOnlyList<string> Entities { get; init; }
    }
}
