using System.Text.Json.Serialization;

namespace BodyCheck.Core;

/// <summary>
/// Converts an enum to and from its name in JSON, and rejects integers. Apply it to an enum with
/// <c>[JsonConverter(typeof(StrictEnumConverter&lt;TEnum&gt;))]</c>, so that a game file must name the value.
/// </summary>
public sealed class StrictEnumConverter<TEnum>() : JsonStringEnumConverter<TEnum>(allowIntegerValues: false)
    where TEnum : struct, Enum;
