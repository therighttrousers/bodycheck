using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using BodyCheck.Core.Maths;

namespace BodyCheck.Dialogue;

/// <summary>
/// Garbles dialogue text by replacing some of its letters and digits with <see cref="TofuOf">tofu</see>. A line's
/// <see cref="Tag"/> sets how many are replaced. The letters are chosen from a seed and a step, so a line garbles the
/// same way each time it is shown. Each step garbles different letters at the same fraction, so the player can piece
/// the whole line together. Garbling is for the Voice's broken lines.
/// </summary>
public static class Garble
{
    /// <summary>
    /// The width, in pixels, of the widest tofu. The tofu font must have a glyph for every width from 1 to this one. No
    /// letter or digit of the dialogue font is wider.
    /// </summary>
    public const int MaxTofuWidth = 12;

    /// <summary>
    /// The code point before the first tofu's. The tofu are in the Unicode private use area, where only the tofu font,
    /// the dialogue font's fallback, may have glyphs for them, so that they look the same in every locale. A locale's
    /// font must have none there, and must be checked, since some fonts draw glyphs in that area (Fusion Pixel does,
    /// from U+E000 to U+E24F). A test checks this. They are in the Basic Multilingual Plane, so each is one UTF-16 code
    /// unit. Dialogue Manager indexes text in code units, while Godot counts codepoints, and a two-unit glyph would put
    /// pauses in the wrong place.
    /// </summary>
    private const int TofuBase = 0xEB00;

    /// <summary>
    /// Returns the glyph that replaces a garbled letter whose advance is <paramref name="width"/> pixels. The glyph has
    /// the same advance, so that garbling a line doesn't change where it wraps. A width outside 1 to
    /// <see cref="MaxTofuWidth"/> gets the nearest one.
    /// </summary>
    public static Rune TofuOf(int width) => new(TofuBase + Math.Clamp(width, 1, MaxTofuWidth));

    /// <summary>The name of the tag that marks a line for garbling, written as <c>garble=0.5</c>.</summary>
    public const string Tag = "garble";

    /// <summary>
    /// Returns the garble fraction from 0 to 1 for a line with the given tags. Supply the tags of one line. Returns 0
    /// when the line has no garble tag. Throws a <see cref="FormatException"/> when the line has more than one garble
    /// tag, or when the tag's value isn't a number from 0 to 1.
    /// </summary>
    public static float FractionOf(IEnumerable<string> tags)
    {
        string[] values = [.. tags.Where(t => t == Tag || t.StartsWith(Tag + "=", StringComparison.Ordinal))];
        if (values.Length == 0)
        {
            return 0;
        }
        if (values.Length > 1)
        {
            throw new FormatException($"A line has more than one '{Tag}' tag.");
        }
        string value = values[0].Length > Tag.Length ? values[0][(Tag.Length + 1)..] : "";
        // NaN fails every < and > comparison, so the constant pattern is what rejects it.
        if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float fraction)
            || fraction is < 0 or > 1 or float.NaN)
        {
            throw new FormatException($"A line's '{Tag}' tag is '{values[0]}', not '{Tag}=' and a number from 0 to 1.");
        }
        return fraction;
    }

    /// <summary>
    /// Returns <paramref name="text"/> with <paramref name="fraction"/> of its letters and digits replaced by
    /// <see cref="TofuOf">tofu</see> of the same widths. Supply a fraction from 0 to 1. Each garbled letter becomes one
    /// codepoint. Spaces, punctuation and BBCode tags are kept, so lines wrap and pause as written, and character
    /// indices stay the same at every step, which places inline mutations, waits and speed changes. The count is
    /// rounded to the nearest whole letter. For the same text, seed and step, a larger fraction garbles every letter
    /// that a smaller one garbles, and more.
    /// </summary>
    /// <param name="text">The line's text, which may contain BBCode tags.</param>
    /// <param name="fraction">The share of eligible letters and digits to garble, from 0 to 1.</param>
    /// <param name="seed">The text that picks which letters are garbled. Use the same seed for the same line.</param>
    /// <param name="step">
    /// The garble step. A new step garbles a different set of letters, so the text shifts over time.
    /// </param>
    /// <param name="widthOf">Returns a letter's advance, in pixels, in the font that draws the text.</param>
    /// <returns>The garbled text.</returns>
    public static string Apply(string text, float fraction, string seed, int step, Func<Rune, int> widthOf)
    {
        Rune[] runes = text.EnumerateRunes().ToArray();
        int[] eligible = Eligible(runes);
        int count = (int)MathF.Round(fraction * eligible.Length);
        if (count == 0)
        {
            return text;
        }
        // Letters are ranked by a hash and the first ones are garbled, so a larger count garbles the same letters and
        // more.
        ulong stepHash = Rand.SplitMix64(Rand.Fnv1a(seed) ^ (ulong)step);
        foreach (int i in eligible.OrderBy(i => Rand.SplitMix64(stepHash ^ (ulong)i)).Take(count))
        {
            runes[i] = TofuOf(widthOf(runes[i]));
        }
        var garbled = new StringBuilder(text.Length);
        foreach (Rune rune in runes)
        {
            garbled.Append(rune.ToString());
        }
        return garbled.ToString();
    }

    /// <summary>
    /// Returns the indices of the letters and digits that may be garbled, which are those outside BBCode tags.
    /// </summary>
    private static int[] Eligible(Rune[] runes)
    {
        var eligible = new List<int>();
        bool inTag = false;
        for (int i = 0; i < runes.Length; i++)
        {
            Rune rune = runes[i];
            // Tags such as [color=red] are skipped, so that garbling can't break them.
            if (inTag)
            {
                inTag = rune.Value != ']';
            }
            else if (rune.Value == '[')
            {
                inTag = true;
            }
            else if (Rune.IsLetterOrDigit(rune))
            {
                eligible.Add(i);
            }
        }
        return [.. eligible];
    }
}
