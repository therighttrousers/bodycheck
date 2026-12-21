using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// Reads and writes saves in <paramref name="directory"/>. A slot is a number, and its save is the file
/// <c>game-NN.json</c> in that directory, where <c>NN</c> is the slot in two digits. The directory can be a Godot path,
/// such as <see cref="GameDirectory"/>, or an operating-system path.
/// </summary>
public sealed class SaveStore(string directory)
{
    /// <summary>The Godot path of the directory that the game saves to.</summary>
    public const string GameDirectory = "user://saves";

    /// <summary>The lowest-numbered slot that the game can save to and load from.</summary>
    public const int FirstSlot = 0;

    /// <summary>The fewest slots that the file select menu shows, whether or not they contain saves.</summary>
    public const int MinSlotCount = 4;

    /// <summary>The most slots there can be: those that two digits can number.</summary>
    public const int MaxSlotCount = 100;

    /// <summary>Gets the operating system's path of the file for <paramref name="slot"/>.</summary>
    private string GameFilePath(int slot) =>
        Path.Combine(ProjectSettings.GlobalizePath(directory), $"game-{slot:D2}.json");

    private static readonly Regex GameFileRegex = new(@"^game-(?<slot>\d\d)\.json$", RegexOptions.Compiled);

    /// <summary>
    /// Gets which slots contain a save, indexed by slot. The array ends at the highest slot that contains a save, so it
    /// is empty if there are no saves, including when the directory doesn't exist yet.
    /// </summary>
    public bool[] GetGameSaveSlots()
    {
        string globalDirectory = ProjectSettings.GlobalizePath(directory);
        if (!Directory.Exists(globalDirectory))
        {
            return [];
        }
        int[] slotsUsed = [
            ..Directory.EnumerateFiles(globalDirectory, "game-*.json")
                .Select(filePath => GameFileRegex.Match(Path.GetFileName(filePath)))
                .Where(m => m.Success)
                .Select(m => int.Parse(m.Groups["slot"].Value))
        ];
        bool[] slotExists = new bool[slotsUsed.DefaultIfEmpty(-1).Max() + 1];
        foreach (var slot in slotsUsed)
        {
            slotExists[slot] = true;
        }
        return slotExists;
    }

    /// <summary>
    /// Loads the save in <paramref name="slot"/>, or returns null if there is none. A file that isn't a readable save of
    /// <see cref="SaveData.CurrentVersion"/> is moved aside to <c>game-NN.bad.json</c>, so that it is kept and the slot
    /// is left empty.
    /// </summary>
    /// <exception cref="SaveStoreException">
    /// Thrown if the file isn't a readable save. The message states where the file went, or that it couldn't be moved,
    /// in which case it is still in the slot.
    /// </exception>
    public SaveData? Load(int slot)
    {
        string path = GameFilePath(slot);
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
            try
            {
                File.Move(path, aside, overwrite: true);
            }
            catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException)
            {
                throw new SaveStoreException(
                    $"{path} isn't a save the game reads ({e.Message}), and it can't be moved to {aside}: {moveError.Message}", e);
            }
            throw new SaveStoreException($"{path} isn't a save the game reads, so it is kept as {aside}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Writes <paramref name="save"/> to <paramref name="slot"/>, replacing any save there. It writes a temporary file
    /// first, so that a failed write leaves the earlier save in place.
    /// </summary>
    /// <exception cref="SaveStoreException">Thrown if the file can't be written.</exception>
    public void Save(int slot, SaveData save)
    {
        string path = GameFilePath(slot);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(save, SaveJson.Info));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new SaveStoreException($"Save data could not be written to {path}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Deletes the file in the given <paramref name="slot"/>. Returns <c>false</c> if the file doesn't exist.
    /// </summary>
    /// <exception cref="SaveStoreException">Thrown if the file can't be deleted.</exception>
    public bool Delete(int slot)
    {
        string path = GameFilePath(slot);
        if (!File.Exists(path))
        {
            return false;
        }
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            throw new SaveStoreException($"Save data could not be deleted from {path}: {e.Message}", e);
        }
        return true;
    }
}
