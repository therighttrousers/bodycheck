using System;
using System.Collections.Generic;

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
/// </list>
/// </remarks>
public partial class LookSwitches : Node
{
    /// <summary>The resolution of the world when it is set to low resolution.</summary>
    private static readonly Vector2I LowResolution = new(320, 240);

    private readonly WorldViewportContainer _worldView;
    private readonly ColorPass _colorPass;
    private readonly AnimationStepper _animationStepper;

    private bool _lowRes = true;
    private bool _dither = true;
    private bool _stepAnimations = true;

    /// <summary>
    /// Creates the switches for the given parts of the look. Their settings are applied when the node is ready.
    /// </summary>
    public LookSwitches(
        WorldViewportContainer view,
        ColorPass colorPass,
        AnimationStepper animationStepper)
    {
        _worldView = view;
        _colorPass = colorPass;
        _animationStepper = animationStepper;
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
            };
            return string.Join(", ", parts);
        }
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        Apply();
    }

    // Receives only the key presses that the UI and other nodes have not handled.
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        // There is no binding for key 2.
        switch (key.PhysicalKeycode)
        {
            case Key.Key1: _lowRes = !_lowRes; break;
            case Key.Key3: _stepAnimations = !_stepAnimations; break;
            case Key.Key4: _colorPass.Visible = !_colorPass.Visible; break;
            case Key.Key5: _dither = !_dither; break;
            case Key.Key6: _colorPass.PaletteShown = !_colorPass.PaletteShown; break;
            case Key.Key7: _colorPass.LightnessSpread -= 0.01f; break;
            case Key.Key8: _colorPass.LightnessSpread += 0.01f; break;
            case Key.Key9: _colorPass.ChromaSpread -= 0.005f; break;
            case Key.Key0: _colorPass.ChromaSpread += 0.005f; break;
            default: return;
        }
        Apply();
    }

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
