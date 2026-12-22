using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using BodyCheck.Core.Levels;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Content;

/// <summary>
/// The worlds in the game's levels file, in its order, one of which is current. Call <see cref="Read"/> before using
/// it, and again to pick up edits to the file. Until the file has been read without error, the only world is an empty
/// room, so there is always a world to play.
/// </summary>
public sealed class WorldList
{
    /// <summary>The LDtk file that contains every world.</summary>
    private const string LevelsPath = "res://levels/main.ldtk";

    private IReadOnlyList<World> _worlds = [new World(TestRoomLibrary.EmptyFrame(20, 15))];
    private int _index;

    /// <summary>The current world, which is the first until another is selected.</summary>
    public World Current => _worlds[_index];

    /// <summary>The error from the last read of the levels file, or null if it read without error.</summary>
    public string? Error { get; private set; }

    /// <summary>
    /// Reads the levels file. The current world is found again by name, and the first is current if its name is gone.
    /// If the file can't be read, <see cref="Error"/> is set and logged, and the worlds stay as they were, so that a
    /// mistake made while editing a level leaves the game playable.
    /// </summary>
    public void Read()
    {
        string name = Current.Name;
        try
        {
            _worlds = LdtkReader.ReadWorlds(LevelsPath, ContentFile.ReadText);
            Error = null;
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            GD.PushError(e.Message);
            Error = e.Message;
        }
        Select(name);
    }

    /// <summary>
    /// Makes the world named <paramref name="name"/> current, ignoring case, or the first if there is none of that
    /// name.
    /// </summary>
    /// <returns>The world that is now current.</returns>
    public World Select(string? name)
    {
        _index = Math.Max(
            _worlds.ToList().FindIndex(world => world.Name.Equals(name, StringComparison.OrdinalIgnoreCase)), 0);
        return Current;
    }

    /// <summary>
    /// Makes the world <paramref name="count"/> places after the current one current, wrapping around the list.
    /// </summary>
    /// <param name="count">The number of worlds to move. It may be negative.</param>
    /// <returns>The world that is now current.</returns>
    public World Step(int count)
    {
        _index = Mathf.PosMod(_index + count, _worlds.Count);
        return Current;
    }
}
