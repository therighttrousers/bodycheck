using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// One room of a world: its tiles, the entities placed in it, and its camera boundary and environment. Use
/// <see cref="FromText"/> to write a small room as text, such as in a test. Rooms from level files come from the levels
/// subsystem.
/// </summary>
public sealed class Room : IOffsetTileGrid
{
    private readonly TileGrid _tiles;
    private readonly TileGrid _backgroundTiles;
    private readonly bool[,]? _cameraBoundary;

    /// <summary>
    /// Creates a room. Its entities must be valid, and the camera boundary, if given, must be the size of the tiles.
    /// </summary>
    /// <remarks>
    /// An entity is valid when:
    /// <list type="bullet">
    /// <item>its box has a positive size, though it may lie outside the room;</item>
    /// <item>a platform is one tile high, and its two ends are different cells;</item>
    /// <item>a door's stops are in its columns, its open stop is above it and its close stop is below it, and it
    /// doesn't touch both stops;</item>
    /// <item>a sequence and a fanout have at least one step;</item>
    /// <item>a trigger that is fired at the world's start starts on.</item>
    /// </list>
    /// </remarks>
    /// <param name="name">The room's name, which error messages use.</param>
    /// <param name="origin">The room's bottom-left tile.</param>
    /// <param name="tiles">
    /// The tiles of the room's foreground strip. The room reads them for as long as it exists, so don't change them
    /// afterwards.
    /// </param>
    /// <param name="entityConfigs">
    /// The room's entities, with positions relative to the room. The room copies the list.
    /// </param>
    /// <param name="cameraBoundary">
    /// Which tiles are on the camera boundary, indexed by <c>[x, y]</c> and sized like <paramref name="tiles"/>, or
    /// null if the room has no boundary. The camera keeps the boundary tiles out of view. The room keeps the array, so
    /// don't change it afterwards.
    /// </param>
    /// <param name="environment">The lighting and sky the game draws the room with.</param>
    /// <param name="environmentBlend">
    /// The width, in tiles, of the band across the room's edges over which its environment blends into nearby ones.
    /// Half the band is inside the room. Zero switches the environment at the edge. Must be 0 or more.
    /// </param>
    /// <param name="area">The named place that the room is in.</param>
    /// <param name="musicVolume">
    /// How loud the room plays its area's music, from 0 for silence to 1 for full volume.
    /// </param>
    /// <param name="backgroundTiles">
    /// The tiles of the room's background strip, which must be the size of <paramref name="tiles"/>, or null if both
    /// strips have the same tiles. Don't change them afterwards.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown if an entity is invalid, the size of the camera boundary or the background differs from the tiles, the blend is negative or NaN,
    /// or the music's volume is outside 0 to 1.
    /// </exception>
    public Room(
        string name, Vector2I origin, TileGrid tiles, IEnumerable<EntityConfig> entityConfigs, bool[,]? cameraBoundary = null,
        RoomEnvironment environment = RoomEnvironment.Default, float environmentBlend = DefaultEnvironmentBlend,
        Area area = Area.None, float musicVolume = 1, TileGrid? backgroundTiles = null)
    {
        Name = name;
        Area = area;
        // Written as a negated comparison, so that NaN is rejected too.
        if (!(musicVolume is >= 0 and <= 1))
        {
            throw new ArgumentException(
                $"In room '{name}', the music's volume is {musicVolume}, not from 0 to 1.", nameof(musicVolume));
        }
        MusicVolume = musicVolume;
        Environment = environment;
        // Written as a negated comparison, so that NaN is rejected too.
        if (!(environmentBlend >= 0))
        {
            throw new ArgumentException(
                $"In room '{name}', the environment's blend is {environmentBlend}, not 0 or more.", nameof(environmentBlend));
        }
        EnvironmentBlend = environmentBlend;
        _tiles = tiles;
        _backgroundTiles = backgroundTiles ?? tiles;
        Origin = origin;
        Size = tiles.Size;
        if (_backgroundTiles.Size != Size)
        {
            throw new ArgumentException(
                $"In room '{name}', the background is {_backgroundTiles.Size.X}x{_backgroundTiles.Size.Y} tiles, not "
                + $"{Size.X}x{Size.Y}.", nameof(backgroundTiles));
        }
        if (cameraBoundary is not null
            && (cameraBoundary.GetLength(0) != Size.X || cameraBoundary.GetLength(1) != Size.Y))
        {
            throw new ArgumentException(
                $"In room '{name}', the camera boundary is {cameraBoundary.GetLength(0)}x{cameraBoundary.GetLength(1)} "
                + $"tiles, not {Size.X}x{Size.Y}.", nameof(cameraBoundary));
        }
        _cameraBoundary = cameraBoundary;
        // A copy, so that later changes to the caller's list don't reach the room.
        EntityConfigs = [.. entityConfigs];
        foreach (EntityConfig config in EntityConfigs)
        {
            if (Problem(config) is string problem)
            {
                throw new ArgumentException($"In room '{name}', a {config.Kind} {problem}.", nameof(entityConfigs));
            }
        }
    }

