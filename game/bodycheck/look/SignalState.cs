using Godot;

namespace BodyCheck.Look;

/// <summary>
/// The state of the signal between the VGA card and the monitor at one moment, which <see cref="MonitorSignal"/> shows.
/// Each property's default is a clean signal, so set only the faults. Distances along a scanline are in lines, the width
/// of one scanline, and other sizes are fractions of the picture's size.
/// </summary>
public sealed record SignalState
{
    /// <summary>A signal with no faults.</summary>
    public static readonly SignalState Clean = new();

    /// <summary>The gain of the red, green and blue channels. The channel of a dropped pin is 0.</summary>
    public Vector3 ChannelGains { get; init; } = Vector3.One;

    /// <summary>The gain of the whole picture.</summary>
    public float Brightness { get; init; } = 1;

    /// <summary>
    /// How far the picture has rolled up, in frames, as it does when vertical hold is lost. While it rolls, the vertical
    /// blanking interval shows as a black bar. A whole number of frames looks the same as none.
    /// </summary>
    public float Roll { get; init; }

    /// <summary>
    /// How far the bottom scanline shifts sideways, in lines, as it does when horizontal hold is lost. The picture shears
    /// into slanted bands, about one for each line of shear.
    /// </summary>
    public float Shear { get; init; }

    /// <summary>The largest random sideways shift of a scanline, in lines. The shifts change every frame.</summary>
    public float Jitter { get; init; }

    /// <summary>The strength of a reflection in the cable, which shows as a faint copy of the picture to the right.</summary>
    public float Ghost { get; init; }

    /// <summary>Where the red beam lands, relative to the green, as a fraction of the picture's size.</summary>
    public Vector2 RedOffset { get; init; }

    /// <summary>Where the blue beam lands, relative to the green, as a fraction of the picture's size.</summary>
    public Vector2 BlueOffset { get; init; }

    /// <summary>The size of a wave of sideways shifts down the picture, in lines.</summary>
    public float Wobble { get; init; }

    /// <summary>The phase of the wave that <see cref="Wobble"/> sizes, in radians.</summary>
    public float WobblePhase { get; init; }

    /// <summary>The picture's height, as a fraction of the screen's, about its centre. The rest is black.</summary>
    public float Height { get; init; } = 1;

    /// <summary>The chance that a scanline carries a streak of interference. The streaks change every frame.</summary>
    public float Streaks { get; init; }

    /// <summary>The length of a streak of interference, as a fraction of the picture's width.</summary>
    public float StreakLength { get; init; } = 0.3f;

    /// <summary>Sets the uniforms of <c>signal_fault.gdshader</c> in <paramref name="material"/> to this state.</summary>
    public void ApplyTo(ShaderMaterial material)
    {
        material.SetShaderParameter("channel_gains", ChannelGains);
        material.SetShaderParameter("brightness", Brightness);
        material.SetShaderParameter("roll", Roll);
        material.SetShaderParameter("shear", Shear);
        material.SetShaderParameter("jitter", Jitter);
        material.SetShaderParameter("ghost", Ghost);
        material.SetShaderParameter("red_offset", RedOffset);
        material.SetShaderParameter("blue_offset", BlueOffset);
        material.SetShaderParameter("wobble", Wobble);
        material.SetShaderParameter("wobble_phase", WobblePhase);
        material.SetShaderParameter("height", Height);
        material.SetShaderParameter("streaks", Streaks);
        material.SetShaderParameter("streak_length", StreakLength);
    }
}
