using System.IO;

namespace BodyCheck.Content;

/// <summary>Reads the text of files in the project's resources that Godot doesn't import.</summary>
internal static class ContentFile
{
    /// <summary>Returns the text of the file at <paramref name="path"/>, a <c>res://</c> path.</summary>
    /// <exception cref="IOException">The file can't be opened.</exception>
    public static string ReadText(string path)
    {
        using Godot.FileAccess file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read)
            ?? throw new IOException($"Can't open {path}: {Godot.FileAccess.GetOpenError()}.");
        return file.GetAsText();
    }
}
