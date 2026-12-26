using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Levels;

/// <summary>
/// Reads the worlds in an LDtk project, so the game can load its levels. The project must have multi-worlds on.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>
/// Levels may be at any whole number of tiles from each other, at depth 0, as long as no two overlap. Space outside
/// every level is empty.
/// </description></item>
/// <item><description>
/// Each level has exactly five layers: <see cref="LdtkLayerName.SolidGeometry"/>, an IntGrid whose values are tile
/// kinds (<see cref="TileIndex"/>); <see cref="LdtkLayerName.BackgroundExceptions"/>, an IntGrid that specifies where
/// the background strip's tiles differ from those: 0 is the same tile, 1 is an empty tile, and any other value is one
/// more than the tile kind; <see cref="LdtkLayerName.CameraBoundary"/>, an IntGrid where 1 is a tile the camera keeps
/// out of view and 0 is one it doesn't; and <see cref="LdtkLayerName.Entities"/> and
/// <see cref="LdtkLayerName.Control"/>, whose entities are read alike. The split only helps the editor show them.
/// </description></item>
/// <item><description>
/// Each entity keeps its iid as its id. Its box gives its place, size and colour, and must be a whole number of tiles.
/// </description></item>
/// <item><description>An entity may have a <c>Name</c>, which no other entity in the project has.</description></item>
/// <item><description>Routes name their targets by iid.</description></item>
/// </list>
/// </remarks>
public static class LdtkReader
{
    /// <summary>
    /// The prefix of the LDtk format versions the reader reads: 1.5 and its patch versions, such as 1.5.3. The reader
    /// rejects other versions, since they may rename or move the fields and names it matches.
    /// </summary>
    private const string JsonVersionPrefix = "1.5.";

    /// <summary>
    /// Reads each world in an LDtk project. Each becomes a <see cref="World"/> named after the LDtk world, with a room
    /// for each level, named after the level. Each world's rooms are placed so that its leftmost edge is at x 0 and its
    /// bottom edge is at y 0, in tiles with y up.
    /// </summary>
    /// <param name="projectPath">
    /// The project's path. It prefixes error messages, and level files are found relative to its folder.
    /// </param>
    /// <param name="readFile">
    /// Returns the text of the file at a path. The reader calls it for the project and for each level file. The game
    /// passes one that reads through Godot's <c>FileAccess</c>, so that <c>res://</c> paths work. Tests pass one that
    /// reads files in memory, or with <c>System.IO.File.ReadAllText</c>.
    /// </param>
    /// <returns>The worlds, in the order the project lists them.</returns>
    /// <remarks>
    /// A named entity's name must be unique across all the project's worlds, not only its own. Dialogue finds entities
    /// by name, and dialogue files belong to the game, not to any one world. So each name must find one entity across
    /// all worlds.
    /// </remarks>
    /// <exception cref="System.IO.InvalidDataException">
    /// The project or one of its levels breaks a rule. The message starts with the path of the file that does.
    /// </exception>
    public static IReadOnlyList<World> ReadWorlds(string projectPath, Func<string, string> readFile)
    {
        LdtkProject project = Parse(projectPath, readFile(projectPath), LdtkJsonContext.Default.LdtkProject);
        if (!project.JsonVersion.StartsWith(JsonVersionPrefix, StringComparison.Ordinal))
        {
            throw Invalid(projectPath, $"JSON version {project.JsonVersion} isn't {JsonVersionPrefix}x.");
        }
        if (project.Worlds.Length == 0)
        {
            throw Invalid(projectPath, "The project doesn't have multi-worlds on.");
        }

        // Level files are named relative to the project's folder, so keep everything up to the last separator.
        string directory = projectPath[..(projectPath.LastIndexOfAny(['/', '\\']) + 1)];
        IReadOnlyList<World> worlds =
            [.. project.Worlds.Select(world => ReadWorld(projectPath, directory, world, readFile))];
        // Names must be unique across worlds, so they're checked once every world is read.
        ValidateNamesAreUnique(projectPath, worlds);
        return worlds;
    }