    /// <summary>
    /// Returns the problem with an entity, as a phrase that follows its kind in an error message, or null if the entity
    /// is valid.
    /// </summary>
    private static string? Problem(EntityConfig config) => config switch
    {
        { MapSize.X: <= 0 } or { MapSize.Y: <= 0 } => "has a box that isn't of a positive size",
        EntityConfig.Platform { MapSize.Y: not 1 } => "isn't 1 tile high",
        EntityConfig.Platform platform when platform.RangeA == platform.RangeB => "has its two ends in the same cell",
        EntityConfig.VerticalDoor door => DoorProblem(door),
        EntityConfig.Sequence { Steps.Count: 0 } or EntityConfig.Fanout { Steps.Count: 0 } => "has no steps",
        // The world fires the trigger only at its start, and only if it is on then, so it would never be fired.
        EntityConfig.Trigger { FiredBy: TriggerFiredBy.WorldStart, StartsOn: false } =>
            "set off at the world's start starts off",
        _ => null,
    };

    /// <summary>
    /// Returns the problem with a door's stops, or null if they are valid. Both stops must be in the door's columns,
    /// with the open stop above the door and the close stop below it. The door must not touch both stops, since it
    /// could not move.
    /// </summary>
    private static string? DoorProblem(EntityConfig.VerticalDoor door)
    {
        int left = door.MapOrigin.X;
        int right = door.MapOrigin.X + door.MapSize.X - 1;
        int bottom = door.MapOrigin.Y;
        int top = door.MapOrigin.Y + door.MapSize.Y - 1;
        if (door.OpenStop.X < left || door.OpenStop.X > right)
        {
            return "has its open stop outside its columns";
        }
        if (door.CloseStop.X < left || door.CloseStop.X > right)
        {
            return "has its close stop outside its columns";
        }
        if (door.OpenStop.Y <= top)
        {
            return "has its open stop not above it";
        }
        if (door.CloseStop.Y >= bottom)
        {
            return "has its close stop not below it";
        }
        if (door.OpenStop.Y == top + 1 && door.CloseStop.Y == bottom - 1)
        {
            return "touches both of its stops, so it can't move";
        }
        return null;
    }

    /// <summary>
    /// Creates a room from text, with one character per tile or entity. The first line is the top row. <c>#</c> is
    /// ground, and <c>^</c> is spikes. Any other character that isn't an entity letter is empty, such as <c>.</c>.
    /// </summary>
    /// <remarks>
    /// <c>P</c> is the player's start, <c>R</c> is a robot, <c>B</c> is a block, <c>S</c> is a save point, <c>Z</c>
    /// is a hazard respawn, and <c>H</c> is a platform. A <c>P</c>, <c>R</c>, <c>S</c> or <c>Z</c> is one tile wide
    /// and two tall, with its bottom-left tile at its character. A <c>B</c> is one tile, at its character. A platform is three tiles wide and centred on
    /// its character, and it moves between the nearest walls on either side of it in its row. Each entity's id is the
    /// room's name, then its character's column and row, counted from the top left. For example, the id of an entity at
    /// column 5 of row 3 in a room named <c>Test</c> is <c>Test 5,3</c>.
    /// </remarks>
    /// <param name="name">The room's name.</param>
    /// <param name="text">The room's rows, one per line.</param>
    /// <param name="origin">The room's bottom-left tile.</param>
    public static Room FromText(string name, string text, Vector2I origin = default)
    {
        string[] rows = text.ReplaceLineEndings("\n").Split('\n');

        var entityConfigs = new List<EntityConfig>();
        for (int row = 0; row < rows.Length; row++)
        {
            for (int x = 0; x < rows[row].Length; x++)
            {
                // The first row is the top, so it has the highest y.
                Vector2I mapOrigin = new(x, rows.Length - 1 - row);
                string id = $"{name} {x},{row}";
                // The colours and sizes match those of the same entities in LDtk.
                EntityConfig? config = rows[row][x] switch
                {
                    'P' => new EntityConfig.PlayerStart()
                    {
                        MapOrigin = mapOrigin,
                        MapSize = new Vector2I(1, 2),
                        MapColor = new Color("#2C94F5"),
                        Id = id,
                    },
                    'R' => new EntityConfig.Robot()
                    {
                        MapOrigin = mapOrigin,
                        MapSize = new Vector2I(1, 2),
                        MapColor = new Color("#FEAE34"),
                        Id = id,
                    },
                    'H' => PlatformBetweenWalls(rows[row], x, mapOrigin, id),
                    'B' => new EntityConfig.Block()
                    {
                        MapOrigin = mapOrigin,
                        MapSize = new Vector2I(1, 1),
                        MapColor = new Color("#BE4A2F"),
                        Id = id,
                    },
                    'S' => new EntityConfig.SavePoint()
                    {
                        MapOrigin = mapOrigin,
                        MapSize = new Vector2I(1, 2),
                        MapColor = new Color("#43CCD7"),
                        Id = id,
                    },
                    'Z' => new EntityConfig.HazardRespawn()
                    {
                        MapOrigin = mapOrigin,
                        MapSize = new Vector2I(1, 2),
                        MapColor = new Color("#A261FE"),
                        Id = id,
                    },
                    _ => null,
                };
                if (config is not null)
                {
                    entityConfigs.Add(config);
                }
            }
        }

        return new Room(name, origin, TileGrid.FromText(rows), entityConfigs);
    }

