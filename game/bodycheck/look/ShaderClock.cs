using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Advances the time that the world's animated shaders use, which is game time: it slows down with the game, and stops
/// while the tree is paused. Add one to a top-level scene that shows a world. There must be at most one in the tree.
/// </summary>
/// <remarks>
/// A shader reads the time by including <c>game_time.gdshaderinc</c> and calling <c>game_time_or_real()</c>. While no
/// clock is in the tree, as in the editor, that returns the engine's <c>TIME</c>, so shaders are animated there too.
/// </remarks>
public partial class ShaderClock : Node
{
    /// <summary>The global shader uniform for the time, which the project's settings declare.</summary>
    private static readonly StringName GameTimeUniform = "game_time";

    /// <summary>The uniform's value while there is no clock, which is its default in the project's settings.</summary>
    private const float NoClock = -1;

    /// <summary>
    /// When the time starts again from 0, in seconds, so that a float stays precise enough for smooth motion. It is the
    /// engine's own limit for <c>TIME</c>.
    /// </summary>
    private readonly double _rollover =
        ProjectSettings.GetSetting("rendering/limits/time/time_rollover_secs").AsDouble();

    private double _time;

    public override void _EnterTree() => SetGameTime((float)_time);

    public override void _ExitTree() => SetGameTime(NoClock);

    /// <summary>
    /// Advances the time by <paramref name="delta"/>, which the engine's time scale has already scaled. The engine
    /// doesn't call this while the tree is paused.
    /// </summary>
    public override void _Process(double delta)
    {
        _time = (_time + delta) % _rollover;
        SetGameTime((float)_time);
    }

    private static void SetGameTime(float time) =>
        RenderingServer.GlobalShaderParameterSet(GameTimeUniform, time);
}
