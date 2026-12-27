using BodyCheck.Core.Maths;

using Godot;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// A world of rooms that sit on one grid of tiles, with the entities of all its rooms. The constructor checks the whole
/// world, so any world that exists is valid.
/// </summary>
/// <remarks>
/// The constructor also adds a trigger for each save point and hazard respawn that no route activates. The trigger's id
/// is the entity's id followed by <c>_trigger</c>. The player sets it off by touch, and it activates the entity. Its box
/// is the entity's box grown by <see cref="ActivationReach"/> to the left, the right and above, and its bottom is the
/// entity's bottom, so the player can't activate the entity from below. It has the entity's colour. So routes
/// are the only way to activate either kind, and the debug views show where the player activates each one.
/// </remarks>
public sealed class World
{
    /// <summary>
    /// How near, in tiles, the player's box must come to the box of a save point or a hazard respawn, from the side or
    /// from above, to activate it when no route activates it. It is whole tiles because it grows a box, and a box is whole tiles.
    /// </summary>
    public const int ActivationReach = 2;

    // Rooms farther than this from a point, measured from their edges, have no weight there. A room's weight is zero
    // once a point is half its blend beyond the room's edge, so this is half the largest blend.
    private readonly float _blendReach;

    private readonly TileGrid _tiles;
    private readonly bool[,] _cameraBoundary;

