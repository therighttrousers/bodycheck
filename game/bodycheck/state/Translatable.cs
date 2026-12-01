using Godot;

namespace BodyCheck.State;

/// <summary>
/// Marks and translates the text that the game shows. Use <see cref="Mark"/> for text that stays untranslated where it
/// is kept, such as a kind's name, and translate it where it is shown. Use <see cref="Translate"/> directly on a
/// literal where it is shown. Use the same context in both, so the translation is found.
/// </summary>
/// <remarks>
/// Godot's translation template generator doesn't read C#, so write each text as a literal inside a call to
/// <see cref="Mark"/> or <see cref="Translate"/>, so that a future translation parser plugin for C# can find it. Put a
/// comment that starts with <c>TRANSLATORS:</c> just before the call to tell translators what they need to know, such
/// as what a placeholder means.
/// </remarks>
public static class Translatable
{
    /// <summary>
    /// Returns <paramref name="text"/> unchanged, and marks it in <paramref name="context"/> for the translation tools.
    /// It works like gettext's <c>N_()</c>: it is for text that stays untranslated where it is kept, and is translated
    /// where it is shown with <see cref="Translate"/>, using the same context. The context says what the text is, so
    /// that the same English word in two roles can be translated differently.
    /// </summary>
    public static string Mark(string text, string context) => text;

    /// <summary>
    /// Returns the translation of <paramref name="text"/> in <paramref name="context"/>, in the current locale, or
    /// <paramref name="text"/> if there is none. Use named placeholders, such as <c>{kind} {serial}</c>, for parts that
    /// are filled in after translating, so that translators can reorder them. The context means what it does for
    /// <see cref="Mark"/>.
    /// </summary>
    public static string Translate(string text, string context) => TranslationServer.Translate(text, context).ToString();
}