    /// <summary>
    /// Creates the platform for the <c>H</c> at column <paramref name="x"/> of its row. The platform's range ends are
    /// two tiles in from the nearest walls on either side of it in the row. With no wall on a side, the room's edge
    /// serves as the wall.
    /// </summary>
    private static EntityConfig.Platform PlatformBetweenWalls(string row, int x, Vector2I middleTile, string id)
    {
        var mapSize = new Vector2I(3, 1);
        int leftWall = row.LastIndexOf('#', x);
        int rightWall = row.IndexOf('#', x) is int found and >= 0 ? found : row.Length;
        return new EntityConfig.Platform()
        {
            MapOrigin = middleTile - new Vector2I(mapSize.X / 2, 0),
            MapSize = mapSize,
            MapColor = new Color("#63C74D"),
            Id = id,
            RangeA = new Vector2I(leftWall + 2, middleTile.Y),
            RangeB = new Vector2I(rightWall - 2, middleTile.Y),
        };
    }

    /// <summary>
    /// The room's name. Error messages use it, and a text room's entity ids are built from it. A world made from one
    /// room is named after it.
    /// </summary>
    public string Name { get; }

    /// <summary>The room's bottom-left tile in world coordinates.</summary>
    public Vector2I Origin { get; }

    /// <summary>The room's size in tiles.</summary>
    public Vector2I Size { get; }

    /// <summary>The room's bounds in world coordinates.</summary>
    public Rect2I Bounds => new(Origin, Size);

    /// <summary>The named place that the room is in, or <see cref="Area.None"/> if it is in none yet.</summary>
    public Area Area { get; }

    /// <summary>
    /// How loud the room plays its area's music, from 0 for silence to 1 for full volume. Rooms near the camera blend
    /// their volumes with the weights of <see cref="World.RoomWeights"/>.
    /// </summary>
    public float MusicVolume { get; }

    /// <summary>The room's environment. Rooms near the camera blend their environments.</summary>
    public RoomEnvironment Environment { get; }

    /// <summary>The blend width, in tiles, that a room uses when none is given.</summary>
    public const float DefaultEnvironmentBlend = 6;

    /// <summary>
    /// The width, in tiles, of the band across this room's edges over which its environment fades into nearby ones.
    /// Half the band is inside the room. Zero gives a hard edge.
    /// </summary>
    public float EnvironmentBlend { get; }

    /// <summary>
    /// Returns the tile of <paramref name="strip"/> at <paramref name="x"/> and <paramref name="y"/>, counted from the room's bottom-left tile.
    /// Returns <see cref="TileIndex.Empty"/> outside the room.
    /// </summary>
    public TileIndex GetTileIndex(Strip strip, int x, int y) => strip switch
    {
        Strip.Foreground => _tiles.GetTileIndex(x, y),
        Strip.Background => _backgroundTiles.GetTileIndex(x, y),
    };

    /// <summary>
    /// Returns whether the tile at <paramref name="x"/> and <paramref name="y"/>, counted from the room's bottom-left
    /// tile, is on the camera boundary, which the camera keeps out of view. Returns false if the room has no boundary,
    /// and outside the room, since the room doesn't decide what the camera does there.
    /// </summary>
    public bool IsCameraBoundary(int x, int y) =>
        _cameraBoundary is not null && x >= 0 && y >= 0 && x < Size.X && y < Size.Y && _cameraBoundary[x, y];

    /// <summary>
    /// The room's entities, with positions relative to the room, in the order the room was given them. That order sets
    /// the order of <see cref="World.Bodies"/> and <see cref="World.Controls"/>.
    /// </summary>
    public IReadOnlyList<EntityConfig> EntityConfigs { get; }
}
