using BodyCheck.Core;

using Godot;

namespace BodyCheck.Modes;

/// <summary>
/// Muffles the game's sound by mode: fully in <see cref="GameMode.Menu"/>, <see cref="GameMode.Map"/>,
/// <see cref="GameMode.EndingMap"/> and <see cref="GameMode.Phasing"/>, gradually in
/// <see cref="GameMode.SlowingForPhase"/>, and not at all in <see cref="GameMode.Playing"/> or
/// <see cref="GameMode.Cutscene"/>.
/// </summary>
/// <remarks>
/// It muffles with the first low-pass filter on the `Game` bus, which carries every sound but the interface's, so
/// that menus sound clear. The filter's cutoff in the audio bus layout is the cutoff when fully muffled, and its slope
/// sets how sharply it cuts above that cutoff. Without such a bus and filter, the muffler does nothing, and it warns
/// when it starts.
/// The layout disables the filter so that the editor doesn't muffle sound, and the muffler enables it only while
/// muffling.
/// The muffler keeps no muffling state of its own. It sets the cutoff each frame from the game mode and
/// <see cref="GameModeManager.SlowdownFactor"/>, so it can't drift from the slowdown.
/// </remarks>
public partial class Muffler : Node
{
    // The cutoff, in hertz, at which the filter muffles nothing: just above human hearing, and the highest the
    // engine allows.
    private const float OpenCutoff = 20500;

    /// <summary>
    /// The exponent that shapes muffling during a slowdown. Muffling is measured in octaves of cutoff, so at 0.5 the
    /// sound is half muffled a quarter of the way through the slowdown. Below 1, it muffles quickly at first and more
    /// slowly toward the end.
    /// </summary>
    private const float SlowdownCurve = 0.5f;

    /// <summary>The name of the audio bus that the muffler filters.</summary>
    private const string GameBus = "Game";

    /// <summary>The manager whose mode and slowdown decide how muffled the sound is.</summary>
    private readonly GameModeManager _gameModeManager;

    /// <summary>The index of the `Game` bus.</summary>
    private int _bus;

    /// <summary>The `Game` bus's first low-pass filter, or null if the layout has none.</summary>
    private AudioEffectLowPassFilter? _filter;

    /// <summary>The filter's index on the `Game` bus, for enabling and disabling it.</summary>
    private int _filterIndex;

    /// <summary>The cutoff that the layout sets, which is the cutoff when fully muffled.</summary>
    private float _closedCutoff;

    /// <summary>Receives the manager to read the game mode and slowdown from.</summary>
    public Muffler(GameModeManager gameModeManager)
    {
        _gameModeManager = gameModeManager;
    }

    public override void _Ready()
    {
        // Runs while the tree is paused, so that the sound stays muffled during menus and maps.
        ProcessMode = ProcessModeEnum.Always;
        _bus = AudioServer.GetBusIndex(GameBus);
        // Reads the cutoff before _Process changes it, because the layout's cutoff is the fully muffled value.
        // The index is -1 if the layout has no such bus.
        for (int i = 0; _bus >= 0 && i < AudioServer.GetBusEffectCount(_bus); i++)
        {
            if (AudioServer.GetBusEffect(_bus, i) is AudioEffectLowPassFilter filter)
            {
                _filter = filter;
                _filterIndex = i;
                _closedCutoff = filter.CutoffHz;
                return;
            }
        }
        GD.PushWarning($"There is no {GameBus} bus with a low-pass filter, so sound won't be muffled.");
    }

    public override void _Process(double delta)
    {
        if (_filter is null)
        {
            return;
        }

        // Muffling is 0 while playing or in a cutscene, rises with the slowdown, and is 1 in the other modes.
        float muffling = _gameModeManager.GameMode switch
        {
            GameMode.Playing or GameMode.Cutscene => 0,
            GameMode.SlowingForPhase => Mathf.Pow((float)Mathf.Clamp(
                (1 - _gameModeManager.SlowdownFactor) / (1 - GameModeState.SlowestSlowdownFactor), 0, 1), SlowdownCurve),
            _ => 1,
        };
        // Enabled only while muffling, since the layout disables the filter so that the editor doesn't muffle sound.
        AudioServer.SetBusEffectEnabled(_bus, _filterIndex, muffling > 0);
        // The cutoff is interpolated by ratio, since pitch is logarithmic.
        _filter.CutoffHz = OpenCutoff * Mathf.Pow(_closedCutoff / OpenCutoff, muffling);
    }

    /// <summary>
    /// Leaves the filter as the layout sets it, disabled and at its cutoff, so that the scene that comes next isn't
    /// muffled.
    /// </summary>
    public override void _ExitTree()
    {
        if (_filter is null)
        {
            return;
        }
        AudioServer.SetBusEffectEnabled(_bus, _filterIndex, false);
        _filter.CutoffHz = _closedCutoff;
    }
}
