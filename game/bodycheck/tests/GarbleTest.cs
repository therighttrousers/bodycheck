using System.Linq;
using System.Text;

using BodyCheck.Dialogue;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
public class GarbleTest
{
    /// <summary>
    /// A line with a colour tag. Its 20 letters and digits are the ones garble can replace: Bring, us, 5, batteries and
    /// now. The letters in the tag are inside brackets, so they are not counted.
    /// </summary>
    private const string Line = "[color=red]Bring[/color] us 5 batteries, now.";
    /// <summary>The width that these tests give every letter, except where they test widths.</summary>
    private const int Width = 6;
    /// <summary>The tofu of <see cref="Width"/>, for finding the garbled glyphs in a string.</summary>
    private static readonly Rune Tofu = Garble.TofuOf(Width);
    private static readonly string TofuText = Tofu.ToString();

    private static string Apply(string text, float fraction, string seed, int step) =>
        Garble.Apply(text, fraction, seed, step, _ => Width);

    [TestCase]
    public void Replaces_the_fraction_of_letters_and_digits_one_codepoint_for_one()
    {
        string garbled = Apply(Line, 0.5f, "seed", 0);

        // Half of the 20 letters and digits.
        AssertThat(garbled.EnumerateRunes().Count(r => r == Tofu)).IsEqual(10);
        AssertThat(garbled.EnumerateRunes().Count()).IsEqual(Line.EnumerateRunes().Count());
        // Show the glyphs as underscores, so the tags, spaces and punctuation can be checked.
        string kept = garbled.Replace(TofuText, "_");
        AssertThat(kept).StartsWith("[color=red]");
        AssertThat(kept).Contains("[/color] ");
        AssertThat(kept).EndsWith(".");
        AssertThat(kept.Count(c => c == ' ')).IsEqual(Line.Count(c => c == ' '));
        AssertThat(kept).Contains(",");
    }

    [TestCase]
    public void Replaces_each_letter_with_a_tofu_of_its_width()
    {
        string garbled = Garble.Apply("lM, l", 1, "seed", 0, rune => rune.Value == 'l' ? 4 : 8);

        AssertThat(garbled).IsEqual($"{Garble.TofuOf(4)}{Garble.TofuOf(8)}, {Garble.TofuOf(4)}");
    }

    [TestCase]
    public void Garbles_only_lines_with_a_garble_tag_and_rejects_one_that_is_not_a_fraction()
    {
        AssertThat(Garble.FractionOf([])).IsEqual(0);
        AssertThat(Garble.FractionOf(["voice=res://a.ogg"])).IsEqual(0);
        AssertThat(Garble.FractionOf(["voice=res://a.ogg", "garble=0.25"])).IsEqual(0.25f);
        // Tags that are not one number from 0 to 1, or that appear twice.
        string[][] bad = [["garble"], ["garble="], ["garble=lots"], ["garble=1.5"], ["garble=0.1", "garble=0.2"]];
        foreach (string[] tags in bad)
        {
            AssertThrown(() => Garble.FractionOf(tags)).IsInstanceOf<System.FormatException>();
        }
    }

    /// <summary>
    /// A seed gives the same garble each time, and another seed gives a different one. A larger fraction garbles every
    /// glyph that a smaller one does, and a fraction of 0 leaves the line as it is.
    /// </summary>
    [TestCase]
    public void Garbles_the_same_way_every_time_and_more_garble_garbles_the_same_glyphs_and_more()
    {
        string less = Apply(Line, 0.25f, "seed", 0);
        string more = Apply(Line, 0.5f, "seed", 0);

        AssertThat(Apply(Line, 0.25f, "seed", 0)).IsEqual(less);
        AssertThat(Apply(Line, 0.25f, "other seed", 0)).IsNotEqual(less);
        AssertThat(Apply(Line, 0, "seed", 0)).IsEqual(Line);
        string[] lessRunes = [.. less.EnumerateRunes().Select(r => r.ToString())];
        string[] moreRunes = [.. more.EnumerateRunes().Select(r => r.ToString())];
        for (int i = 0; i < lessRunes.Length; i++)
        {
            if (lessRunes[i] == TofuText)
            {
                AssertThat(moreRunes[i]).IsEqual(TofuText);
            }
        }
    }

    /// <summary>
    /// A step changes which glyphs are garbled, but not how many. The same step always gives the same result.
    /// </summary>
    [TestCase]
    public void Shifts_which_glyphs_are_garbled_but_not_how_many_from_step_to_step()
    {
        string first = Apply(Line, 0.5f, "seed", 0);
        string second = Apply(Line, 0.5f, "seed", 1);

        AssertThat(second).IsNotEqual(first);
        AssertThat(second.EnumerateRunes().Count(r => r == Tofu)).IsEqual(10);
        AssertThat(Apply(Line, 0.5f, "seed", 1)).IsEqual(second);
    }
}
