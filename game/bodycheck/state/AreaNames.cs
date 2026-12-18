using System;

using BodyCheck.Core.WorldData;

namespace BodyCheck.State;

/// <summary>
/// The names of areas, as the player sees them. A save stores an area as its <see cref="Area"/> value's name,
/// untranslated, and <see cref="Translate"/> translates it where it is shown.
/// </summary>
public static class AreaNames
{
    /// <summary>The translation context for the names of areas.</summary>
    public const string Context = "area";

    /// <summary>
    /// Returns the name of <paramref name="area"/> to store in a save, or null for <see cref="Area.None"/>, since a
    /// room in no area has no area to show.
    /// </summary>
    public static string? ToSaved(Area area) => area == Area.None ? null : area.ToString();

    /// <summary>
    /// Returns the translated name of the area that a save names, as <see cref="ToSaved"/> wrote it. Returns null if the
    /// save names no area, or an area that no longer exists.
    /// </summary>
    public static string? Translate(string? saved) =>
        Enum.TryParse(saved, out Area area) && Enum.IsDefined(area) && area != Area.None
            ? Translatable.Translate(EnglishName(area), Context)
            : null;

    /// <summary>The English name of <paramref name="area"/>, marked for translation.</summary>
    private static string EnglishName(Area area) => area switch
    {
        // TRANSLATORS: The name of the area outdoors, from where the player starts to the facility's entrance.
        Area.Outside => Translatable.Mark("Outside", Context),
        // TRANSLATORS: The name of the area just inside the facility's entrance.
        Area.Entrance => Translatable.Mark("Entrance", Context),
        _ => area.ToString(),
    };
}
