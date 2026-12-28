using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using BodyCheck.Core;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// The state of the user, as opposed to the state of one game: which save slot is played, and the settings. It is an
/// autoload, so it lasts for the whole process, and <see cref="Current"/> is the only instance. It restores the user's
/// state from <see cref="GamePath"/> before the first scene enters the tree.
/// </summary>
/// <remarks>
/// <para>
/// The engine stores the settings, such as the volumes, so they aren't properties here. Read and change them in the
/// engine. Call <see cref="RequestSave"/> after each change to a setting or to a property of this class.
/// </para>
/// <para>
/// To add a setting, add an entry to the table that the constructor makes.
/// </para>
/// <para>
/// A headless run, such as a test, neither restores nor saves the user's state, so that the user's settings can't
/// change its result, and it can't change the user's settings.
/// </para>
/// </remarks>
public partial class UserState : Node
{
    /// <summary>The Godot path of the file that contains the user's state.</summary>
    public const string GamePath = "user://user.json";

    /// <summary>How long after the last request the file is written, in real seconds.</summary>
    private const double SaveDelay = 0.5;

    /// <summary>The user state of the running game.</summary>
    public static UserState Current { get; private set; } = null!;

    /// <summary>The save slot that the game loads from and saves to, which the file select menu focuses first.</summary>
    public int SaveSlot { get; set; }

    /// <summary>
    /// Whether the player chose the engine's current locale. If false, the game follows the operating system's
    /// language, and no language is saved. Set it whenever you change the locale.
    /// </summary>
    public bool LanguageChosen { get; set; }

    private readonly ISetting[] _settings;
    private readonly bool _persists = DisplayServer.GetName() != "headless";
    private Timer _saveTimer = null!;
    private bool _savePending;

    public UserState()
    {
        _settings =
        [
            new Setting<int>("SaveSlot", UserStateJson.Files.Int32, () => SaveSlot, slot => SaveSlot = slot)
            {
                IsValid = slot => slot is >= SaveStore.FirstSlot and < SaveStore.MaxSlotCount,
            },
            new Setting<string>("Language", UserStateJson.Files.String, TranslationServer.GetLocale, ChooseLanguage)
            {
                IsSaved = () => LanguageChosen,
            },
            new Setting<bool>(
                "Fullscreen",
                UserStateJson.Files.Boolean,
                () => EngineSettings.IsFullscreen(GameWindow),
                fullscreen => EngineSettings.SetFullscreen(GameWindow, fullscreen))
            {
                // Godot ignores changes to the mode of a window embedded in the editor, so its mode isn't the user's.
                IsSaved = () => !Engine.IsEmbeddedInEditor(),
            },
            Volume("Master"),
            Volume("Music"),
            Volume("Sfx"),
            Bindings("KeyboardBindings", InputDevice.Keyboard),
            Bindings("GamepadBindings", InputDevice.Gamepad),
            new Setting<Stick>(
                "MoveStick", UserStateJson.Files.Stick, () => Remapping.MoveStick, stick => Remapping.MoveStick = stick)
            {
                // As with the other bindings, so that the default can change.
                IsSaved = () => Remapping.MoveStick != Stick.Left,
            },
        ];
    }

    private static Window GameWindow => ((SceneTree)Engine.GetMainLoop()).Root;

    private static Setting<float> Volume(string bus) => new(
        $"{bus}Volume",
        UserStateJson.Files.Single,
        () => EngineSettings.GetBusVolume(AudioServer.GetBusIndex(bus)),
        volume => EngineSettings.SetBusVolume(AudioServer.GetBusIndex(bus), volume))
    {
        IsValid = volume => volume >= 0,
    };

    /// <summary>Only the bindings that the player changed are saved, so the others follow the game's defaults.</summary>
    private static Setting<Dictionary<RemappableAction, string>> Bindings(string key, InputDevice device) => new(
        key,
        UserStateJson.Files.DictionaryRemappableActionString,
        () => Remapping.GetChanges(device),
        changes => Remapping.SetChanges(device, changes))
    {
        IsValid = changes => Remapping.AreValid(device, changes),
    };

    private void ChooseLanguage(string locale)
    {
        TranslationServer.SetLocale(locale);
        LanguageChosen = true;
    }

    // The settings are restored here, not in _Ready, because every node of the first scene enters the tree before any
    // node is ready.
    public override void _EnterTree()
    {
        Current = this;
        if (!_persists)
        {
            return;
        }
        try
        {
            Load(ProjectSettings.GlobalizePath(GamePath));
        }
        catch (StateFileException e)
        {
            GD.PushError(e.Message);
        }
    }