    /// <summary>
    /// Creates a world from rooms, each placed at its origin. Rooms must not overlap, and their origins must be 0 or
    /// more.
    /// </summary>
    /// <param name="name">The world's <see cref="Name"/>.</param>
    /// <param name="rooms">The rooms. There must be at least one.</param>
    /// <exception cref="ArgumentException">
    /// Thrown if the rooms are empty, overlap or have negative origins; an entity id is used twice, including the id of
    /// a trigger that the world adds; there isn't exactly
    /// one player start; a hazard respawn stands on spikes; a step targets a missing entity or an action that entity doesn't respond to; a script's or
    /// dialogue's <c>Entities</c> or a trigger's <c>MovesWith</c> names a missing entity or one with no body; or the
    /// routes' <see cref="TriggerAction.Run"/> steps loop back on themselves.
    /// </exception>
    public World(string name, IEnumerable<Room> rooms)
    {
        Name = name;

        Rooms = [.. rooms];
        if (Rooms.Count == 0)
        {
            throw new ArgumentException($"World '{name}' has no rooms.", nameof(rooms));
        }
        _blendReach = Rooms.Max(room => room.EnvironmentBlend) / 2;
        for (int i = 0; i < Rooms.Count; i++)
        {
            if (Rooms[i].Origin.X < 0 || Rooms[i].Origin.Y < 0)
            {
                throw new ArgumentException(
                    $"In world '{name}', the origin of room '{Rooms[i].Name}' is {Rooms[i].Origin.X},{Rooms[i].Origin.Y}.", nameof(rooms));
            }
            for (int j = i + 1; j < Rooms.Count; j++)
            {
                if (Rooms[i].Bounds.Intersects(Rooms[j].Bounds))
                {
                    throw new ArgumentException(
                        $"In world '{name}', rooms '{Rooms[i].Name}' and '{Rooms[j].Name}' overlap.", nameof(rooms));
                }
            }
        }

        // Rooms can leave gaps. A cell that no room covers stays empty, and is not a camera boundary.
        Size = new Vector2I(Rooms.Max(room => room.Bounds.End.X), Rooms.Max(room => room.Bounds.End.Y));
        _tiles = new TileGrid(Size.X, Size.Y);
        _cameraBoundary = new bool[Size.X, Size.Y];
        foreach (Room room in Rooms)
        {
            for (int y = 0; y < room.Size.Y; y++)
            {
                for (int x = 0; x < room.Size.X; x++)
                {
                    foreach (Strip strip in Enum.GetValues<Strip>())
                    {
                        _tiles.SetTileIndex(
                            strip, x + room.Origin.X, y + room.Origin.Y, room.GetTileIndex(strip, x, y));
                    }
                    _cameraBoundary[x + room.Origin.X, y + room.Origin.Y] = room.IsCameraBoundary(x, y);
                }
            }
        }

        var bodies = new List<BodyConfig>();
        var controls = new List<ControlConfig>();
        var byId = new Dictionary<string, EntityConfig>();
        var roomNames = new Dictionary<string, string>();
        foreach (Room room in Rooms)
        {
            foreach (EntityConfig config in room.EntityConfigs)
            {
                // Entities are moved into world coordinates here, so the world's lookups all use one coordinate system.
                EntityConfig moved = config.MovedBy(room.Origin);
                if (!byId.TryAdd(moved.Id, moved))
                {
                    throw new ArgumentException(
                        $"In world '{name}', a {moved.KindName} in room '{room.Name}' has the id '{moved.Id}' of a "
                        + $"{byId[moved.Id].KindName} in room '{roomNames[moved.Id]}'.", nameof(rooms));
                }
                roomNames[moved.Id] = room.Name;
                // Sorted by whether the kind has a body. Entities keep the order of their rooms, so Bodies and Controls
                // do too.
                switch (moved)
                {
                    case BodyConfig body:
                        bodies.Add(body);
                        break;
                    case ControlConfig control:
                        controls.Add(control);
                        break;
                }
            }
        }
        Bodies = bodies;
        Controls = WithActivationTriggers(name, controls, byId, roomNames);
        ConfigsById = byId;

        // A hazard respawn on spikes would send the player back onto the spikes, again and again. It is in the
        // foreground strip, so only the spikes there matter.
        foreach (ControlConfig.HazardRespawn hazardRespawn in Controls.OfType<ControlConfig.HazardRespawn>())
        {
            int below = hazardRespawn.MapOrigin.Y - 1;
            for (int x = hazardRespawn.MapOrigin.X; x < hazardRespawn.MapOrigin.X + hazardRespawn.MapSize.X; x++)
            {
                if (GetTileIndex(Strip.Foreground, x, below) == TileIndex.Spikes)
                {
                    throw new ArgumentException(
                        $"In world '{name}', the hazard respawn '{hazardRespawn.Id}' in room "
                        + $"'{roomNames[hazardRespawn.Id]}' stands on spikes.", nameof(rooms));
                }
            }
        }

        int numPlayerStarts = Controls.Count(c => c.Kind == ControlKind.PlayerStart);
        if (numPlayerStarts != 1)
        {
            throw new ArgumentException($"World '{name}' has {numPlayerStarts} player starts, not 1.", nameof(rooms));
        }

        string Named(EntityConfig config) => $"a {config.KindName} in room '{roomNames[config.Id]}'";
        // Routes are checked after every entity is in ConfigsById, so a route can target an entity in any room.
        foreach (EntityConfig config in Controls)
        {
            foreach (Step step in StepsOf(config))
            {
                if (!ConfigsById.TryGetValue(step.TargetId, out EntityConfig? target))
                {
                    throw new ArgumentException(
                        $"In world '{name}', {Named(config)} targets '{step.TargetId}', which isn't in the world.",
                        nameof(rooms));
                }
                if (!target.Responses.Contains(step.Action))
                {
                    throw new ArgumentException(
                        $"In world '{name}', {Named(config)} asks {Named(target)} to {step.Action}, which it doesn't "
                        + "respond to.", nameof(rooms));
                }
            }
        }

        foreach (EntityConfig config in Controls)
        {
            foreach (string id in EntitiesGiven(config))
            {
                if (!ConfigsById.TryGetValue(id, out EntityConfig? entity))
                {
                    throw new ArgumentException(
                        $"In world '{name}', {Named(config)} is given '{id}', which isn't in the world.", nameof(rooms));
                }
                if (entity is not BodyConfig)
                {
                    throw new ArgumentException(
                        $"In world '{name}', {Named(config)} is given {Named(entity)}, which has no body.",
                        nameof(rooms));
                }
            }
        }

        foreach (ControlConfig.Trigger trigger in Controls.OfType<ControlConfig.Trigger>())
        {
            if (trigger.MovesWith is not string id)
            {
                continue;
            }
            if (!ConfigsById.TryGetValue(id, out EntityConfig? entity))
            {
                throw new ArgumentException(
                    $"In world '{name}', {Named(trigger)} moves with '{id}', which isn't in the world.", nameof(rooms));
            }
            if (entity is not BodyConfig)
            {
                throw new ArgumentException(
                    $"In world '{name}', {Named(trigger)} moves with {Named(entity)}, which has no body.", nameof(rooms));
            }
        }

        // A cycle of Run steps could start itself again without end, so the world refuses one.
        if (FindCycle() is EntityConfig start)
        {
            throw new ArgumentException(
                $"In world '{name}', the Run steps from {Named(start)} lead back to it.", nameof(rooms));
        }
    }

