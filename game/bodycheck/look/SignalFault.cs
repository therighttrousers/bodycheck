using System;
using System.Collections.Generic;

using BodyCheck.Core;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// A fault in the signal to the monitor, such as a loose VGA cable makes, which <see cref="MonitorSignal"/> plays over
/// <paramref name="Duration"/> seconds of real time. <paramref name="StateAt"/> returns the signal's state at a time
/// since the fault started, given the pins that the fault may drop. The signal is clean again after the duration,
/// unless the fault <see cref="Latches"/>.
/// </summary>
/// <param name="Name">The fault's name, which the window's title shows when the fault is chosen by a key.</param>
/// <param name="Duration">How long the fault lasts, in seconds of real time.</param>
/// <param name="StateAt">The signal's state at a time since the fault started.</param>
public sealed record SignalFault(string Name, float Duration, Func<float, ColorPins, SignalState> StateAt)
{
    /// <summary>
    /// Whether the signal stays in the fault's last state after the duration, until another fault plays. The next
    /// fault drops the same pins, so it can continue this one, as the recovery after death continues the failure.
    /// </summary>
    public bool Latches { get; init; }

    /// <summary>
    /// The fault of a hazard respawn: one pin drops, with jitter that is strongest as the contact moves. It lasts as
    /// long as the player is invulnerable, and it is made again on each read, so that it follows the current features.
    /// </summary>
    public static SignalFault HazardRespawn => new("hazard respawn", HazardRespawnDuration, (t, pins) => new SignalState
    {
        ChannelGains = pins.Channels(t >= 0.05f, false),
        Jitter = t < 0.1f ? 0.02f : 0.006f,
    });

    /// <summary>
    /// The fault of death, before the move: horizontal hold is lost and a pin drops, then the picture collapses to a
    /// bright line in the colour of the one pin left. It latches, so the line stays while the player moves to the
    /// respawn, until <see cref="Recovery"/> continues it.
    /// </summary>
    public static SignalFault Death { get; } = new("death", 0.5f, (t, pins) => new SignalState
    {
        ChannelGains = pins.Channels(t >= 0.1f, t >= 0.4f),
        Shear = 5 * Mathf.SmoothStep(0, 0.2f, t) * (1 - Ramp(t, 0.35f, 0.45f)),
        Jitter = t < 0.45f ? 0.02f : 0,
        Height = 1 - 0.995f * Mathf.SmoothStep(0.35f, 0.5f, t),
        // The beam's energy is spread over less of the screen as the picture collapses, so the line is bright.
        Brightness = 1 + 3 * Ramp(t, 0.35f, 0.5f),
    })
    { Latches = true };

    /// <summary>
    /// The fault of the recovery after death, or after loading a saved game: the picture expands from a line and
    /// settles, and the pins come back one at a time through jitter.
    /// </summary>
    public static SignalFault Recovery { get; } = new("recovery", 0.7f, (t, pins) => new SignalState
    {
        ChannelGains = pins.Channels(t < 0.35f, t < 0.5f),
        Height = 0.005f + 0.995f * Mathf.SmoothStep(0, 0.2f, t) + Settle(t, 0.2f, 0.05f, 5, 8),
        Brightness = 1 + 3 * (1 - Mathf.SmoothStep(0, 0.15f, t)),
        Roll = Settle(t, 0.05f, 0.1f, 3, 6),
        Jitter = 0.015f * (1 - Ramp(t, 0.4f, 0.7f)),
    });

    /// <summary>
    /// The fault of damage that doesn't move the player: a short, mild degauss, which mustn't distract a player in the
    /// middle of something difficult for long. A dropped pin means a respawn, so it drops none.
    /// </summary>
    public static SignalFault Damage { get; } = new("damage", 0.25f, (t, pins) => Degauss(t, 0.25f, 1 / 4f));

    /// <summary>
    /// Everything at once: tearing, interference, colours separating, two rolls, ringing and both pins. Too much for
    /// play, but it shows what the shader can do, and may suit the end of the credits or a transition between menus.
    /// </summary>
    public static SignalFault Meltdown { get; } = new("meltdown", 1.2f, (t, pins) => new SignalState
    {
        ChannelGains = pins.Channels(t >= 0.05f, t >= 0.4f),
        Jitter = 0.02f * (1 - Ramp(t, 0.8f, 1.1f)),
        Shear = 6 * Mathf.SmoothStep(0, 0.2f, t) * (1 - Ramp(t, 0.4f, 0.45f)),
        Roll = 2 * Mathf.SmoothStep(0.3f, 0.8f, t) + Settle(t, 0.8f, 0.06f, 5, 8),
        Ghost = 0.5f * (1 - Ramp(t, 0.8f, 1.2f)),
        RedOffset = new Vector2(0.012f, 0.005f) * (1 - Mathf.SmoothStep(0.8f, 1.0f, t)),
        BlueOffset = new Vector2(-0.012f, -0.005f) * (1 - Mathf.SmoothStep(0.8f, 1.0f, t)),
        Streaks = 0.15f * (1 - Ramp(t, 0.6f, 0.8f)),
    });

