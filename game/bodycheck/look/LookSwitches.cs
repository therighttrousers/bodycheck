using System;
using System.Collections.Generic;

using BodyCheck.Input;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Switches parts of the look on and off, and tunes them, from the number keys, so that the look can be judged by eye.
/// Each key change is applied at once, even while the game is paused.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>1: low resolution (320x240) or the window's resolution.</item>
/// <item>3: stepped animation on or off.</item>
/// <item>4: the colour pass on or off.</item>
/// <item>5: dither on or off.</item>
/// <item>6: the palette shown in place of the game, or not.</item>
/// <item>7 and 8: lower and raise the lightness spread.</item>
/// <item>9 and 0: lower and raise the chroma spread.</item>
/// <item>Minus: play the chosen signal fault again.</item>
/// <item>Equals: choose the next signal fault of <see cref="SignalFault.Candidates"/>, and play it.</item>
/// <item>Backslash, held: show the sustained fault, as continuous damage would for as long as it is held.</item>
/// </list>
/// </remarks>
public partial class LookSwitches : Node
{
    /// <summary>The resolution of the world when it is set to low resolution.</summary>
    private static readonly Vector2I LowResolution = new(320, 240);

    private readonly LowResViewportContainer _worldView;
    private readonly ColorPass _colorPass;
    private readonly AnimationStepper _animationStepper;
    private readonly MonitorSignal _monitorSignal;
    /// <summary>Each key's action, with what it changes.</summary>
    private readonly (InputAction Action, Action Change)[] _keys;
    /// <summary>The key that simulates continuous damage while it is held.</summary>
    private readonly InputAction _sustain;

    private bool _lowRes = true;
    private bool _dither = true;
    private bool _stepAnimations = true;
    /// <summary>The index of the chosen fault in <see cref="SignalFault.Candidates"/>.</summary>
    private int _fault;
    /// <summary>How long <see cref="_sustain"/> has been held, in seconds of game time. 0 while it isn't held.</summary>
    private float _sustainTime;

    /// <summary>
    /// Creates the switches for the given parts of the look. Their settings are applied when the node is ready.
    /// </summary>
    /// <param name="view">The view whose resolution key 1 switches.</param>
    /// <param name="colorPass">The colour pass that keys 4 to 0 change.</param>
    /// <param name="animationStepper">The stepper that key 3 turns on and off.</param>
    /// <param name="monitorSignal">The signal that the minus, equals and backslash keys show faults on.</param>
    /// <param name="debug">The input context whose <c>look_*</c> actions are the keys.</param>
    public LookSwitches(
        LowResViewportContainer view,
        ColorPass colorPass,
        AnimationStepper animationStepper,
        MonitorSignal monitorSignal,
        InputContext debug)
    {
        _worldView = view;
        _colorPass = colorPass;
        _animationStepper = animationStepper;
        _monitorSignal = monitorSignal;
        _sustain = debug.Action("look_fault_sustain");
        _keys =
        [
            (debug.Action("look_resolution"), () => _lowRes = !_lowRes),
            (debug.Action("look_animation"), () => _stepAnimations = !_stepAnimations),
            (debug.Action("look_color_pass"), () => _colorPass.Visible = !_colorPass.Visible),
            (debug.Action("look_dither"), () => _dither = !_dither),
            (debug.Action("look_palette"), () => _colorPass.PaletteShown = !_colorPass.PaletteShown),
            (debug.Action("look_lightness_down"), () => _colorPass.LightnessSpread -= 0.01f),
            (debug.Action("look_lightness_up"), () => _colorPass.LightnessSpread += 0.01f),
            (debug.Action("look_chroma_down"), () => _colorPass.ChromaSpread -= 0.005f),
            (debug.Action("look_chroma_up"), () => _colorPass.ChromaSpread += 0.005f),
            (debug.Action("look_fault_again"), PlayFault),
            (debug.Action("look_fault_next"), () =>
            {
                _fault = (_fault + 1) % SignalFault.Candidates.Count;
                PlayFault();
            }),
        ];
    }

    /// <summary>
    /// Raised whenever the look is applied, including once when the node is ready. The world's viewport size may have
    /// changed, as key 1 switches the resolution, so a handler that needs that size must reread it.
    /// </summary>
    public event Action? Changed;

    /// <summary>A short description of the current look, such as its resolution and animation settings.</summary>
    public string Summary
    {
        get
        {
            var parts = new List<string>
            {
                _lowRes ? $"{LowResolution.X}x{LowResolution.Y}" : "native",
                _stepAnimations ? "stepped animation" : "smooth animation",
                // The colour settings only apply while the colour pass is shown.
                _colorPass.Visible
                    ? (_dither ? $"dither {_colorPass.LightnessSpread:0.00}/{_colorPass.ChromaSpread:0.000}" : "no dither")
                    : "full colour",
                $"fault {SignalFault.Candidates[_fault].Name}",
            };
            return string.Join(", ", parts);
        }
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        Apply();
    }

    /// <summary>Changes the look for each key pressed on this tick, then applies it once.</summary>
    public override void _PhysicsProcess(double delta)
    {
        // The strength is set only while the key is held and on its release, so that it doesn't override the game's.
        if (_sustain.Held)
        {
            _sustainTime += (float)delta;
            _monitorSignal.SustainedStrength = SignalFault.SustainedStrength(_sustainTime);
        }
        else if (_sustainTime > 0)
        {
            _sustainTime = 0;
            _monitorSignal.SustainedStrength = 0;
        }

        bool changed = false;
        foreach ((InputAction action, Action change) in _keys)
        {
            if (action.JustPressed)
            {
                change();
                changed = true;
            }
        }
        if (changed)
        {
            Apply();
        }
    }

    /// <summary>Plays the chosen fault on the monitor's signal.</summary>
    private void PlayFault() => _monitorSignal.Play(SignalFault.Candidates[_fault]);

    /// <summary>
    /// Applies the current settings to the world, the colour pass and the animation stepper, then logs the look and
    /// raises <see cref="Changed"/>.
    /// </summary>
    private void Apply()
    {
        // A null resolution draws the world at the window's size.
        _worldView.Resolution = _lowRes ? LowResolution : null;

        _colorPass.Dither = _dither;
        _animationStepper.Enabled = _stepAnimations;

        GD.Print($"Look: {Summary}");
        Changed?.Invoke();
    }
}
