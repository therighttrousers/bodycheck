using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// The state of a game in progress: its entities, its story and its player. A new game creates one, and every world is
/// built with it, so restarting a world, or leaving it and coming back, keeps what has happened. Call
/// <see cref="Populate"/> with a world before the world is built from this state, and before its entities are read,
/// since the world's configuration creates them. It may be called again, and entities that already exist keep their
/// state. Core sees part of this state through <see cref="IGameState"/>. Core's rules write the pieces they own, such
/// as a door's last action. For those pieces, the game's own view is read-only, and the game changes them only by
/// asking for an action.
/// </summary>
public sealed partial class GameState : RefCounted, IGameStateStore
{
    /// <summary>Every entity that has been created, by ID. Contains the player.</summary>
    private readonly Dictionary<string, EntityState> _entities = [];

    /// <summary>
    /// Entities by name. Contains the player under its untranslated name, and others under their given names.
    /// </summary>
    private readonly Dictionary<string, EntityState> _entitiesByName = [];

    /// <summary>The ID of each world's current save point, keyed by world name.</summary>
    private readonly Dictionary<string, string> _savePointIds = [];

    /// <summary>The names of the rooms the player has visited.</summary>
    private readonly HashSet<string> _visitedRooms = [];

    /// <summary>The responses that the player has chosen, as <see cref="ResponseKey"/> writes them.</summary>
    private readonly HashSet<string> _chosenResponses = [];

    /// <summary>
    /// The saved data of entities that have not been created yet. <see cref="Populate"/> reads each entity's data from
    /// here when it creates the entity.
    /// </summary>
    private readonly Dictionary<string, EntityData> _saved = [];

    /// <summary>
    /// Creates a new game with a new story and player. Call <see cref="Populate"/> to add the world's entities.
    /// </summary>
    public GameState() : this(DateTimeOffset.Now, TimeSpan.Zero, story: null, player: null, facility: null) { }

    /// <summary>Creates a new game and populates it with the entities of <paramref name="world"/>.</summary>
    /// <exception cref="ArgumentException">
    /// Thrown if an entity of <paramref name="world"/> has the player's name.
    /// </exception>
    public GameState(World world) : this() => Populate(world);

    /// <summary>
    /// Restores a game from <paramref name="save"/>. Call <see cref="Populate"/> with the world afterwards, so that the
    /// world's entities are created from their saved data.
    /// </summary>
    public GameState(SaveData save)
        : this(save.Started, save.PlayTime, save.Story,
            save.Entities.GetValueOrDefault(Constants.PlayerId) as PlayerData,
            save.Facility)
    {
        WorldName = save.WorldName;
        _visitedRooms.UnionWith(save.VisitedRooms);
        _chosenResponses.UnionWith(save.ChosenResponses);
        foreach ((string worldName, string savePointId) in save.SavePointIds)
        {
            _savePointIds[worldName] = savePointId;
        }
        // Keep the data of the other entities until Populate creates them. The player was passed to the constructor
        // above.
        foreach ((string id, EntityData data) in save.Entities)
        {
            if (id != Constants.PlayerId)
            {
                _saved[id] = data;
            }
        }
    }

    /// <summary>
    /// Creates the play clock, the story, the facility's state and the player, and registers the player. Called by the other constructors.
    /// </summary>
    private GameState(
        DateTimeOffset started,
        TimeSpan playTime,
        StoryState? story,
        PlayerData? player,
        FacilityData? facility)
    {
        Started = started;
        PlayClock = new PlayClock(playTime);
        Story = story ?? new();
        Player = new PlayerState(Constants.PlayerId, PlayerKindName, player ?? new());
        Facility = new FacilityState(facility ?? new());
        _entities[Player.Id] = Player;
        _entitiesByName[Player.UntranslatedName] = Player;
    }

    /// <summary>When this game began. It is saved with the game.</summary>
    public DateTimeOffset Started { get; }

