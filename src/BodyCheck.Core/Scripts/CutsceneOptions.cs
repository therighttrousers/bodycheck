using System.Collections.Immutable;

using BodyCheck.Core.Entities;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// What one cutscene request asks of the game. The world joins the options of all open requests with
/// <see cref="Join"/>, and the game shows the cutscene as the joined options say. The default asks for nothing
/// beyond the cutscene itself, as joining no options gives.
/// </summary>
/// <param name="Letterbox">
/// Whether to show black bars at the top and bottom of the screen, to tell the player that their control has been taken
/// away.
/// </param>
public sealed record CutsceneOptions(bool Letterbox = false)
{
    /// <summary>
    /// The entities that take part in the cutscene, such as those that a dialogue is about. Their controllers are told
    /// through <see cref="IWorldView.IsCutsceneParticipant"/>, and each kind decides what it does then. For example, a
    /// robot stands still and faces the player.
    /// </summary>
    public ImmutableHashSet<Entity> Participants { get; init; } = ImmutableHashSet<Entity>.Empty;

    /// <summary>
    /// Combines these options with <paramref name="other"/>, each field by its own rule. A flag that any request may
    /// turn on is combined with "or", as <see cref="Letterbox"/> is. The participants are those of either. A new field
    /// needs its rule here.
    /// </summary>
    /// <param name="other">The options to combine with these.</param>
    public CutsceneOptions Join(CutsceneOptions other) => new(Letterbox: Letterbox || other.Letterbox)
    {
        Participants = Participants.Union(other.Participants),
    };

    /// <summary>
    /// Combines the options into one, as <see cref="Join"/> does. Returns a request with no effects when there are
    /// none.
    /// </summary>
    public static CutsceneOptions JoinAll(IEnumerable<CutsceneOptions> allOptions) =>
        allOptions.Aggregate(new CutsceneOptions(), (joined, request) => joined.Join(request));
}
