using System.Linq;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A menu of the languages that the game is translated into, which sets the game's locale. It lists English, the
/// language of the game's text, and the locale of each translation in the project's settings, each by its own name. It
/// shows the locale each time it is shown. The locale is the engine's own, so it lasts until the game quits, and it
/// isn't saved.
/// </summary>
/// <remarks>
/// Each translation must translate <c>English</c> in the context <c>language name</c> into its language's own name, so
/// that the menu can list it.
/// </remarks>
[GlobalClass]
public partial class LanguageOptionButton : OptionButton
{
    /// <summary>The locale of the game's text, which has no translation of its own.</summary>
    private const string SourceLocale = "en";

    private string[] _locales = [];

    public override void _Ready()
    {
        // Each language is listed by its own name, which must not be translated into the current language.
        AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _locales = [SourceLocale, .. TranslationServer.GetLoadedLocales().Except([SourceLocale]).Order()];
        Clear();
        foreach (string locale in _locales)
        {
            AddItem(LanguageName(locale));
        }
        ItemSelected += index => TranslationServer.SetLocale(_locales[index]);
        VisibilityChanged += ShowLocale;
        ShowLocale();
    }

    /// <summary>
    /// Returns the language's own name. A locale's translations may be split over several files, and only one of them
    /// needs to name the language.
    /// </summary>
    private static string LanguageName(string locale) =>
        locale == SourceLocale
            ? "English"
            : TranslationServer.FindTranslations(locale, exact: true)
                .Select(translation => translation.GetMessage("English", "language name").ToString())
                .First(name => name != "");

    /// <summary>
    /// Selects the language that best matches the locale, without setting the locale again. English is selected if
    /// none matches, because untranslated text is shown in English.
    /// </summary>
    private void ShowLocale()
    {
        string current = TranslationServer.GetLocale();
        // MaxBy returns the first of equal scores, which is English.
        int best = Enumerable.Range(0, _locales.Length).MaxBy(i => TranslationServer.CompareLocales(current, _locales[i]));
        Select(best);
    }
}