    /// <summary>
    /// Reads one world. Places its rooms, in tiles with y up, so that the world's left edge is at x 0 and its bottom
    /// edge is at y 0.
    /// </summary>
    private static World ReadWorld(string projectPath, string directory, LdtkWorld world, Func<string, string> readFile)
    {
        string where = $"In world '{world.Identifier}',";
        // Rooms are placed on the tile grid, so each level must be a whole number of tiles and start on it.
        foreach (LdtkLevel level in world.Levels)
        {
            if (level.PxWid <= 0
                || level.PxHei <= 0
                || level.PxWid % Constants.TilePixels != 0
                || level.PxHei % Constants.TilePixels != 0
                || level.WorldX % Constants.TilePixels != 0
                || level.WorldY % Constants.TilePixels != 0
                || level.WorldDepth != 0)
            {
                throw Invalid(projectPath, $"{where} level '{level.Identifier}' isn't a whole number of "
                    + $"{Constants.TilePixels}-pixel tiles in size and from the origin, at depth 0.");
            }
        }
        // DefaultIfEmpty stops Min and Max from throwing for a world with no levels. World rejects such a world.
        int left = world.Levels.Select(level => level.WorldX).DefaultIfEmpty().Min();
        int bottom = world.Levels.Select(level => level.WorldY + level.PxHei).DefaultIfEmpty().Max();

        var rooms = new List<Room>();
        foreach (LdtkLevel level in world.Levels)
        {
            // LDtk's y runs down and the game's runs up, so the origin counts up from the bottom edge.
            var origin = new Vector2I(
                (level.WorldX - left) / Constants.TilePixels,
                (bottom - level.WorldY - level.PxHei) / Constants.TilePixels);
            // A level in its own file has its layers in that file, so the layers are read from there.
            if (level.ExternalRelPath is null)
            {
                rooms.Add(ReadLevel(projectPath, level, origin));
            }
            else
            {
                string levelPath = directory + level.ExternalRelPath;
                LdtkLevel external = Parse(levelPath, readFile(levelPath), LdtkJsonContext.Default.LdtkLevel);
                rooms.Add(ReadLevel(levelPath, external, origin));
            }
        }

        // World checks rules across its rooms, such as overlap, and throws ArgumentException for them.
        try
        {
            return new World(world.Identifier, rooms);
        }
        catch (ArgumentException e)
        {
            throw Invalid(projectPath, e.Message, e);
        }
    }

