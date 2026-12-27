using System.Text.Json;
using System.Text.Json.Serialization;

using BodyCheck.Core.WorldData;

namespace BodyCheck.Core.Levels;

// Maps LDtk's JSON, documented at https://ldtk.io/json/. Every property here is required, so a missing one is an error.
// Properties that aren't declared here are skipped. An enum is read from its name only, never its number, and a string
// that isn't one of its names is an error.

/// <summary>
/// The parts of an LDtk project file that <see cref="LdtkReader"/> reads. The project must have multi-worlds on, so its
/// levels are in its worlds.
/// </summary>
internal sealed record LdtkProject
{
    /// <summary>The LDtk file format version, such as <c>1.5.3</c>.</summary>
    public required string JsonVersion { get; init; }

    /// <summary>The levels outside any world. This is empty, since the reader requires multi-worlds to be on.</summary>
    public required JsonElement[] Levels { get; init; }

    /// <summary>
    /// The worlds in the project. The reader makes one <see cref="World"/> from each. This is empty when multi-worlds
    /// is off, and the reader rejects such a project.
    /// </summary>
    public required LdtkWorld[] Worlds { get; init; }
}

/// <summary>A world in an LDtk project. Its levels become the rooms of one <see cref="World"/>.</summary>
internal sealed record LdtkWorld
{
    /// <summary>The world's name. It becomes the <see cref="World.Name"/>.</summary>
    public required string Identifier { get; init; }
    /// <summary>The world's levels, each of which becomes a room.</summary>
    public required LdtkLevel[] Levels { get; init; }
}

/// <summary>
/// A level in an LDtk project. The reader makes one <see cref="Room"/> from each. A level saved in its own file appears
/// in the project with a path and no layers. The level's own file, a <c>.ldtkl</c> file, contains the whole level with
/// its layers, and the reader reads the level from there.
/// </summary>
internal sealed record LdtkLevel
{
    /// <summary>The level's name, which becomes the room's name.</summary>
    public required string Identifier { get; init; }
    /// <summary>The level's width in pixels. It must be a positive whole number of tiles.</summary>
    public required int PxWid { get; init; }
    /// <summary>The level's height in pixels. It must be a positive whole number of tiles.</summary>
    public required int PxHei { get; init; }

    /// <summary>The left edge of the level in LDtk's world, in pixels. It must be a whole number of tiles.</summary>
    public required int WorldX { get; init; }

    /// <summary>
    /// The top edge of the level in LDtk's world, in pixels. LDtk's y runs down. It must be a whole number of tiles.
    /// </summary>
    public required int WorldY { get; init; }

    /// <summary>The level's depth in LDtk's world. It must be 0, since rooms have no depth.</summary>
    public required int WorldDepth { get; init; }

    /// <summary>
    /// The path of the level's own file, relative to the project's folder. Null when the level is in the project file.
    /// </summary>
    public required string? ExternalRelPath { get; init; }
    /// <summary>
    /// The level's layers. Null when LDtk saves them in the level's own file, which the reader reads instead.
    /// </summary>
    public required LdtkLayerInstance[]? LayerInstances { get; init; }
    /// <summary>The level's custom fields, which the reader reads by name.</summary>
    public required LdtkFieldInstance[] FieldInstances { get; init; }
}

/// <summary>
/// A layer in a level. The reader checks that each layer is a grid of tiles that covers the level exactly.
/// </summary>
internal sealed record LdtkLayerInstance
{
    /// <summary>The layer's name. The reader matches it against <see cref="LdtkLayerName"/>.</summary>
    [JsonPropertyName("__identifier")]
    public required LdtkLayerName Identifier { get; init; }

    /// <summary>The kind of layer, such as an IntGrid layer.</summary>
    [JsonPropertyName("__type")]
    public required LdtkLayerType Type { get; init; }

    /// <summary>The layer's width in cells.</summary>
    [JsonPropertyName("__cWid")]
    public required int CWid { get; init; }

    /// <summary>The layer's height in cells.</summary>
    [JsonPropertyName("__cHei")]
    public required int CHei { get; init; }

    /// <summary>The size of a cell in pixels.</summary>
    [JsonPropertyName("__gridSize")]
    public required int GridSize { get; init; }

    /// <summary>The layer's horizontal offset in pixels. It must be 0.</summary>
    [JsonPropertyName("__pxTotalOffsetX")]
    public required int PxTotalOffsetX { get; init; }

    /// <summary>The layer's vertical offset in pixels. It must be 0.</summary>
    [JsonPropertyName("__pxTotalOffsetY")]
    public required int PxTotalOffsetY { get; init; }

    /// <summary>
    /// The cell values of an IntGrid layer, row by row from the top row. 0 means an empty cell. The array is empty in
    /// layers that aren't IntGrid layers.
    /// </summary>
    public required int[] IntGridCsv { get; init; }

    /// <summary>The entities in an Entities layer. The array is empty in layers that aren't Entities layers.</summary>
    public required LdtkEntityInstance[] EntityInstances { get; init; }
}

/// <summary>An entity placed in an Entities layer. The reader makes one <see cref="EntityConfig"/> from each.</summary>
internal sealed record LdtkEntityInstance
{
    /// <summary>
    /// The entity's name. The reader matches it against <see cref="LdtkEntityName"/> to choose the kind.
    /// </summary>
    [JsonPropertyName("__identifier")]
    public required LdtkEntityName Identifier { get; init; }

