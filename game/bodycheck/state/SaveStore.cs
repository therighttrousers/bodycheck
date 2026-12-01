using System;
using System.IO;
using System.Text.Json;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// Reads and writes saves in <paramref name="directory"/>. Each slot is the file <c>{slot}.json</c> in that directory.
/// The directory can be a Godot path, such as <see cref="GameDirectory"/>, or an operating-system path.
/// </summary>
public sealed class SaveStore(string directory)
{
    /// <summary>The Godot path of the directory that the game saves to.</summary>
    public const string GameDirectory = "user://saves";

    /// <summary>The slot that the game saves to and loads from.</summary>
    public const string DefaultSlot = "default";

    /// <summary>Gets the operating system's path of the file for <paramref name="slot"/>.</summary>
    private string PathOf(string slot) => Path.Combine(ProjectSettings.GlobalizePath(directory), slot + ".json");

    /// <summary>
    /// Loads the save in <paramref name="slot"/>, or returns null if there is none. Throws
    /// <see cref="InvalidDataException"/> if the file isn't a readable save of <see cref="SaveData.CurrentVersion"/>.
    /// Such a file is moved aside to <c>{slot}.bad.json</c>, so that it is kept and the slot is left empty. The
    /// exception's message names the file and where it went.
    /// </summary>
    public SaveData? Load(string slot)
    {
        string path = PathOf(slot);
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            SaveData save = JsonSerializer.Deserialize(File.ReadAllText(path), SaveJson.Info)
                ?? throw new InvalidDataException("The file holds null.");
            // Saves from other versions are not converted, so they are treated as unreadable.
            return save.Version == SaveData.CurrentVersion
                ? save
                : throw new InvalidDataException($"It is version {save.Version}, not {SaveData.CurrentVersion}.");
        }
        // Catch only read and data errors, so that a save the game can't read is moved aside, and other errors still
        // throw.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            string aside = Path.ChangeExtension(path, ".bad.json");
            File.Move(path, aside, overwrite: true);
            throw new InvalidDataException($"{path} isn't a save the game reads, so it is kept as {aside}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Writes <paramref name="save"/> to <paramref name="slot"/>, replacing any save there. It writes a temporary file
    /// first, so that a failed write leaves the earlier save in place.
    /// </summary>
    /// <exception cref="IOException">Thrown if the file can't be written.</exception>
    public void Save(string slot, SaveData save)
    {
        string path = PathOf(slot);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(save, SaveJson.Info));
        File.Move(temporary, path, overwrite: true);
    }
}