    public override void _Ready()
    {
        // The options can be changed while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        _saveTimer = new Timer { OneShot = true, WaitTime = SaveDelay, IgnoreTimeScale = true };
        AddChild(_saveTimer);
        _saveTimer.Timeout += SavePending;
    }

    // Autoloads leave the tree when the game quits.
    public override void _ExitTree() => SavePending();

    /// <summary>
    /// Has the user's state saved soon. Call this after each change, even when changes come quickly, as from a slider,
    /// because the file is written only once the requests stop, or when the game quits.
    /// </summary>
    public void RequestSave()
    {
        if (_persists)
        {
            _savePending = true;
            _saveTimer.Start();
        }
    }

    private void SavePending()
    {
        if (!_savePending)
        {
            return;
        }
        _savePending = false;
        try
        {
            Save(ProjectSettings.GlobalizePath(GamePath));
        }
        catch (StateFileException e)
        {
            GD.PushError($"The settings can't be saved: {e.Message}");
        }
    }

    /// <summary>
    /// Restores the user's state from the file at <paramref name="path"/>, an operating-system path. A setting that the
    /// file lacks is unchanged, and so is everything if there is no file. A file with an invalid value restores nothing
    /// and is moved aside to <c>.bad.json</c>.
    /// </summary>
    /// <exception cref="StateFileException">Thrown if the file isn't a readable user state.</exception>
    internal void Load(string path)
    {
        // Every value is read before any is applied, so that an invalid file changes nothing.
        Action[]? changes = StateFile.Read(path, "a user state the game reads", text =>
        {
            Dictionary<string, JsonElement> saved =
                JsonSerializer.Deserialize(text, UserStateJson.Files.DictionaryStringJsonElement)
                ?? throw new InvalidDataException("The file contains null.");
            return _settings
                .Where(setting => saved.ContainsKey(setting.Key))
                .Select(setting => setting.Read(saved[setting.Key]))
                .ToArray();
        });
        foreach (Action apply in changes ?? [])
        {
            apply();
        }
    }

    /// <summary>
    /// Writes the user's state to the file at <paramref name="path"/>, an operating-system path.
    /// </summary>
    /// <exception cref="StateFileException">Thrown if the file can't be written.</exception>
    internal void Save(string path)
    {
        Dictionary<string, JsonElement> saved = _settings
            .Where(setting => setting.IsSaved())
            .ToDictionary(setting => setting.Key, setting => setting.Write());
        StateFile.Write(path, JsonSerializer.Serialize(saved, UserStateJson.Files.DictionaryStringJsonElement));
    }

    /// <summary>An entry in the table of what the file contains, whatever the type of its value.</summary>
    private interface ISetting
    {
        /// <summary>The setting's name in the file. Never change it after a release, or its saved values are lost.</summary>
        string Key { get; }

        /// <summary>Whether the setting has a value to save now.</summary>
        Func<bool> IsSaved { get; }

        /// <summary>Returns the current value.</summary>
        JsonElement Write();

        /// <summary>Returns an action that applies <paramref name="saved"/>.</summary>
        /// <exception cref="InvalidDataException">The value isn't valid for the setting.</exception>
        Action Read(JsonElement saved);
    }

    /// <summary>
    /// A setting whose value is a <typeparamref name="T"/>. Supply functions that read and change the value where it is
    /// stored, which is the engine for most settings.
    /// </summary>
    private sealed record Setting<T>(string Key, JsonTypeInfo<T> Type, Func<T> Get, Action<T> Set) : ISetting
    {
        public Func<bool> IsSaved { get; init; } = () => true;

        /// <summary>Whether a value of the right type is one that the setting can have.</summary>
        public Func<T, bool> IsValid { get; init; } = _ => true;

        public JsonElement Write() => JsonSerializer.SerializeToElement(Get(), Type);

        public Action Read(JsonElement saved)
        {
            try
            {
                if (saved.Deserialize(Type) is T value && IsValid(value))
                {
                    return () => Set(value);
                }
            }
            catch (JsonException e)
            {
                throw new InvalidDataException($"{Key} can't be {saved.GetRawText()}.", e);
            }
            throw new InvalidDataException($"{Key} can't be {saved.GetRawText()}.");
        }
    }
}

/// <summary>
/// The source-generated JSON metadata for the file of <see cref="UserState"/> and the types of its values. Only
/// <see cref="UserState"/> uses it.
/// </summary>
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(float))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Stick))]
[JsonSerializable(typeof(Dictionary<RemappableAction, string>))]
internal sealed partial class UserStateJson : JsonSerializerContext
{
    /// <summary>The metadata with the options of <see cref="JsonFiles"/>, which every file the game reads uses.</summary>
    public static UserStateJson Files { get; } = new(JsonFiles.Options());
}