    /// <summary>
    /// The clock of this game's play time, which starts stopped, from the play time of the save if there is one. The
    /// game runs and stops it, and its play time is saved with the game. Set it to carry play time over to a game state
    /// that replaces this one, as when a death reads the save again.
    /// </summary>
    public PlayClock PlayClock { get; set; }

    /// <summary>
    /// Creates a save of this game, stamped with <paramref name="saved"/> as the time it was saved and with the play
    /// time of <see cref="PlayClock"/>. <paramref name="areaName"/> is the area that a menu of saves shows as where the
    /// game continues, as <see cref="AreaNames.ToSaved"/> writes it. The save shares its entity records and its story with this game, so write it
    /// before the game changes. It also includes the saved data of entities in worlds that haven't been populated yet.
    /// </summary>
    public SaveData ToSave(DateTimeOffset saved, string? areaName)
    {
        // Start from the data of entities not yet created, so that saving doesn't lose it.
        var entities = new Dictionary<string, EntityData>(_saved);
        foreach (EntityState entity in _entities.Values)
        {
            if (entity.Saved is EntityData data)
            {
                entities[entity.Id] = data;
            }
        }
        return new SaveData
        {
            Version = SaveData.CurrentVersion,
            Started = Started,
            Saved = saved,
            AreaName = areaName,
            PlayTime = PlayClock.PlayTime,
            WorldName = WorldName,
            Story = Story,
            SavePointIds = new Dictionary<string, string>(_savePointIds),
            Entities = entities,
            Facility = Facility.Saved,
            VisitedRooms = [.. _visitedRooms.Order(StringComparer.Ordinal)],
            ChosenResponses = [.. _chosenResponses.Order(StringComparer.Ordinal)],
        };
    }

    /// <summary>
    /// Creates the entities of <paramref name="world"/> that this game doesn't have yet, and sets the given name of
    /// each entity in the world. Entities that already exist keep their state, but their names are set again, since a
    /// level may have been edited since the world was last populated. A new entity's state comes from the saved
    /// data for its ID if there is any, and otherwise from the world's configuration. Saved data of the wrong kind is
    /// ignored.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if an entity's given name is the player's name.</exception>
    public void Populate(World world)
    {
        foreach (EntityConfig config in world.Bodies.Concat<EntityConfig>(world.Controls))
        {
            Populate(config);
        }
    }

    /// <summary>
    /// Creates the state of one entity as <see cref="Populate(World)"/> does, if this game doesn't have it yet, and
    /// sets the entity's given name.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if the entity's given name is the player's name.</exception>
    public void Populate(EntityConfig config)
    {
        if (!_entities.TryGetValue(config.Id, out EntityState? entity))
        {
            // Saved data is used only once, when the entity is created, so remove it from the pending data.
            _saved.Remove(config.Id, out EntityData? saved);
            entity = config switch
            {
                BodyConfig body => CreateState(body, saved),
                ControlConfig control => CreateState(control, saved),
                _ => throw new UnreachableException($"A {config.KindName} is neither a body nor a control entity."),
            };
            _entities[config.Id] = entity;
        }
        Rename(entity, config.Name);
    }

    // Each switch over a kind lists every kind, so that the compiler finds a new kind that is missing.

    private static EntityState CreateState(BodyConfig config, EntityData? saved)
    {
        string id = config.Id, kindName = KindName(config.Kind);
        return config.Kind switch
        {
            BodyKind.VerticalDoor => new DoorState(id, kindName, saved as DoorData ?? new()),
            BodyKind.Lampfly or BodyKind.BackgroundProp =>
                new SwitchState(id, kindName, saved as SwitchData ?? new() { IsOn = false }),
            BodyKind.Robot or BodyKind.Platform or BodyKind.Block or BodyKind.PowerCell =>
                new EntityState(id, kindName),
        };
    }

