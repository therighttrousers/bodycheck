using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// The kinds of control entity, which have no body. They are among the world's <see cref="World.Controls"/>. Most send
/// or answer requests; <c>PlayerStart</c> does neither.
/// </summary>
public enum ControlKind
{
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

/// <summary>
/// What fires a trigger: the player touching it, the player interacting with it, or the start of the world.
/// </summary>
public enum TriggerFiredBy
{
    /// <summary>The player comes into the trigger's area.</summary>
    Touch,
    /// <summary>The player presses interact in the trigger's area, while on the ground and while playing.</summary>
    Interact,
    /// <summary>
    /// The world's start fires the trigger once, in the world's first played tick, if the trigger is on then. Every
    /// build of a world counts as its start: a new game, a switch between worlds, a restart, a death, or a load.
    /// </summary>
    WorldStart,
}

/// <summary>
/// A request, made by one control, that the entity with id <see cref="TargetId"/> perform <see cref="Action"/>. A
/// <see cref="ControlConfig.Trigger"/>, <see cref="ControlConfig.Sequence"/>, <see cref="ControlConfig.Fanout"/> or
/// <see cref="ControlConfig.Once"/> contains steps. A step's target can be a control too, so steps form routes.
/// </summary>
public sealed record Step(string TargetId, TriggerAction Action);

/// <summary>The configuration of one control entity. Each kind is a nested record of this type.</summary>
public abstract record ControlConfig : EntityConfig
{
    private ControlConfig() { }

    /// <summary>The kind of this entity. Each record returns its own kind.</summary>
    public abstract ControlKind Kind { get; }

    /// <inheritdoc/>
    public sealed override string KindName => Kind.ToString();

    /// <inheritdoc/>
    public sealed override IReadOnlyList<TriggerAction> Responses => Kind switch
    {
        ControlKind.PlayerStart => [],
        ControlKind.SavePoint or ControlKind.HazardRespawn => [TriggerAction.Activate],
        ControlKind.Trigger => OnOff,
        ControlKind.Sequence or ControlKind.Fanout or ControlKind.Script => [TriggerAction.Run],
        ControlKind.Once => [TriggerAction.Run, .. OnOff],
        ControlKind.Dialogue => [TriggerAction.Show],
    };

    /// <summary>
    /// The place where the player starts in a new game. Each world has exactly one. The player itself is not configured
    /// here: the world builds it with the id <see cref="Constants.PlayerId"/>, as the same player in every world.
    /// </summary>
    public sealed record PlayerStart : ControlConfig
    {
        public override ControlKind Kind => ControlKind.PlayerStart;
    }

    /// <summary>
    /// A place where the game is saved when it is activated. A loaded game starts the player at the save point it was
    /// saved at, and so does a death.
    /// </summary>
    public sealed record SavePoint : ControlConfig
    {
        public override ControlKind Kind => ControlKind.SavePoint;
    }

    /// <summary>
    /// A place that a hazard moves the player back to, once it has been activated, so that the player isn't stuck in
    /// the hazard. Moving there restores nothing.
    /// </summary>
    public sealed record HazardRespawn : ControlConfig
    {
        public override ControlKind Kind => ControlKind.HazardRespawn;
    }

    /// <summary>A control that makes its <c>Step</c> when something fires it while it is on.</summary>
    public sealed record Trigger : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Trigger;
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
    public sealed record Sequence : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Sequence;
        /// <summary>
        /// The steps, in the order they run. Each step starts only when the one before it has finished.
        /// </summary>
        public required IReadOnlyList<Step> Steps { get; init; }
    }

    /// <summary>A control that runs all its steps together when asked to run. It must have at least one step.</summary>
    public sealed record Fanout : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Fanout;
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
    public sealed record Once : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Once;
        /// <summary>The request the control makes when it runs its step.</summary>
        public required Step Step { get; init; }
    }

    /// <summary>
    /// A control that presents the dialogue titled <see cref="Title"/> from the file <see cref="File"/>.
    /// </summary>
    public sealed record Dialogue : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Dialogue;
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
    public sealed record Script : ControlConfig
    {
        public override ControlKind Kind => ControlKind.Script;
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