    /// <summary>
    /// Returns <paramref name="controls"/> with a trigger that activates each save point and hazard respawn that no
    /// route activates, placed just after the entity, so that the triggers keep the order of their rooms. Adds each
    /// trigger to <paramref name="byId"/>, and records it in the entity's room in <paramref name="roomNames"/>.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if a trigger's id is already an entity's.</exception>
    private static List<ControlConfig> WithActivationTriggers(
        string name,
        List<ControlConfig> controls,
        Dictionary<string, EntityConfig> byId,
        Dictionary<string, string> roomNames)
    {
        // A target that isn't in the world, or doesn't respond to Activate, is refused when the routes are checked.
        var activatedByRoutes = controls
            .SelectMany(StepsOf)
            .Where(step => step.Action == TriggerAction.Activate)
            .Select(step => step.TargetId)
            .ToHashSet();
        var expanded = new List<ControlConfig>(controls.Count);
        foreach (ControlConfig config in controls)
        {
            expanded.Add(config);
            if (config.Kind is ControlKind.SavePoint or ControlKind.HazardRespawn && !activatedByRoutes.Contains(config.Id))
            {
                var trigger = new ControlConfig.Trigger
                {
                    Placement = config.Placement with
                    {
                        Id = $"{config.Id}_trigger",
                        MapOrigin = config.MapOrigin - new Vector2I(ActivationReach, 0),
                        MapSize = config.MapSize + new Vector2I(2 * ActivationReach, ActivationReach),
                    },
                    Step = new Step(config.Id, TriggerAction.Activate),
                    StartsOn = true,
                    FiredBy = TriggerFiredBy.Touch,
                    Prompt = "Interact",
                };
                if (!byId.TryAdd(trigger.Id, trigger))
                {
                    throw new ArgumentException(
                        $"In world '{name}', a {byId[trigger.Id].KindName} in room '{roomNames[trigger.Id]}' has the id "
                        + $"'{trigger.Id}' of the trigger that activates the {config.Kind} in room "
                        + $"'{roomNames[config.Id]}'.", "rooms");
                }
                roomNames[trigger.Id] = roomNames[config.Id];
                expanded.Add(trigger);
            }
        }
        return expanded;
    }

    /// <summary>The ids of the bodies that a script or dialogue is given, or none for other entities.</summary>
    private static IReadOnlyList<string> EntitiesGiven(EntityConfig config) => config switch
    {
        ControlConfig.Script script => script.Entities,
        ControlConfig.Dialogue dialogue => dialogue.Entities,
        _ => [],
    };

    /// <summary>
    /// The steps that an entity can make. A trigger makes its step when it is fired; the others make theirs when
    /// asked to run. None for other entities.
    /// </summary>
    private static IReadOnlyList<Step> StepsOf(EntityConfig config) => config switch
    {
        ControlConfig.Trigger trigger => [trigger.Step],
        ControlConfig.Sequence sequence => sequence.Steps,
        ControlConfig.Fanout fanout => fanout.Steps,
        ControlConfig.Once once => [once.Step],
        _ => [],
    };

    /// <summary>
    /// Returns an entity on a cycle of <see cref="TriggerAction.Run"/> steps, or null if there is none. Every step's
    /// target must be in the world, since this indexes <c>ConfigsById</c> directly, so call it after the routes are
    /// checked.
    /// </summary>
    /// <remarks>
    /// Only Run makes a control entity run its steps, so only Run steps can form an endless loop. A route may lead back
    /// to an entity by another action, such as a trigger's route that turns the trigger off.
    /// </remarks>
    private EntityConfig? FindCycle()
    {
        // The entities on the route being followed. Reaching one of them again closes a cycle.
        var searching = new HashSet<string>();
        // The entities that have been searched and lead to no cycle, so each is searched only once.
        var searched = new HashSet<string>();

        EntityConfig? Search(EntityConfig config)
        {
            if (searched.Contains(config.Id))
            {
                return null;
            }
            if (!searching.Add(config.Id))
            {
                return config;
            }
            foreach (Step step in StepsOf(config).Where(step => step.Action == TriggerAction.Run))
            {
                if (Search(ConfigsById[step.TargetId]) is EntityConfig found)
                {
                    return found;
                }
            }
            searching.Remove(config.Id);
            searched.Add(config.Id);
            return null;
        }

        return Controls.Select(Search).FirstOrDefault(found => found is not null);
    }

    /// <summary>Creates a world of a single room, placed at its origin. The world is named after the room.</summary>
    public World(Room room) : this(room.Name, [room]) { }

    /// <summary>
    /// The world's name. Error messages use it. The game finds worlds by it, and its state stores the current world and
    /// each world's save point under it.
    /// </summary>
    public string Name { get; }

    /// <summary>The rooms, in the order they were given to the constructor.</summary>
    public IReadOnlyList<Room> Rooms { get; }