    private static EntityState CreateState(ControlConfig config, EntityData? saved)
    {
        // Control entities' kinds aren't marked for translation.
        string id = config.Id, kindName = config.KindName;
        return config.Kind switch
        {
            ControlKind.Trigger => new SwitchState(
                id, kindName, saved as SwitchData ?? new() { IsOn = ((ControlConfig.Trigger)config).StartsOn }),
            ControlKind.Once => new SwitchState(id, kindName, saved as SwitchData ?? new() { IsOn = true }),
            ControlKind.Script => new ScriptState(id, kindName, saved as ScriptData ?? new()),
            ControlKind.PlayerStart or ControlKind.SavePoint or ControlKind.HazardRespawn or ControlKind.Sequence
                or ControlKind.Fanout or ControlKind.Dialogue => new EntityState(id, kindName),
        };
    }

    /// <summary>
    /// Sets the given name of <paramref name="entity"/> to <paramref name="name"/>, or clears it if null.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if <paramref name="name"/> is the player's name.</exception>
    private void Rename(EntityState entity, string? name)
    {
        // Remove the old name only if it still maps to this entity. If it maps to another, a level edit gave that
        // entity the name, and it has already been renamed to it.
        if (entity.GivenName is string old && _entitiesByName.GetValueOrDefault(old) == entity)
        {
            _entitiesByName.Remove(old);
        }
        if (name is not null && _entitiesByName.GetValueOrDefault(name) == Player)
        {
            throw new ArgumentException($"Entity {entity.Id} is named '{name}', as the player is.", nameof(name));
        }
        entity.GivenName = name;
        if (name is not null)
        {
            _entitiesByName[name] = entity;
        }
    }

    /// <summary>
    /// The name of the world that the game is in, or null if none has been set. It is saved so that a continued game
    /// starts in that world. The game sets it when it builds a world, and <see cref="Populate"/> doesn't set it.
    /// </summary>
    public string? WorldName { get; set; }

    /// <summary>
    /// The state of the story. The dialogue reads and sets it, as in <c>Story.TheCall.InnerDoorWontCloseReason</c>. It
    /// is saved with the game.
    /// </summary>
    public StoryState Story { get; }

    /// <summary>
    /// Whether the player has visited the room named <paramref name="roomName"/>. A room is unvisited until
    /// <see cref="VisitRoom"/> records a visit, and then stays visited. A level's name is unique in the levels file, so
    /// a room needs no world to identify it.
    /// </summary>
    public bool IsRoomVisited(string roomName) => _visitedRooms.Contains(roomName);

    /// <summary>Records that the player has visited the room named <paramref name="roomName"/>.</summary>
    public void VisitRoom(string roomName) => _visitedRooms.Add(roomName);

    /// <summary>
    /// Whether <see cref="ChooseResponse"/> has recorded that the player chose a response. Identify the response by its
    /// dialogue's file and title, as a level names them, and by <paramref name="staticId"/>, its translation key. A
    /// response without a static ID in the file has its untranslated text as its key, so it counts as another response
    /// once that text is edited.
    /// </summary>
    public bool IsResponseChosen(string file, string title, string staticId) =>
        _chosenResponses.Contains(ResponseKey(file, title, staticId));

    /// <summary>
    /// Records that the player has chosen a response, identified as in <see cref="IsResponseChosen"/>.
    /// </summary>
    public void ChooseResponse(string file, string title, string staticId) =>
        _chosenResponses.Add(ResponseKey(file, title, staticId));

    /// <summary>Returns the text that identifies a response in a save, so changing it forgets every response.</summary>
    private static string ResponseKey(string file, string title, string staticId) => $"{file}/{title}/{staticId}";

    /// <summary>
    /// Gets the ID of the current save point of <paramref name="worldName"/>, or null if none has been set. Null means
    /// the player starts at the world's <c>PlayerStart</c>.
    /// </summary>
    public string? GetSavePointId(string worldName) => _savePointIds.GetValueOrDefault(worldName);

    /// <summary>
    /// Sets the ID of the current save point of <paramref name="worldName"/>, replacing any earlier one.
    /// </summary>
    public void SetSavePointId(string worldName, string savePointId) => _savePointIds[worldName] = savePointId;

