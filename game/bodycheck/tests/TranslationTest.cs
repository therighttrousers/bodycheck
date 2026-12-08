using System.Linq;
using System.Text;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>Tests the translations in the project's settings against what the menus require of them.</summary>
[TestSuite]
[RequireGodotRuntime]
public class TranslationTest
{
    /// <summary>The language menu lists each locale by the name that its translations give it.</summary>
    [TestCase]
    public void Every_locale_names_its_own_language()
    {
        foreach (string locale in TranslationServer.GetLoadedLocales())
        {
            AssertThat(TranslationServer.FindTranslations(locale, exact: true)
                    .Any(translation => translation.GetMessage("English", "language name").ToString() != ""))
                .OverrideFailureMessage($"No translation for {locale} names its language.")
                .IsTrue();
        }
    }

    /// <summary>
    /// The menus' font is imported without system fallback, so a glyph that the locale's font lacks would be drawn as
    /// nothing at all.
    /// </summary>
    [TestCase]
    public void The_menu_font_has_every_glyph_of_its_locales_translations()
    {
        string original = TranslationServer.GetLocale();
        try
        {
            foreach (string locale in TranslationServer.GetLoadedLocales())
            {
                // Setting the locale reloads the theme's font from the locale's remap, if it has one.
                TranslationServer.SetLocale(locale);
                Font font = GD.Load<Theme>("res://assets/menus/menu_theme.tres").DefaultFont;
                string[] missing = TranslationServer.FindTranslations(locale, exact: true)
                    .SelectMany(translation => translation.GetTranslatedMessageList())
                    .SelectMany(message => message.EnumerateRunes())
                    .Where(rune => !Rune.IsWhiteSpace(rune) && !font.HasChar(rune.Value))
                    .Select(rune => rune.ToString())
                    .Distinct()
                    .ToArray();
                AssertThat(missing).OverrideFailureMessage($"The menu font for {locale} lacks {string.Concat(missing)}.")
                    .IsEmpty();
            }
        }
        finally
        {
            TranslationServer.SetLocale(original);
        }
    }
}
