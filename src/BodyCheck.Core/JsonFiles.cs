using System.Text.Json;
using System.Text.Json.Serialization;

namespace BodyCheck.Core;

/// <summary>
/// The JSON options for the game's files, configurations and saves alike. Reading is strict: a property that the type
/// doesn't have is an error that says where it is, rather than a value quietly lost. Reading is lenient in what is easy
/// to get wrong when editing by hand. Comments and trailing commas are allowed. Names are the properties' own C# names,
/// and enums are read by name only, through <see cref="StrictEnumConverter{TEnum}"/> on each enum.
/// </summary>
public static class JsonFiles
{
    /// <summary>
    /// Returns new options for reading and writing a game file. Each call returns a new instance, so that one caller
    /// can't change another's. Nulls are allowed only where a property allows them, and files are written indented.
    /// Make a source generator's context with these options, or use their resolver.
    /// </summary>
    public static JsonSerializerOptions Options() => new()
    {
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
    };

    /// <summary>
    /// The options for parsing a game file into a <see cref="System.Text.Json.Nodes.JsonNode"/> tree. Comments and
    /// trailing commas are allowed.
    /// </summary>
    public static JsonDocumentOptions DocumentOptions { get; } =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
}
