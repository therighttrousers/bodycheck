using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using BodyCheck.Core;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// A saved game, as written to a save file. Create it with <see cref="GameState.ToSave"/>, and restore a game from it
/// with the <see cref="GameState"/> constructor that receives it. A save contains only what the levels' data can't
/// recreate, so names come from the data, not the save.
/// </summary>
/// <remarks>
/// Follow these rules for each property of a type that a save contains. A property is <c>{ get; set; }</c> with an
/// initializer that gives how a new game starts, so that a file written before the property existed still loads. If
/// the property's start isn't known here, make it <c>required</c>, so that a file without it is moved aside. Never use
/// <c>init</c> without <c>required</c>: the source generator then gives a missing property the type's default, such as
/// null, rather than its initializer. <c>SaveTest</c> checks this. Only properties that the game declares on a Godot
/// object are saved, not those the engine declares.
/// </remarks>
public sealed record SaveData
{
    /// <summary>
    /// The save format version that this code writes, and the only version it reads. Change it only for an incompatible
    /// change, since every older save is then moved aside, not converted. Compatible changes, such as adding a property
    /// with an initializer or removing one, need no new version.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>The save format version. A save loads only if it equals <see cref="CurrentVersion"/>.</summary>
    public required int Version { get; init; }

    /// <summary>When the game began. It is saved so that a menu of saves can show it.</summary>
    public required DateTimeOffset Started { get; init; }

    /// <summary>
    /// When the game was saved, or when the player last left it, which updates the save's play time too. A menu of
    /// saves shows it as when the game was last played.
    /// </summary>
    public required DateTimeOffset Saved { get; init; }

    /// <summary>
    /// The name of the area that contains the save point the game was saved at, or, with no save point, the area the
    /// player was in, as <see cref="AreaNames.ToSaved"/> writes it. A menu of saves shows it, translated, as where the
    /// game continues. Null if the save predates areas, or the room is in no area.
    /// </summary>
    public string? AreaName { get; set; }

    /// <summary>
    /// How long the game has been played, in real time, not counting the time the pause menu was open. A save from
    /// before play time was saved starts at zero.
    /// </summary>
    public TimeSpan PlayTime { get; set; } = TimeSpan.Zero;

    /// <summary>The name of the world that the game was in, or null if none was set.</summary>
    public string? WorldName { get; set; }

    /// <summary>
    /// The state of the story at the time of the save. It has an initializer, so that a save from before the story
    /// existed loads with a new one.
    /// </summary>
    public StoryState Story { get; set; } = new();

    /// <summary>The state of the facility.</summary>
    public FacilityData Facility { get; set; } = new();

    /// <summary>The ID of each world's current save point, keyed by world name.</summary>
    public required IReadOnlyDictionary<string, string> SavePointIds { get; init; }

    /// <summary>
    /// The saved data of each entity that has state of its own, keyed by entity ID. Contains the player under
    /// <see cref="Constants.PlayerId"/>. Entities with no state of their own have no entry.
    /// </summary>
    public required IReadOnlyDictionary<string, EntityData> Entities { get; init; }

    /// <summary>The names of the rooms the player has visited.</summary>
    public IReadOnlyList<string> VisitedRooms { get; set; } = [];

    /// <summary>
    /// The responses that the player has chosen in dialogue, each as the text that <see cref="GameState"/> makes for it.
    /// </summary>
    public IReadOnlyList<string> ChosenResponses { get; set; } = [];
}

/// <summary>
/// The source-generated JSON metadata for <see cref="SaveData"/>. Only <see cref="SaveJson"/> uses it.
/// </summary>
[JsonSerializable(typeof(SaveData))]
internal sealed partial class SaveJsonContext : JsonSerializerContext;

/// <summary>
/// Provides the JSON type info that reads and writes <see cref="SaveData"/>. It uses the options of
/// <see cref="JsonFiles.Options"/>, which every file the game reads uses, with two changes: unknown members are
/// skipped, and engine members of Godot objects are left out.
/// </summary>
internal static class SaveJson
{
    /// <summary>
    /// The JSON type info for <see cref="SaveData"/>. <see cref="SaveStore"/> reads and writes saves with it.
    /// </summary>
    public static JsonTypeInfo<SaveData> Info { get; } = Create();

    /// <summary>Configures the options for saves, and returns the type info they give.</summary>
    private static JsonTypeInfo<SaveData> Create()
    {
        JsonSerializerOptions options = JsonFiles.Options();
        // Skip unknown members, so that removing a property from the game doesn't lose existing saves. This is safe
        // because only the game writes saves, so an unknown member can't be a typo.
        options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip;
        options.TypeInfoResolver = SaveJsonContext.Default.WithAddedModifier(SkipEngineMembers);
        return (JsonTypeInfo<SaveData>)options.GetTypeInfo(typeof(SaveData));
    }

    /// <summary>
    /// Removes from <paramref name="info"/> the properties that the engine declares on Godot types, such as
    /// <c>NativeInstance</c>, because they are not saved data. Properties that the game declares are kept, even on
    /// Godot types.
    /// </summary>
    private static void SkipEngineMembers(JsonTypeInfo info)
    {
        if (typeof(GodotObject).IsAssignableFrom(info.Type))
        {
            for (int i = info.Properties.Count - 1; i >= 0; i--)
            {
                if ((info.Properties[i].AttributeProvider as MemberInfo)?.DeclaringType?.Assembly
                    != typeof(SaveData).Assembly)
                {
                    info.Properties.RemoveAt(i);
                }
            }
        }
    }
}