    /// <summary>
    /// The position of <see cref="Px"/> in the entity's box in LDtk, as <c>[x, y]</c> fractions of the box's width and
    /// height from its top left. It must have exactly two elements.
    /// </summary>
    [JsonPropertyName("__pivot")]
    public required float[] Pivot { get; init; }

    /// <summary>The pivot point's position in pixels, from the level's top left. LDtk's y runs down.</summary>
    public required int[] Px { get; init; }

    /// <summary>The width in pixels of the entity's box in LDtk.</summary>
    public required int Width { get; init; }

    /// <summary>The height in pixels of the entity's box in LDtk.</summary>
    public required int Height { get; init; }

    /// <summary>
    /// The entity's colour in LDtk, as a hex string. The reader uses it as the <see cref="EntityPlacement.MapColor"/>.
    /// </summary>
    [JsonPropertyName("__smartColor")]
    public required string SmartColor { get; init; }

    /// <summary>
    /// The entity's iid, unique in the project. The reader uses it as the <see cref="EntityConfig.Id"/>, and references
    /// to the entity use it. LDtk keeps an iid the same when the entity moves and when other levels change, so saved
    /// game state, keyed by it, survives edits to the levels.
    /// </summary>
    public required string Iid { get; init; }

    /// <summary>The entity's custom fields, which the reader reads by name.</summary>
    public required LdtkFieldInstance[] FieldInstances { get; init; }
}

/// <summary>
/// A custom field of a level or an entity. The reader deserializes each value as the type that field needs.
/// </summary>
internal sealed record LdtkFieldInstance
{
    /// <summary>The field's name.</summary>
    [JsonPropertyName("__identifier")]
    public required string Identifier { get; init; }

    /// <summary>
    /// The field's value, as raw JSON. Its shape depends on the field's type. It is JSON null when the field has no
    /// value. <c>Fields.Read</c> rejects a null value, and <c>Fields.ReadOrNull</c> allows one.
    /// </summary>
    [JsonPropertyName("__value")]
    public required JsonElement Value { get; init; }
}

/// <summary>The value of a Point field: a grid cell in a level, counted from the level's top left.</summary>
internal sealed record LdtkPoint
{
    /// <summary>The cell's column.</summary>
    public required int Cx { get; init; }
    /// <summary>The cell's row, counted from the top.</summary>
    public required int Cy { get; init; }
}

/// <summary>A reference to another entity. The world rejects a reference to an entity that isn't in it.</summary>
internal sealed record LdtkEntityRef
{
    /// <summary>
    /// The <see cref="LdtkEntityInstance.Iid"/> of the referenced entity. LDtk also writes the iids of the entity's
    /// layer, level and world. The reader doesn't read them, because an entity's iid is unique in the project.
    /// </summary>
    public required string EntityIid { get; init; }
}

/// <summary>
/// The layer types that LDtk writes. The enum lists the types the reader doesn't use, so that a layer of such a type
/// parses, and the reader then rejects its level with its own error.
/// </summary>
[JsonConverter(typeof(StrictEnumConverter<LdtkLayerType>))]
internal enum LdtkLayerType
{
    IntGrid,
    Entities,
    Tiles,
    AutoLayer,
}

/// <summary>
/// The layer names the reader accepts. Each level needs one layer of each of these, and a layer with any other name
/// fails to read.
/// </summary>
[JsonConverter(typeof(StrictEnumConverter<LdtkLayerName>))]
internal enum LdtkLayerName
{
    Control,
    Entities,
    CameraBoundary,
    BackgroundExceptions,
    SolidGeometry,
}

/// <summary>
/// The entity names the reader accepts. Adding an entity to LDtk needs an entry here and a case in
/// <see cref="LdtkReader.ReadEntity"/>.
/// </summary>
[JsonConverter(typeof(StrictEnumConverter<LdtkEntityName>))]
internal enum LdtkEntityName
{
    PlayerStart,
    RobotBasic,
    Platform,
    Block,
    VerticalDoor,
    Lampfly,
    WideLamp,
    SystemConsole,
    ComputerConsole,
    Chest,
    ScragglyTree1,
    ScragglyTree2,
    EvergreenTree1,
    PowerCellDock,
    SavePoint,
    HazardRespawn,
    Trigger,
    Sequence,
    Fanout,
    Once,
    Dialogue,
    Script,
}

// The System.Text.Json source generator writes the reading code at compile time. The types after LdtkLevel are the
// types of field values in levels and entities. Add a new field value type to this context, or the reader can't
// deserialize it.
// Properties without a JsonPropertyName use LDtk's camelCase names. Null is rejected where the type doesn't allow it.
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    // Converters for the enums defined outside this file.
    Converters = [typeof(StrictEnumConverter<TriggerAction>), typeof(StrictEnumConverter<TriggerFiredBy>),
        typeof(StrictEnumConverter<RoomEnvironment>), typeof(StrictEnumConverter<Area>)])]
[JsonSerializable(typeof(LdtkProject))]
[JsonSerializable(typeof(LdtkLevel))]
[JsonSerializable(typeof(LdtkPoint))]
[JsonSerializable(typeof(LdtkEntityRef))]
[JsonSerializable(typeof(LdtkEntityRef[]))]
[JsonSerializable(typeof(TriggerAction))]
[JsonSerializable(typeof(TriggerAction[]))]
[JsonSerializable(typeof(TriggerFiredBy))]
[JsonSerializable(typeof(RoomEnvironment))]
[JsonSerializable(typeof(Area))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(float))]
[JsonSerializable(typeof(string))]
internal sealed partial class LdtkJsonContext : JsonSerializerContext;
