using System.IO;

using BodyCheck.Core;

using GdUnit4;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
public class FeaturesTest
{
    /// <summary>
    /// The features the file names are set, and the rest keep their defaults. So the result equals a Features with only
    /// those two set.
    /// </summary>
    [TestCase]
    public void Reads_only_the_features_it_names()
    {
        // The file has a comment and a trailing comma, and both are allowed, as in the game's other JSON files.
        Features features = Features.Read("test.jsonc", """
            {
                // A stronger jump.
                "PlayerJumpSpeed": 15,
                "PlayerSpawnMotion": "WithPlayer",
            }
            """);

        AssertThat(features).IsEqual(
            new Features { PlayerJumpSpeed = 15, PlayerSpawnMotion = SpawnMotion.WithPlayer });
    }

    /// <summary>
    /// Each JSON text is not a valid features file, for one of these reasons: a name that is misspelled or in the wrong
    /// case, a value of the wrong type, a number for an enum, unfinished JSON, or null. Each error starts with the
    /// file's path.
    /// </summary>
    [TestCase("""{ "PlayerJumpSped": 15 }""")]
    [TestCase("""{ "playerJumpSpeed": 15 }""")]
    [TestCase("""{ "PlayerJumpSpeed": "high" }""")]
    [TestCase("""{ "PlayerJumpSpeed": null }""")]
    [TestCase("""{ "PlayerSpawnMotion": 1 }""")]
    [TestCase("""{ "PlayerJumpSpeed": 15 """)]
    [TestCase("null")]
    public void Rejects_what_is_not_a_configuration(string json)
    {
        var e = Thrown<InvalidDataException>(() => Features.Read("test.jsonc", json));
        AssertThat(e.Message).StartsWith("test.jsonc: ");
    }
}