    /// <summary>
    /// Reads one level as a room named after the level, with <paramref name="origin"/> as its bottom-left tile. The
    /// level must have exactly one layer for each name the reader needs, of the type that name requires, and each layer
    /// must cover the level exactly. The tiles come from the <see cref="LdtkLayerName.SolidGeometry"/> layer, and the
    /// camera boundary from the <see cref="LdtkLayerName.CameraBoundary"/> layer. The background strip has the same
    /// tiles, except where the <see cref="LdtkLayerName.BackgroundExceptions"/> layer specifies another.
    /// </summary>
    private static Room ReadLevel(string path, LdtkLevel level, Vector2I origin)
    {
        LdtkLayerInstance[] layers = level.LayerInstances
            ?? throw Invalid(path, $"Level '{level.Identifier}' has no layers.");
        int width = level.PxWid / Constants.TilePixels;
        int height = level.PxHei / Constants.TilePixels;
        foreach (LdtkLayerInstance layer in layers)
        {
            if (layer.GridSize != Constants.TilePixels
                || layer.CWid != width
                || layer.CHei != height
                || layer.PxTotalOffsetX != 0
                || layer.PxTotalOffsetY != 0)
            {
                throw Invalid(path, $"In level '{level.Identifier}', layer {layer.Identifier} isn't a grid of "
                    + $"{Constants.TilePixels}-pixel cells that covers the level exactly.");
            }
        }

        // Finds the layer with this name, which must be the only one with it and must have this type.
        LdtkLayerInstance Layer(LdtkLayerName name, LdtkLayerType type)
        {
            LdtkLayerInstance[] named = [.. layers.Where(layer => layer.Identifier == name)];
            if (named.Length != 1 || named[0].Type != type)
            {
                throw Invalid(path, $"Level '{level.Identifier}' doesn't have exactly one {name} layer, of type {type}.");
            }
            return named[0];
        }

        LdtkLayerInstance solid = Layer(LdtkLayerName.SolidGeometry, LdtkLayerType.IntGrid);
        LdtkLayerInstance exceptions = Layer(LdtkLayerName.BackgroundExceptions, LdtkLayerType.IntGrid);
        LdtkLayerInstance entities = Layer(LdtkLayerName.Entities, LdtkLayerType.Entities);
        LdtkLayerInstance control = Layer(LdtkLayerName.Control, LdtkLayerType.Entities);
        LdtkLayerInstance boundary = Layer(LdtkLayerName.CameraBoundary, LdtkLayerType.IntGrid);

        foreach (LdtkLayerInstance grid in (ReadOnlySpan<LdtkLayerInstance>)[solid, exceptions, boundary])
        {
            if (grid.IntGridCsv.Length != width * height)
            {
                throw Invalid(path, $"In level '{level.Identifier}', {grid.Identifier} has {grid.IntGridCsv.Length} "
                    + $"values for {width * height} cells.");
            }
        }
        // LDtk's rows run down from the top, but the tile grid's y runs up, so each row is flipped.
        var tiles = new TileGrid(width, height);
        for (int row = 0; row < height; row++)
        {
            for (int x = 0; x < width; x++)
            {
                var i = row * width + x;
                int y = height - 1 - row;
                // The exceptions' values are one more than the tile index, because LDtk's 0 means no exception, so an
                // empty tile needs a value of its own.
                int value = solid.IntGridCsv[i], exception = exceptions.IntGridCsv[i];
                tiles.SetTileIndex(Strip.Foreground, x, y, Index(solid, i, value));
                tiles.SetTileIndex(Strip.Background, x, y, Index(exceptions, i, exception == 0 ? value : exception - 1));
            }
        }

        // A value outside the enum's range is an error. The message reports the value in the file, not the converted
        // index.
        TileIndex Index(LdtkLayerInstance grid, int i, int index) =>
            index >= (int)TileIndex.Empty && index < (int)TileIndex.Count
                ? (TileIndex)index
                : throw Invalid(path, $"In level '{level.Identifier}', {grid.Identifier} at {i % width},{i / width} "
                    + $"(index {i}) is out of bounds (value = {grid.IntGridCsv[i]}).");

        // Flipped, as the tiles are.
        var cameraBoundary = new bool[width, height];
        for (int row = 0; row < height; row++)
        {
            for (int x = 0; x < width; x++)
            {
                var i = row * width + x;
                cameraBoundary[x, height - 1 - row] = boundary.IntGridCsv[i] switch
                {
                    0 => false,
                    1 => true,
                    int value => throw Invalid(path, $"In level '{level.Identifier}', {boundary.Identifier} at "
                        + $"{x},{row} (index {i}) is {value}, not 0 or 1."),
                };
            }
        }

        // The Control layer's entities become entity configs alongside the Entities layer's.
        EntityConfig[] entityConfigs =
        [
            .. entities.EntityInstances.Concat(control.EntityInstances)
                .Select(entity => ReadEntity(path, level, entity, height))
        ];
        // Room checks entities and doors, and throws ArgumentException for a bad one.
        try
        {
            return new Room(
                level.Identifier, origin, tiles, entityConfigs, cameraBoundary,
                ReadLevelField(path, level, "Environment", LdtkJsonContext.Default.RoomEnvironment),
                ReadLevelField(path, level, "EnvironmentBlend", LdtkJsonContext.Default.Single),
                ReadLevelField(path, level, "Area", LdtkJsonContext.Default.Area),
                ReadLevelField(path, level, "MusicVolume", LdtkJsonContext.Default.Single));
        }
        catch (ArgumentException e)
        {
            throw Invalid(path, e.Message, e);
        }
    }

