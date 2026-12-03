# Pairwise choices

Each pair shows two versions of the same comment, in a random order, above the code it describes. After "Choice:", write 1 or 2 for the clearer one, or = if neither is clearer. Add a note if you like. The key is in `pairs-key.md`.

## Pair 1

`game/bodycheck/state/GameState.cs`, before line 48 of version 1

Version 1:

```csharp
    /// <summary>
    /// Restores a game's state from <paramref name="save"/>. Only the player's state is made now, from its saved data
    /// if there is any; every other entity's saved data is kept unclaimed until <see cref="Fill"/> builds that entity.
    /// </summary>
```
Version 2:

```csharp
    /// <summary>
    /// Restores a game from <paramref name="save"/>. Loading is lazy: this creates only the player's state; every
    /// other entity's saved data is retained until <see cref="Fill"/> claims it for that entity.
    /// </summary>
```
Code:

```csharp
    public GameState(SaveData save)
        : this(save.Started, save.Story, save.Entities.GetValueOrDefault(Constants.PlayerId) as PlayerData)
    {
        WorldName = save.WorldName;
```

Choice: 2

## Pair 2

`src/BodyCheck.Core/Controllers/PlatformController.cs`, before line 21 of version 1

Version 1:

```csharp
    // Whether the platform is currently heading for _rangeB rather than _rangeA.
```
Version 2:

```csharp
    // Whether the platform is currently heading toward _rangeB rather than _rangeA.
```
Code:

```csharp
    private bool _towardB = true;
    private readonly StallDetector _stall = new(new StallTuning
    {
        MinSpeed = () => Features.Current.PlatformStallSpeed,
```

Choice: 2

## Pair 3

`game/bodycheck/state/GameState.cs`, before line 186 of version 1

Version 1:

```csharp
    // Throws InvalidOperationException, rather than InvalidCastException, as IGameState.GetEntity promises.
```
Version 2:

```csharp
    /// <summary>
    /// Returns <paramref name="entity"/> as a <typeparamref name="T"/>. Throws <see cref="InvalidOperationException"/>,
    /// which names the entity with <paramref name="id"/>, if it isn't one.
    /// </summary>
```
Code:

```csharp
    private static T CastEntity<T>(object entity, string id) => entity switch
    {
        T value => value,
        var value => throw new InvalidOperationException($"Entity {id} is a {value.GetType().Name}, not a {typeof(T).Name}."),
```

Choice: 2

## Pair 4

`game/bodycheck/state/GameState.cs`, before line 202 of version 1

Version 1:

```csharp
    /// <summary>
    /// Returns <paramref name="entity"/>, the state of the entity with <paramref name="id"/>, as a
    /// <typeparamref name="T"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the state isn't a <typeparamref name="T"/>.</exception>
```
Version 2:

```csharp
    /// <summary>
    /// Returns <paramref name="entity"/> as a <typeparamref name="T"/>. Throws <see cref="InvalidOperationException"/>,
    /// which names the entity with <paramref name="id"/>, if it isn't one.
    /// </summary>
```
Code:

```csharp
    private static T CastEntity<T>(object entity, string id) => entity switch
    {
        T value => value,
        var value => throw new InvalidOperationException($"Entity {id} is a {value.GetType().Name}, not a {typeof(T).Name}."),
```

Choice: 1

## Pair 5

`game/bodycheck/state/GameState.cs`, before line 210 of version 1

Version 1:

```csharp
    /// <summary>The Voice, a character with no body that can still speak in dialogue.</summary>
```
Version 2:

```csharp
    /// <summary>The Voice, a character with no body that dialogue can use as a speaker.</summary>
```
Code:

```csharp
    public CharacterState Voice { get; } = new(Translatable.Mark("Voice", KindContext));

    public EntityState GetEntity(string id) => _entities[id];

```

Choice: 1

## Pair 6

`game/bodycheck/state/GameState.cs`, before line 45 of version 1

Version 1:

```csharp
    /// <summary>
    /// Creates the state of a game loaded from <paramref name="save"/>. Only the player's state is created now. The
    /// other entities' saved data is kept until <see cref="Fill"/> fills in a world that has those entities.
    /// </summary>
```
Version 2:

```csharp
    /// <summary>
    /// Creates the state of a game loaded from <paramref name="save"/>. Only the player's state is created now. Each
    /// other entity's state is created from its saved data when <see cref="Fill"/> first fills in its world.
    /// </summary>
```
Code:

```csharp
    public GameState(SaveData save)
        : this(save.Started, save.Story, save.Entities.GetValueOrDefault(Constants.PlayerId) as PlayerData)
    {
        WorldName = save.WorldName;
```

Choice: 2

## Pair 7

`game/bodycheck/state/GameState.cs`, before line 173 of version 1

Version 1:

```csharp
    // TRANSLATORS: The player's name, which is also the name of its kind.
```
Version 2:

```csharp
    // The player's kind's name, which is also the player's name.
```
Code:

```csharp
    private static readonly string PlayerKindName = Translatable.Mark("B-CON", KindContext);

    private static string KindName(EntityKind kind) => kind switch
    {
```

Choice: 1

## Pair 8

`game/bodycheck/state/GameState.cs`, before line 114 of version 1

Version 1:

```csharp
                // Saved data is used once. From now on, the entity's state holds it.
```
Version 2:

```csharp
                // Saved data is used once. From then on, the entity's state is the source of what is saved.
```
Code:

```csharp
                _saved.Remove(config.Id, out EntityData? saved);
                entity = config switch
                {
                    EntityConfig.VerticalDoor => new DoorState(config.Id, kindName, saved as DoorData ?? new()),
```

Choice: 2

## Pair 9

`game/bodycheck/state/GameState.cs`, before line 231 of version 1

Version 1:

```csharp
    // Core's view below. It is explicit so that GDScript, which sees only public members, can't reach it, and so
    // that it is visually separate from the game's own, equivalent members above.
    /// <inheritdoc cref="IGameState.Player"/>
```
Version 2:

```csharp
    /// <summary>Gives Core read access to the player's state.</summary>
```
Code:

```csharp
    IGameState.IPlayerState IGameState.Player => Player;

    T IGameState.GetEntity<T>(string id) => CastEntity<T>(_entities[id], id);
}
```

Choice: 2

## Pair 10

`game/bodycheck/state/GameState.cs`, before line 35 of version 1

Version 1:

```csharp
    /// <summary>Creates the state for a new game, with nothing yet filled in.</summary>
```
Version 2:

```csharp
    /// <summary>Starts a new game.</summary>
```
Code:

```csharp
    public GameState() : this(DateTimeOffset.Now, story: null, player: null) { }

    public GameState(World world) : this() => Fill(world);

```

Choice: 1