    /// <summary>
    /// Returns the rooms whose areas lie within <paramref name="distance"/> tiles of <paramref name="point"/>, each
    /// with its signed distance from the point. The point is in world coordinates, and the rooms come in the order of
    /// <see cref="Rooms"/>. A negative distance means the point is inside the room, and its size is how far the point
    /// is from the room's nearest edge. Pass <see cref="float.PositiveInfinity"/> to get every room.
    /// </summary>
    public IEnumerable<(Room Room, float Distance)> RoomsNear(Vector2 point, float distance) =>
        Rooms
            .Select(room => (
                Room: room,
                Distance: Boxes.SignedDistance(point, room.Origin + (Vector2)room.Size / 2, (Vector2)room.Size / 2)))
            .Where(near => near.Distance <= distance);

    /// <summary>
    /// Returns the weight of each room at <paramref name="point"/>, for blending what rooms have, such as their
    /// environments or their music, so that it changes smoothly between rooms. The weights are positive and add up to
    /// 1, and the rooms come in the order of <see cref="Rooms"/>. Rooms with no weight are left out. A point that no
    /// room's blend reaches gives the nearest room all the weight.
    /// </summary>
    /// <remarks>
    /// A room weighs 1 at half its <see cref="Room.EnvironmentBlend"/> inside its edge, and 0 at half of it outside,
    /// changing linearly between, before the weights are scaled to add up to 1. So two rooms that meet weigh a half
    /// each on the edge between them, whatever their blends. A room with no blend weighs 1 inside, 0 outside and a half
    /// on its edge, so its weight steps there.
    /// </remarks>
    /// <param name="point">The point, in world coordinates.</param>
    public IReadOnlyList<(Room Room, float Weight)> RoomWeights(Vector2 point)
    {
        (Room Room, float Weight)[] weights =
        [
            .. RoomsNear(point, _blendReach)
                .Select(near => (near.Room, Weight: BlendWeight(near.Distance, near.Room.EnvironmentBlend)))
                .Where(near => near.Weight > 0)
        ];
        float total = weights.Sum(near => near.Weight);
        if (total <= 0)
        {
            return [(RoomsNear(point, float.PositiveInfinity).MinBy(near => near.Distance).Room, 1)];
        }
        return [.. weights.Select(near => (near.Room, near.Weight / total))];
    }

    /// <summary>
    /// Returns a room's weight before scaling, at a signed distance from the room's edge, which is negative inside the
    /// room, for the room's blend width.
    /// </summary>
    private static float BlendWeight(float distance, float blend) =>
        blend > 0 ? Math.Clamp(0.5f - distance / blend, 0, 1) : distance < 0 ? 1 : distance > 0 ? 0 : 0.5f;

    /// <summary>The world's size in tiles, from its bottom-left corner to its far corner.</summary>
    public Vector2I Size { get; }

    /// <summary>
    /// Returns the tile of <paramref name="strip"/> at <paramref name="x"/> and <paramref name="y"/>, in world tiles.
    /// Returns <see cref="TileIndex.Empty"/> outside the world.
    /// </summary>
    public TileIndex GetTileIndex(Strip strip, int x, int y) => _tiles.GetTileIndex(strip, x, y);

    /// <summary>
    /// Returns whether the world tile at <paramref name="x"/> and <paramref name="y"/> is on a camera boundary, which
    /// the camera keeps out of view. Returns false where no room covers the tile, including the gaps between rooms and
    /// the area outside the world. What the camera does there isn't the world's to decide.
    /// </summary>
    public bool IsCameraBoundary(int x, int y) =>
        x >= 0 && y >= 0 && x < Size.X && y < Size.Y && _cameraBoundary[x, y];

    /// <summary>
    /// The entities that have a body, such as robots and platforms, in world coordinates. They are in the order of the
    /// rooms, then of each room's entities, which is the order they are built and stepped in.
    /// </summary>
    public IReadOnlyList<BodyConfig> Bodies { get; }

    /// <summary>
    /// The entities that have no body, such as triggers and the player's start, in world coordinates. They are in the
    /// same order as <see cref="Bodies"/>, so whatever goes through them each tick does so in a known order. They include
    /// the triggers that the world adds, each just after the entity it activates.
    /// </summary>
    public IReadOnlyList<ControlConfig> Controls { get; }

    /// <summary>The player's start. The constructor requires exactly one.</summary>
    public ControlConfig.PlayerStart PlayerStart => Controls.OfType<ControlConfig.PlayerStart>().Single();

    /// <summary>Every entity in the world, by id, in world coordinates.</summary>
    public IReadOnlyDictionary<string, EntityConfig> ConfigsById { get; }
}
