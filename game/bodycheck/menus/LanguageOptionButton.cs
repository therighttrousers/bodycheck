using System.Linq;

using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A menu of the languages that the game is translated into, which sets the game's locale. Its first entry follows the
/// operating system's language. Then it lists English, the language of the game's text, and the locale of each
/// translation in the project's settings, each by its own name. It shows the choice each time it is shown. The locale is
/// the engine's own, and it is saved in the <see cref="UserState"/> unless it follows the operating system.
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

    /// <summary>The index of the entry that follows the operating system's language. The languages come after it.</summary>
    private const int SystemIndex = 0;

    private const int FirstLanguageIndex = SystemIndex + 1;

    private string[] _locales = [];

    public override void _Ready()
    {
        // Each language is listed by its own name, which must not be translated into the current language.
        AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _locales = [SourceLocale, .. TranslationServer.GetLoadedLocales().Except([SourceLocale]).Order()];
        Clear();
        AddItem(SystemLabel());
        foreach (string locale in _locales)
        {
            AddItem(LanguageName(locale));
        }
        // Godot closes a pop-up when the window behind it regains the focus, such as on a click outside the pop-up. But the
        // menu is in a SubViewport, which isn't a Window, so the list only loses the focus. Hiding it is deferred, as
        // Godot's own closing is, because the viewport is still changing the focus.
        PopupMenu list = GetPopup();
        list.FocusExited += () => list.CallDeferred(Window.MethodName.Hide);
        ItemSelected += index => ChooseLanguage((int)index);
        VisibilityChanged += ShowLocale;
        ShowLocale();
    }

    private void ChooseLanguage(int index)
    {
        bool chosen = index != SystemIndex;
        TranslationServer.SetLocale(chosen ? _locales[index - FirstLanguageIndex] : OS.GetLocale());
        UserState.Current.LanguageChosen = chosen;
        UserState.Current.RequestSave();
        // The first entry's label is translated, so it follows the new locale.
        ShowLocale();
    }

    /// <summary>
    /// Returns the label of the entry that follows the operating system's language, in the current locale. It names the
    /// language that the game then uses.
    /// </summary>
    private string SystemLabel() =>
        // TRANSLATORS: The choice that follows the operating system's language. {language} is that language's own name.
        Translatable.Translate("System ({language})", "language option")
            .Replace("{language}", LanguageName(_locales[BestMatch(OS.GetLocale())]));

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
    /// Selects the first entry if the game follows the operating system's language, and otherwise the language that best
    /// matches the locale, without setting the locale again.
    /// </summary>
    private void ShowLocale()
    {
        SetItemText(SystemIndex, SystemLabel());
        Select(UserState.Current.LanguageChosen
            ? FirstLanguageIndex + BestMatch(TranslationServer.GetLocale())
            : SystemIndex);
    }

    /// <summary>
    /// Returns the index in <see cref="_locales"/> of the one that best matches <paramref name="locale"/>. It is
    /// English if none matches, because untranslated text is shown in English.
    /// </summary>
    private int BestMatch(string locale) =>
        // MaxBy returns the first of equal scores, which is English.
        Enumerable.Range(0, _locales.Length).MaxBy(i => TranslationServer.CompareLocales(locale, _locales[i]));
}
