using System;
using System.IO;

using BodyCheck.State;

using GdUnit4;

using Godot;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// Tests saving and restoring the user's state. The settings are the engine's own, so each test leaves them as it found
/// them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class UserStateTest
{
    private string _directory = null!;
    private string _locale = null!;
    private float[] _volumes = null!;

    private string FilePath => Path.Combine(_directory, "user.json");

    [BeforeTest]
    public void Setup()
    {
        _directory = Path.Combine(Path.GetTempPath(), "bodycheck-user-state-test-" + Guid.NewGuid());
        Directory.CreateDirectory(_directory);
        _locale = TranslationServer.GetLocale();
        _volumes = new float[AudioServer.BusCount];
        for (int bus = 0; bus < _volumes.Length; bus++)
        {
            _volumes[bus] = EngineSettings.GetBusVolume(bus);
        }
    }

    [AfterTest]
    public void Teardown()
    {
        TranslationServer.SetLocale(_locale);
        for (int bus = 0; bus < _volumes.Length; bus++)
        {
            EngineSettings.SetBusVolume(bus, _volumes[bus]);
        }
        Remapping.RestoreDefaults(InputDevice.Keyboard);
        Remapping.RestoreDefaults(InputDevice.Gamepad);
        Directory.Delete(_directory, recursive: true);
    }

    [TestCase]
    public void A_saved_state_is_restored()
    {
        UserState user = AutoFree(new UserState())!;
        int music = AudioServer.GetBusIndex("Music");
        int effects = AudioServer.GetBusIndex("Sfx");
        user.SaveSlot = 3;
        user.LanguageChosen = true;
        TranslationServer.SetLocale("es");
        EngineSettings.SetBusVolume(music, 0.25f);
        EngineSettings.SetBusVolume(effects, 0);
        user.Save(FilePath);

        user.SaveSlot = 0;
        user.LanguageChosen = false;
        TranslationServer.SetLocale("en");
        EngineSettings.SetBusVolume(music, 1);
        EngineSettings.SetBusVolume(effects, 1);
        user.Load(FilePath);

        AssertThat(user.SaveSlot).IsEqual(3);
        AssertThat(user.LanguageChosen).IsTrue();
        AssertThat(TranslationServer.GetLocale()).IsEqual("es");
        AssertThat(EngineSettings.GetBusVolume(music)).IsEqualApprox(0.25f, 0.001f);
        AssertThat(EngineSettings.GetBusVolume(effects)).IsEqual(0f);
    }

    /// <summary>Jump, phase and spawn exchange keys in a cycle, which no single swap makes.</summary>
    [TestCase]
    public void Changed_bindings_are_saved_by_name_and_restored()
    {
        UserState user = AutoFree(new UserState())!;
        Remapping.Bind(RemappableAction.Jump, new ControlInput.KeyInput(Key.X));
        Remapping.Bind(RemappableAction.Phase, new ControlInput.KeyInput(Key.Z));
        Remapping.Bind(RemappableAction.Interact, new ControlInput.TriggerInput(JoyAxis.TriggerRight));
        Remapping.MoveStick = Stick.Right;
        user.Save(FilePath);
        string saved = File.ReadAllText(FilePath);
        AssertThat(saved).Contains("\"Jump\": \"X\"");
        AssertThat(saved).Contains("\"Interact\": \"TriggerRight\"");
        AssertThat(saved).NotContains("\"Map\"");

        Remapping.RestoreDefaults(InputDevice.Keyboard);
        Remapping.RestoreDefaults(InputDevice.Gamepad);
        user.Load(FilePath);
        AssertThat(Remapping.InputOf(RemappableAction.Jump, InputDevice.Keyboard)).IsEqual(new ControlInput.KeyInput(Key.X));
        AssertThat(Remapping.InputOf(RemappableAction.Phase, InputDevice.Keyboard)).IsEqual(new ControlInput.KeyInput(Key.Z));
        AssertThat(Remapping.InputOf(RemappableAction.Spawn, InputDevice.Keyboard)).IsEqual(new ControlInput.KeyInput(Key.C));
        AssertThat(Remapping.InputOf(RemappableAction.Interact, InputDevice.Gamepad))
            .IsEqual(new ControlInput.TriggerInput(JoyAxis.TriggerRight));
        AssertThat(Remapping.InputOf(RemappableAction.Spawn, InputDevice.Gamepad))
            .IsEqual(new ControlInput.ButtonInput(JoyButton.Y));
        AssertThat(Remapping.MoveStick).IsEqual(Stick.Right);
    }

    /// <summary>Otherwise the game would stop following the operating system's language after its first run.</summary>
    [TestCase]
    public void A_language_that_the_player_did_not_choose_is_not_saved()
    {
        UserState user = AutoFree(new UserState())!;
        user.LanguageChosen = false;
        user.Save(FilePath);
        TranslationServer.SetLocale("es");
        user.Load(FilePath);
        AssertThat(TranslationServer.GetLocale()).IsEqual("es");
        AssertThat(user.LanguageChosen).IsFalse();
    }

    [TestCase("null")]
    [TestCase("""{ "SaveSlot": 2, "MusicVolume": "loud" }""")]
    [TestCase("""{ "SaveSlot": 2, "MusicVolume": -1 }""")]
    [TestCase("""{ "SaveSlot": 2, "Language": null }""")]
    [TestCase("""{ "SaveSlot": 100 }""")]
    [TestCase("""{ "SaveSlot": 2, "KeyboardBindings": { "Jump": "Spacebar" } }""")]
    [TestCase("""{ "SaveSlot": 2, "KeyboardBindings": { "Jump": null } }""")]
    [TestCase("""{ "SaveSlot": 2, "KeyboardBindings": { "Fly": "X" } }""")]
    [TestCase("""{ "SaveSlot": 2, "GamepadBindings": { "Jump": "Space" } }""")]
    public void An_invalid_file_changes_nothing_and_is_kept_aside(string text)
    {
        UserState user = AutoFree(new UserState())!;
        File.WriteAllText(FilePath, text);
        Thrown<StateFileException>(() => user.Load(FilePath));
        AssertThat(user.SaveSlot).IsEqual(0);
        AssertThat(File.Exists(FilePath)).IsFalse();
        AssertThat(File.ReadAllText(Path.Combine(_directory, "user.bad.json"))).IsEqual(text);
    }
}
