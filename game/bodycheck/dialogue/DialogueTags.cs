using System;
using System.Collections.Generic;
using System.Linq;

namespace BodyCheck.Dialogue;

/// <summary>
/// Reads the tags of a line or a response, which a dialogue file writes as <c>[#name]</c> or <c>[#name=value]</c>. Use
/// this instead of Dialogue Manager's own methods, which don't report a tag that is written wrongly.
/// </summary>
public static class DialogueTags
{
    /// <summary>
    /// Returns the value of the tag named <paramref name="name"/>, or null if <paramref name="tags"/> has no such tag.
    /// The value of a tag without one is empty. Supply the tags of one line or response.
    /// </summary>
    /// <exception cref="FormatException">Thrown if there is more than one tag with the name.</exception>
    public static string? ValueOf(IEnumerable<string> tags, string name)
    {
        string[] values =
        [
            .. from tag in tags
               let parts = tag.Split('=', 2)
               where parts[0] == name
               select parts.Length > 1 ? parts[1] : "",
        ];
        return values.Length switch
        {
            0 => null,
            1 => values[0],
            _ => throw new FormatException($"There is more than one '{name}' tag."),
        };
    }

    /// <summary>
    /// Whether <paramref name="tags"/> has the tag named <paramref name="name"/>, for a tag that has no value. Supply
    /// the tags of one line or response.
    /// </summary>
    /// <exception cref="FormatException">
    /// Thrown if the tag has a value, or if there is more than one tag with the name.
    /// </exception>
    public static bool Has(IEnumerable<string> tags, string name) => ValueOf(tags, name) switch
    {
        null => false,
        "" => true,
        string value => throw new FormatException($"The tag '{name}={value}' should have no value."),
    };
}
