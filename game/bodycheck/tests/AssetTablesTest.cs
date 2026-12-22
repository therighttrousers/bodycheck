using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.WorldData;
using BodyCheck.Music;
using BodyCheck.Visuals;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The suite checks the keys of the tables that are resources. A resource saves an enum's value as its number, so a key
/// can be a number that the enum doesn't define.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class AssetTablesTest
{
    /// <summary>An area may be missing, because an area without music is silent.</summary>
    [TestCase]
    public void Each_area_with_music_is_defined()
    {
        var streams = GD.Load<AreaMusic>(AreaMusic.Path).Streams;
        AssertArray(streams.Keys.Except(Enum.GetValues<Area>())).IsEmpty();
        AssertArray(KeysWithoutValue(streams)).IsEmpty();
    }

    [TestCase]
    public void The_tiles_with_scenes_are_all_the_tiles_but_Empty()
    {
        var scenes = GD.Load<TileScenes>(TileScenes.Path).Scenes;
        AssertArray(scenes.Keys).ContainsExactlyInAnyOrder(
            Enum.GetValues<TileIndex>().Except([TileIndex.Empty, TileIndex.Count]));
        AssertArray(KeysWithoutValue(scenes)).IsEmpty();
    }

    [TestCase]
    public void The_environments_with_scenes_are_all_the_environments()
    {
        var scenes = GD.Load<EnvironmentScenes>(EnvironmentScenes.Path).Scenes;
        AssertArray(scenes.Keys).ContainsExactlyInAnyOrder(Enum.GetValues<RoomEnvironment>());
        AssertArray(KeysWithoutValue(scenes)).IsEmpty();
    }

    /// <summary>Returns the keys whose value is empty, as the inspector leaves the value of a new entry.</summary>
    private static IEnumerable<TKey> KeysWithoutValue<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> table) =>
        table.Where(entry => entry.Value is null).Select(entry => entry.Key);
}
