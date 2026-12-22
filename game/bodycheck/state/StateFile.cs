using System;
using System.IO;
using System.Security;
using System.Text.Json;

namespace BodyCheck.State;

/// <summary>
/// Reads and writes the JSON files that contain the player's data, so that neither a crash nor a file that the game
/// can't read loses any. Paths are the operating system's, not Godot's.
/// </summary>
internal static class StateFile
{
    /// <summary>
    /// Reads the file at <paramref name="path"/> with <paramref name="parse"/>, or returns null if there is no file. A
    /// file that can't be read is moved aside, with the extension <c>.bad.json</c>, so that the next write doesn't
    /// replace it.
    /// </summary>
    /// <param name="path">The file to read.</param>
    /// <param name="description">What the file should be, for the error message, such as "a save the game reads".</param>
    /// <param name="parse">
    /// Converts the file's text to its content. It should throw a <see cref="JsonException"/> or an
    /// <see cref="InvalidDataException"/> if the text isn't valid.
    /// </param>
    /// <exception cref="StateFileException">
    /// Thrown if the file can't be read. The message states where the file went, or that it couldn't be moved, in which
    /// case it is still at <paramref name="path"/>.
    /// </exception>
    public static T? Read<T>(string path, string description, Func<string, T> parse) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            return parse(File.ReadAllText(path));
        }
        // Catch only read and data errors, so that a file the game can't read is moved aside, and other errors still
        // throw.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            string aside = Path.ChangeExtension(path, ".bad.json");
            try
            {
                File.Move(path, aside, overwrite: true);
            }
            catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException)
            {
                throw new StateFileException(
                    $"{path} isn't {description} ({e.Message}), and it can't be moved to {aside}: {moveError.Message}", e);
            }
            throw new StateFileException($"{path} isn't {description}, so it is kept as {aside}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Writes <paramref name="text"/> to the file at <paramref name="path"/>, replacing any file there, and creates its
    /// directory if there is none. A failed write leaves the earlier file in place.
    /// </summary>
    /// <exception cref="StateFileException">Thrown if the file can't be written.</exception>
    public static void Write(string path, string text)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new StateFileException($"Save data could not be written to {path}: {e.Message}", e);
        }
    }
}