    // The player's kind name, which is also its name, kept untranslated here. It is marked for translation because
    // "B-CON" sounds like "beacon" in English, so translators may need to change it.
    private static readonly string PlayerKindName = Translatable.Mark("B-CON", NameContext);

    /// <summary>
    /// Gets the kind name for <paramref name="kind"/>. A speaker's avatar is named for it, and it is an entity's name
    /// when the entity's data gives it none. Only some kinds are marked for translation; the others return their enum
    /// name, unmarked.
    /// </summary>
    private static string KindName(BodyKind kind) => kind switch
    {
        BodyKind.Robot => Translatable.Mark("Robot", KindContext),
        BodyKind.Platform => Translatable.Mark("Platform", KindContext),
        BodyKind.Block => Translatable.Mark("Block", KindContext),
        BodyKind.VerticalDoor => Translatable.Mark("Door", KindContext),
        BodyKind.Lampfly => Translatable.Mark("Lampfly", KindContext),
        // TODO: Mark BackgroundProp?
        BodyKind.BackgroundProp or BodyKind.PowerCell => kind.ToString(),
    };

    /// <summary>The translation context for kind names. It keeps them apart from entity names.</summary>
    internal const string KindContext = "entity kind";

    /// <summary>The translation context for the given names of entities.</summary>
    internal const string NameContext = "entity name";

    /// <summary>
    /// Gets <paramref name="entity"/> as a <typeparamref name="T"/>, and throws if it is of another type.
    /// </summary>
    private static T CastEntity<T>(object entity, string id) => entity switch
    {
        T value => value,
        var value => throw new InvalidOperationException($"Entity {id} is a {value.GetType().Name}, not a {typeof(T).Name}."),
    };

    /// <summary>The player. Its ID is <see cref="Constants.PlayerId"/>.</summary>
    public PlayerState Player { get; }

    /// <summary>The state of the facility, such as whether its robots are awake.</summary>
    public FacilityState Facility { get; }

    /// <summary>
    /// The Voice, the character that calls the player. It is the only speaker that isn't an entity. Dialogue names it
    /// as <c>{{Voice.Name}}:</c>.
    /// </summary>
    public CharacterState Voice { get; } = new(Translatable.Mark("Voice", KindContext));

    /// <summary>
    /// Gets the entity with <paramref name="id"/>. Throws <see cref="KeyNotFoundException"/> if there is no such
    /// entity.
    /// </summary>
    public EntityState GetEntity(string id) => _entities[id];

    /// <summary>
    /// Gets the entity with <paramref name="id"/> as a <typeparamref name="T"/>. Throws
    /// <see cref="KeyNotFoundException"/> if there is no such entity, and <see cref="InvalidOperationException"/> if it
    /// isn't a <typeparamref name="T"/>.
    /// </summary>
    public T GetEntity<T>(string id) where T : EntityState => CastEntity<T>(GetEntity(id), id);

    /// <summary>
    /// Gets the entity with the untranslated name <paramref name="name"/>: a given name from the level data, or the
    /// player's name. An entity with no given name can't be found this way. The search covers every world populated so
    /// far. Throws <see cref="KeyNotFoundException"/> if no entity matches.
    /// </summary>
    public EntityState GetEntityNamed(string name) => _entitiesByName[name];

    /// <summary>
    /// Gets the speaker whose translated name is <paramref name="name"/>, as a dialogue line gives it: the
    /// <see cref="Voice"/>, or else an entity from any world populated so far. Entities with no name of their own share
    /// their kind's name, and so its avatar, so any one of them will do. Returns null if neither matches.
    /// </summary>
    public CharacterState? GetSpeaker(string name) =>
        Voice.Name == name ? Voice : _entities.Values.FirstOrDefault(entity => entity.Name == name);

    /// <summary>Gives Core access to the player through its interface.</summary>
    IGameState.IPlayerState IGameState.Player => Player;

    /// <summary>Gives Core access to the facility's state through its interface.</summary>
    IGameState.IFacilityState IGameState.Facility => Facility;

    T IGameState.GetEntity<T>(string id) => CastEntity<T>(_entities[id], id);
}
