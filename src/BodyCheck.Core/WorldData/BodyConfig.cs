using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>The kinds of entity that have a body. They are among the world's <see cref="World.Bodies"/>.</summary>
public enum BodyKind
{
    Robot,
    Platform,
    Block,
    VerticalDoor,
    Lampfly,
    BackgroundProp,
    PowerCell,
}

/// <summary>The configuration of one entity that has a body. Each kind is a nested record of this type.</summary>
public abstract record BodyConfig : EntityConfig
{
    private BodyConfig() { }

    /// <summary>The kind of this entity. Each record returns its own kind.</summary>
    public abstract BodyKind Kind { get; }

    /// <inheritdoc/>
    public sealed override string KindName => Kind.ToString();

    /// <inheritdoc/>
    public sealed override IReadOnlyList<TriggerAction> Responses => Kind switch
    {
        BodyKind.Robot or BodyKind.Platform or BodyKind.Block or BodyKind.Lampfly or BodyKind.PowerCell => [],
        BodyKind.VerticalDoor =>
            [.. OnOff, TriggerAction.ToggleOpenClose, TriggerAction.Open, TriggerAction.Close],
        BodyKind.BackgroundProp => OnOff,
    };

    /// <summary>A robot.</summary>
    public sealed record Robot : BodyConfig
    {
        public override BodyKind Kind => BodyKind.Robot;
    }

    /// <summary>A platform, one tile high, that moves between its two range cells.</summary>
    public sealed record Platform : BodyConfig
    {
        public override BodyKind Kind => BodyKind.Platform;
        /// <summary>One end of the platform's path, as a cell. The two ends must be different cells.</summary>
        public required Vector2I RangeA { get; init; }
        /// <summary>
        /// The other end of the platform's path, as a cell. The platform moves toward it first. Must differ from
        /// <see cref="RangeA"/>.
        /// </summary>
        public required Vector2I RangeB { get; init; }

        public override EntityConfig MovedBy(Vector2I offset) =>
            (Platform)base.MovedBy(offset) with { RangeA = RangeA + offset, RangeB = RangeB + offset };
    }

    /// <summary>A block, which the player can carry.</summary>
    public sealed record Block : BodyConfig
    {
        public override BodyKind Kind => BodyKind.Block;
    }

    /// <summary>
    /// A door that slides down to close and up to open, between its open stop and its close stop. It may start
    /// anywhere between the stops. Its box must not touch both stops at once, since it could not move.
    /// </summary>
    public sealed record VerticalDoor : BodyConfig
    {
        public override BodyKind Kind => BodyKind.VerticalDoor;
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
            (VerticalDoor)base.MovedBy(offset) with { OpenStop = OpenStop + offset, CloseStop = CloseStop + offset };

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
    public sealed record Lampfly : BodyConfig
    {
        public override BodyKind Kind => BodyKind.Lampfly;
    }

    /// <summary>
    /// An object in the background strip that can be turned on and off, such as a lamp. It is solid there.
    /// Some models, such as the lamp's, are stretched to fit its box, and others keep their size.
    /// </summary>
    public sealed record BackgroundProp : BodyConfig
    {
        public override BodyKind Kind => BodyKind.BackgroundProp;
        /// <summary>The model that the prop is drawn with.</summary>
        public required BackgroundPropModel Model { get; init; }
        /// <summary>
        /// Whether the prop turns on when the player comes near. Otherwise, only a route or a dialogue turns it on.
        /// </summary>
        public required bool ProximityTurnsOn { get; init; }
    }

    /// <summary>
    /// A power cell, which powers a machine once it is in the machine's dock. It stays where it is put, and nothing
    /// collides with it. A level can't contain one, so scripts create it.
    /// </summary>
    public sealed record PowerCell : BodyConfig
    {
        public override BodyKind Kind => BodyKind.PowerCell;
    }
}