    /// <summary>
    /// Reads one entity as the config for its kind, in the room's coordinates: tiles, with y up. Its box must be a
    /// whole number of tiles, aligned to the level's tile grid.
    /// </summary>
    /// <param name="height">The level's height in tiles.</param>
    private static EntityConfig ReadEntity(string path, LdtkLevel level, LdtkEntityInstance entity, int height)
    {
        var fields = new Fields(path, level, entity);
        if (entity.Px.Length != 2 || entity.Pivot.Length != 2)
        {
            throw fields.Invalid("has a position or a pivot that isn't two numbers.");
        }

        // Px is the pivot, so the left and bottom edges are measured from it. LDtk's y runs down, so the bottom edge is
        // below the pivot by the part of the box under it.
        int leftPx = entity.Px[0] - (int)(entity.Pivot[0] * entity.Width);
        int bottomPx = entity.Px[1] + (int)((1 - entity.Pivot[1]) * entity.Height);
        if (leftPx % Constants.TilePixels != 0
            || bottomPx % Constants.TilePixels != 0
            || entity.Width % Constants.TilePixels != 0
            || entity.Height % Constants.TilePixels != 0)
        {
            throw fields.Invalid($"has a box that isn't a whole number of {Constants.TilePixels}-pixel tiles in size "
                + "and from the level's corner.");
        }
        // The tile grid's y runs up, so the bottom edge's row is flipped to find the origin.
        var origin = new Vector2I(leftPx / Constants.TilePixels, height - bottomPx / Constants.TilePixels);
        var size = new Vector2I(entity.Width, entity.Height) / Constants.TilePixels;
        var color = new Color(entity.SmartColor);
        string id = entity.Iid;
        string? name = fields.Name();

        EntityConfig config = entity.Identifier switch
        {
            LdtkEntityName.PlayerStart => new EntityConfig.PlayerStart()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.RobotBasic => new EntityConfig.Robot()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.Platform => new EntityConfig.Platform()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                RangeA = fields.Point("RangeA", height),
                RangeB = fields.Point("RangeB", height),
            },
            LdtkEntityName.Block => new EntityConfig.Block()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.VerticalDoor => new EntityConfig.VerticalDoor()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                OpenStop = fields.Point("OpenStop", height),
                CloseStop = fields.Point("CloseStop", height),
                ProximityTurnsOn = fields.Read("ProximityTurnsOn", LdtkJsonContext.Default.Boolean),
            },
            LdtkEntityName.Lampfly => new EntityConfig.Lampfly()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.WideLamp => Prop(BackgroundPropModel.WideLamp),
            LdtkEntityName.SystemConsole => Prop(BackgroundPropModel.SystemConsole),
            LdtkEntityName.ComputerConsole => Prop(BackgroundPropModel.ComputerConsole),
            LdtkEntityName.Chest => Prop(BackgroundPropModel.Chest),
            LdtkEntityName.ScragglyTree1 => Prop(BackgroundPropModel.ScragglyTree1),
            LdtkEntityName.ScragglyTree2 => Prop(BackgroundPropModel.ScragglyTree2),
            LdtkEntityName.EvergreenTree1 => Prop(BackgroundPropModel.EvergreenTree1),
            LdtkEntityName.SavePoint => new EntityConfig.SavePoint()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.HazardRespawn => new EntityConfig.HazardRespawn()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
            },
            LdtkEntityName.Trigger => new EntityConfig.Trigger()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                Step = new Step(
                    fields.Read("Target", LdtkJsonContext.Default.LdtkEntityRef).EntityIid,
                    fields.Read("Action", LdtkJsonContext.Default.TriggerAction)),
                StartsOn = fields.Read("StartsOn", LdtkJsonContext.Default.Boolean),
                FiredBy = fields.Read("FiredBy", LdtkJsonContext.Default.TriggerFiredBy),
                // A value of the LDtk enum Prompt is an identifier, so it has underscores where the text has spaces.
                Prompt = fields.Read("Prompt", LdtkJsonContext.Default.String).Replace('_', ' '),
                MovesWith = fields.ReadOrNull("MovesWith", LdtkJsonContext.Default.LdtkEntityRef)?.EntityIid,
            },
            LdtkEntityName.Sequence => new EntityConfig.Sequence()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                Steps = fields.Steps(),
            },
            LdtkEntityName.Fanout => new EntityConfig.Fanout()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                Steps = fields.Steps(),
            },
            LdtkEntityName.Once => new EntityConfig.Once()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                Step = new Step(
                    fields.Read("Target", LdtkJsonContext.Default.LdtkEntityRef).EntityIid,
                    fields.Read("Action", LdtkJsonContext.Default.TriggerAction)),
            },
            LdtkEntityName.Dialogue => new EntityConfig.Dialogue()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                File = fields.Read("DialogueFile", LdtkJsonContext.Default.String),
                Title = fields.Read("DialogueTitle", LdtkJsonContext.Default.String),
                Entities = fields.References("Entities"),
            },
            LdtkEntityName.Script => new EntityConfig.Script()
            {
                Id = id,
                MapOrigin = origin,
                MapSize = size,
                MapColor = color,
                ClassName = fields.Read("ClassName", LdtkJsonContext.Default.String),
                Entities = fields.References("Entities"),
            },
        };
        // Any kind may have a name, so it's set here rather than in each kind.
        return config with { Name = name };

        EntityConfig.BackgroundProp Prop(BackgroundPropModel model) => new()
        {
            Id = id,
            MapOrigin = origin,
            MapSize = size,
            MapColor = color,
            Model = model,
            ProximityTurnsOn = entity.FieldInstances.Any(instance => instance.Identifier == "ProximityTurnsOn")
                && fields.Read("ProximityTurnsOn", LdtkJsonContext.Default.Boolean),
        };
    }

    /// <summary>Validates that each name is used by one entity in the project, across all its worlds.</summary>
    private static void ValidateNamesAreUnique(string projectPath, IReadOnlyList<World> worlds)
    {
        var named = new Dictionary<string, (string World, EntityConfig Config)>();
        foreach (World world in worlds)
        {
            foreach (EntityConfig config in world.Bodies.Concat(world.Controls))
            {
                if (config.Name is string name && !named.TryAdd(name, (world.Name, config)))
                {
                    (string firstWorld, EntityConfig first) = named[name];
                    throw Invalid(projectPath, $"A {first.Kind} in world '{firstWorld}' and a {config.Kind} in world "
                        + $"'{world.Name}' are both named '{name}'.");
                }
            }
        }
    }

    /// <summary>
    /// Reads a field of the level itself, such as its environment. The level must have the field, with a value.
    /// </summary>
    private static T ReadLevelField<T>(string path, LdtkLevel level, string field, JsonTypeInfo<T> type)
    {
        LdtkFieldInstance instance = level.FieldInstances.FirstOrDefault(instance => instance.Identifier == field)
            ?? throw Invalid(path, $"Level '{level.Identifier}' has no field {field}.");
        try
        {
            return instance.Value.Deserialize(type)
                ?? throw Invalid(path, $"Level '{level.Identifier}' has no value for {field}.");
        }
        catch (JsonException e)
        {
            throw Invalid(path, $"Level '{level.Identifier}' has a {field} that isn't a {typeof(T).Name}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Reads the fields of one entity. Each error names the level and the entity's kind, such as a <c>Trigger</c>.
    /// </summary>
    private sealed class Fields(string path, LdtkLevel level, LdtkEntityInstance entity)
    {
        /// <summary>Makes the error for a problem with this entity.</summary>
        /// <param name="problem">
        /// The end of the sentence, after the level and the entity's kind, such as <c>has no value for X.</c>
        /// </param>
        public InvalidDataException Invalid(string problem, Exception? inner = null) =>
            LdtkReader.Invalid(path, $"In level '{level.Identifier}', a {entity.Identifier} {problem}", inner);

        /// <summary>Reads a field's value, which must be present and not null.</summary>
        public T Read<T>(string field, JsonTypeInfo<T> type) =>
            ReadOrNull(field, type) ?? throw Invalid($"has no value for {field}.");

        /// <summary>Reads a field's value, which may be null. The field itself must be present.</summary>
        public T? ReadOrNull<T>(string field, JsonTypeInfo<T> type)
        {
            LdtkFieldInstance instance = entity.FieldInstances.FirstOrDefault(instance => instance.Identifier == field)
                ?? throw Invalid($"has no field {field}.");
            try
            {
                return instance.Value.Deserialize(type);
            }
            catch (JsonException e)
            {
                throw Invalid($"has a {field} that isn't a {typeof(T).Name}: {e.Message}", e);
            }
        }

        /// <summary>
        /// Reads the entity's <c>Name</c> field, or returns null if it has none. A name can't be blank or start or end
        /// with white space. Unlike other fields, <c>Name</c> may be missing, because any kind may have one. An entity
        /// whose kind's definition lacks the field, or a test's entity, has none.
        /// </summary>
        public string? Name()
        {
            // An entity without a Name field has no name. ReadOrNull would reject the missing field.
            if (!entity.FieldInstances.Any(instance => instance.Identifier == "Name"))
            {
                return null;
            }
            string? name = ReadOrNull("Name", LdtkJsonContext.Default.String);
            if (name is not null && (name.Trim() != name || name == ""))
            {
                throw Invalid($"has a Name, '{name}', that is blank, or starts or ends with white space.");
            }
            return name;
        }

        /// <summary>
        /// Reads a grid cell as a tile position in a level that is <paramref name="height"/> tiles high. The cell's row
        /// counts from the top, so it is flipped.
        /// </summary>
        public Vector2I Point(string field, int height)
        {
            LdtkPoint point = Read(field, LdtkJsonContext.Default.LdtkPoint);
            return new Vector2I(point.Cx, height - 1 - point.Cy);
        }

        /// <summary>
        /// Reads a list of references, and returns the iid of each entity they name. No element may be null.
        /// </summary>
        public IReadOnlyList<string> References(string field) =>
        [
            .. Read(field, LdtkJsonContext.Default.LdtkEntityRefArray)
                .Select(reference => reference?.EntityIid ?? throw Invalid($"has an element of {field} with no value."))
        ];

        /// <summary>
        /// Reads the <c>Targets</c> and <c>Actions</c> fields as steps. The lists must be the same length, since the
        /// pair at each index is one step.
        /// </summary>
        public IReadOnlyList<Step> Steps()
        {
            LdtkEntityRef?[] targets = Read("Targets", LdtkJsonContext.Default.LdtkEntityRefArray);
            TriggerAction[] actions = Read("Actions", LdtkJsonContext.Default.TriggerActionArray);
            if (targets.Length != actions.Length)
            {
                throw Invalid($"has {targets.Length} Targets and {actions.Length} Actions, not the same number.");
            }
            return
            [
                .. targets.Zip(actions, (target, action) =>
                    new Step(target?.EntityIid ?? throw Invalid("has a Target with no value."), action))
            ];
        }
    }

    /// <summary>
    /// Parses a file's JSON as <typeparamref name="T"/>. Errors name the file at <paramref name="path"/>.
    /// </summary>
    private static T Parse<T>(string path, string json, JsonTypeInfo<T> type)
    {
        try
        {
            return JsonSerializer.Deserialize(json, type) ?? throw Invalid(path, "The file holds null.");
        }
        catch (JsonException e)
        {
            throw Invalid(path, e.Message, e);
        }
    }

    /// <summary>
    /// Makes the error for a broken rule in the file at <paramref name="path"/>. The message starts with the path.
    /// </summary>
    private static InvalidDataException Invalid(string path, string message, Exception? inner = null) =>
        new($"{path}: {message}", inner);
}
