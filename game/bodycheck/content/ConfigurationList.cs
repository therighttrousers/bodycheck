using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using BodyCheck.Core;

using Godot;

namespace BodyCheck.Content;

/// <summary>
/// The game's configurations, one of which is current and sets the <see cref="Features"/>. The first is the defaults,
/// which has no file, and the rest are the files in the configurations directory, in alphabetical order. Call
/// <see cref="ReadNames"/> to find the files, then <see cref="Switch"/> to put one into effect.
/// </summary>
public sealed class ConfigurationList
{
    /// <summary>The directory that contains the configuration files.</summary>
    private const string Directory = "res://configurations";
    private const string Extension = ".jsonc";
    /// <summary>The configuration that is always present, and that uses the built-in features.</summary>
    private const string Defaults = "defaults";

    /// <summary>The names of the configurations, which are their file names without the extension.</summary>
    private IReadOnlyList<string> _names = [Defaults];
    private int _index;

    /// <summary>The name of the current configuration.</summary>
    public string Current => _names[_index];

    /// <summary>The error from the last switch, or null if it succeeded.</summary>
    public string? Error { get; private set; }

    /// <summary>
    /// Lists the configuration files again. The current configuration is found again by name, and the defaults are
    /// current if its name is gone. The features don't change until the next <see cref="Switch"/>.
    /// </summary>
    public void ReadNames()
    {
        string name = Current;
        _names =
        [
            Defaults,
            .. DirAccess.GetFilesAt(Directory)
                .Where(file => file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                .Select(file => file[..^Extension.Length])
                .Order(StringComparer.OrdinalIgnoreCase),
        ];
        _index = IndexOf(name);
    }

    /// <summary>
    /// Reads the configuration named <paramref name="name"/>, ignoring case, makes it current and sets the
    /// <see cref="Features"/> from it. If there is none of that name, it switches to the defaults. If the file can't be
    /// read, <see cref="Error"/> is set and logged, and the current configuration and the features stay as they were.
    /// </summary>
    public void Switch(string? name) => SwitchTo(IndexOf(name));

    /// <summary>
    /// Switches, as <see cref="Switch"/> does, to the configuration <paramref name="count"/> places after the current
    /// one, wrapping around the list.
    /// </summary>
    /// <param name="count">The number of configurations to move. It may be negative.</param>
    public void Step(int count) => SwitchTo(Mathf.PosMod(_index + count, _names.Count));

    private void SwitchTo(int index)
    {
        string path = $"{Directory}/{_names[index]}{Extension}";
        try
        {
            Features.Set(index == 0 ? new Features() : Features.Read(path, ContentFile.ReadText(path)));
            _index = index;
            Error = null;
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            GD.PushError(e.Message);
            Error = e.Message;
        }
    }

    /// <summary>Returns the index of the configuration named <paramref name="name"/>, or of the defaults.</summary>
    private int IndexOf(string? name) =>
        Math.Max(_names.ToList().FindIndex(other => other.Equals(name, StringComparison.OrdinalIgnoreCase)), 0);
}