    /// <summary>
    /// Every named fault, for <see cref="LookSwitches"/> to play by eye. A colour pin never flickers: once it drops, it
    /// stays dropped until the fault ends or recovers, because flicker over the whole screen is what most affects
    /// photosensitive players. The list is made again on each read, so that durations follow the current features.
    /// </summary>
    public static IReadOnlyList<SignalFault> All => [HazardRespawn, Death, Recovery, Damage, Meltdown];

    /// <summary>
    /// The state of the sustained fault for continuous damage, such as a beam burning the player: a degauss that
    /// doesn't die away, with jitter, and with streaks of interference that fade in as the strength rises from 0.4 to
    /// 0.5. A dropped pin means a respawn, so it drops none.
    /// </summary>
    /// <param name="t">The real time since the fault appeared, which moves the wobble.</param>
    /// <param name="strength">
    /// From 0, no fault, upward. <see cref="SustainedStrengthAfter"/> gives the strength for a time under damage, which is
    /// never above 0.5, because a stronger fault is too severe.
    /// </param>
    public static SignalState Sustained(float t, float strength) => new()
    {
        Wobble = 0.01f * strength,
        WobblePhase = t * Mathf.Tau * 10,
        RedOffset = new Vector2(0.008f, 0.003f) * strength,
        BlueOffset = new Vector2(-0.006f, -0.002f) * strength,
        Jitter = 0.016f * strength,
        Streaks = 0.03f * Ramp(strength, 0.4f, 0.5f),
        StreakLength = 0.05f,
    };

    /// <summary>
    /// The strength of the sustained fault after <paramref name="secondsUnderDamage"/> of continuous damage, in seconds
    /// of game time. It starts at 0.25, where the jitter and the colour separation match the fault "damage", so that the
    /// first moment under a beam looks like a hit. It grows to 0.5 over <see cref="Features.RobotLaserFireTime"/>, so
    /// that it is strongest as a robot's laser stops firing.
    /// </summary>
    public static float SustainedStrengthAfter(float secondsUnderDamage) =>
        0.25f + 0.25f * Mathf.Min(secondsUnderDamage / Features.Current.RobotLaserFireTime, 1);

    /// <summary>
    /// How long the fault of a hazard respawn lasts, in seconds of real time: as long as the player is invulnerable
    /// after the move. Invulnerability is in game time, which runs <see cref="Features.GameplaySpeed"/> times as fast.
    /// </summary>
    private static float HazardRespawnDuration =>
        Features.Current.PlayerRespawnInvulnerability / Features.Current.GameplaySpeed;

    /// <summary>
    /// A degauss that dies away over <paramref name="duration"/>: the picture wobbles, its colours separate, and its
    /// scanlines jitter.
    /// </summary>
    /// <param name="t">The time since the fault started.</param>
    /// <param name="duration">How long the degauss lasts, in seconds.</param>
    /// <param name="strength">
    /// The strength of the wobble and the separation. At 1, the wobble starts at 0.03 lines, and the red beam lands
    /// almost a hundredth of the picture's width from the green.
    /// </param>
    private static SignalState Degauss(float t, float duration, float strength)
    {
        float fade = strength * (1 - Ramp(t, 0, duration));
        return new SignalState
        {
            Wobble = 0.03f * fade,
            WobblePhase = t * Mathf.Tau * 10,
            RedOffset = new Vector2(0.008f, 0.003f) * fade,
            BlueOffset = new Vector2(-0.006f, -0.002f) * fade,
            Jitter = 0.004f,
        };
    }

    /// <summary>Rises linearly from 0 at <paramref name="start"/> to 1 at <paramref name="end"/>.</summary>
    private static float Ramp(float t, float start, float end) => Mathf.Clamp((t - start) / (end - start), 0, 1);

    /// <summary>
    /// A damped oscillation that starts at <paramref name="start"/>, as a picture makes when it locks onto sync. It is 0
    /// before then.
    /// </summary>
    /// <param name="t">The time since the fault started.</param>
    /// <param name="start">When the oscillation starts.</param>
    /// <param name="size">The size of its first swing.</param>
    /// <param name="frequency">Its frequency, in hertz.</param>
    /// <param name="damping">How quickly it dies away, per second.</param>
    private static float Settle(float t, float start, float size, float frequency, float damping) =>
        t < start ? 0 : size * Mathf.Exp(-damping * (t - start)) * Mathf.Sin((t - start) * Mathf.Tau * frequency);
}

/// <summary>
/// The two colour pins that a <see cref="SignalFault"/> may drop, in the order it drops them: 0 for red, 1 for green and
/// 2 for blue. They differ.
/// </summary>
public readonly record struct ColorPins(int First, int Second)
{
    /// <summary>Chooses two different pins at random.</summary>
    public static ColorPins Choose(Random random)
    {
        int first = random.Next(3);
        return new ColorPins(first, (first + 1 + random.Next(2)) % 3);
    }

    /// <summary>
    /// The gains of the red, green and blue channels, for <see cref="SignalState.ChannelGains"/>, with the gain of each
    /// dropped pin at 0.
    /// </summary>
    public Vector3 Channels(bool firstDropped, bool secondDropped)
    {
        Vector3 gains = Vector3.One;
        if (firstDropped)
        {
            gains[First] = 0;
        }
        if (secondDropped)
        {
            gains[Second] = 0;
        }
        return gains;
    }
}
