using System;

using BodyCheck.Core.Tasks;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// The signal from the VGA card to the monitor, on which a <see cref="SignalFault"/> can be played, and which shows a
/// sustained fault while <see cref="SustainedStrength"/> is above zero. It changes how a
/// <see cref="LowResViewportContainer"/> draws its viewport, so a fault affects everything in the viewport, the
/// interface included, as a fault in the cable would. It runs in real time, so a fault continues while the game is
/// paused or slowed. A fault that is playing or latched is shown in place of the sustained fault.
/// </summary>
public partial class MonitorSignal : Node
{
    /// <summary>
    /// How long the sustained fault takes to die away from a strength of 1, in seconds of real time. It dies away from
    /// a lower strength in proportionally less time.
    /// </summary>
    public const float SustainedFallTime = 0.25f;

    private readonly ShaderMaterial _material = new()
    {
        Shader = GD.Load<Shader>("res://bodycheck/look/signal_fault.gdshader"),
    };

    /// <summary>Chooses the pins that each fault drops.</summary>
    private readonly Random _random = new();

    private SignalFault? _fault;
    /// <summary>How many faults have been played, which tells a task whether its fault has been replaced.</summary>
    private int _plays;
    private ColorPins _pins;
    /// <summary>The real time since <see cref="_fault"/> started.</summary>
    private float _time;

    /// <summary>The strength of the sustained fault that is shown, which falls behind a drop in the strength set.</summary>
    private float _sustainedShown;
    /// <summary>The real time since the sustained fault appeared.</summary>
    private float _sustainedTime;

    /// <summary>The real time since this node started processing, which chooses the shader's random values.</summary>
    private float _clock;

    /// <summary>Creates the signal that <paramref name="view"/> draws its viewport through.</summary>
    public MonitorSignal(LowResViewportContainer view)
    {
        ProcessMode = ProcessModeEnum.Always;
        view.Material = _material;
    }

    /// <summary>Whether a fault is playing and hasn't reached its end. A latched fault isn't playing.</summary>
    public bool IsPlaying => _fault != null && _time < _fault.Duration;

    /// <summary>Whether a fault that <see cref="SignalFault.Latches"/> has reached its end and shows its last state.</summary>
    public bool IsLatched => _fault is { Latches: true } && _time >= _fault.Duration;

    /// <summary>
    /// Plays <paramref name="fault"/> from its start, in place of any fault that is playing or latched. It drops the
    /// same pins as a latched fault, so that it can continue that fault, and chooses new pins otherwise.
    /// </summary>
    public void Play(SignalFault fault)
    {
        if (!IsLatched)
        {
            _pins = ColorPins.Choose(_random);
        }
        _fault = fault;
        _time = 0;
        _plays++;
    }

    /// <summary>
    /// Plays <paramref name="fault"/> as <see cref="Play(SignalFault)"/> does, and returns a task on
    /// <paramref name="tick"/> that finishes once the fault stops playing: at its end, when it latches, or when another
    /// fault replaces it. Await it to start what follows the fault, such as a change of scene once the fault has
    /// latched.
    /// </summary>
    public TickTask Play(ITick tick, SignalFault fault)
    {
        Play(fault);
        int played = _plays;
        return tick.While(() => _plays == played && IsPlaying);
    }

    /// <summary>
    /// The strength of the sustained fault for continuous damage, from 0, none, upward. Set it on every tick while the
    /// damage lasts, such as to <see cref="SignalFault.SustainedStrengthAfter"/> the time under damage, and to 0 when the
    /// damage stops. A rise shows at once. A fall shows gradually, by 1 in each <see cref="SustainedFallTime"/>, so that
    /// the fault dies away instead of stopping.
    /// </summary>
    public float SustainedStrength { get; set; }

    public override void _Process(double delta)
    {
        // Engine.TimeScale scales delta, so dividing by it gives real time.
        float realDelta = (float)(delta / Engine.TimeScale);
        _clock += realDelta;

        _sustainedShown = Mathf.Max(
            SustainedStrength,
            Mathf.MoveToward(_sustainedShown, 0, realDelta / SustainedFallTime));
        _sustainedTime = _sustainedShown > 0 ? _sustainedTime + realDelta : 0;

        (PlayedState(realDelta) ?? SustainedState()).ApplyTo(_material);
        // A new seed for each frame at 60 frames a second changes the random shifts and streaks.
        _material.SetShaderParameter("seed", Mathf.Floor(_clock * 60));
    }

    /// <summary>
    /// Advances the played fault by <paramref name="realDelta"/>, and returns its state. Returns null if no fault is
    /// playing or latched.
    /// </summary>
    private SignalState? PlayedState(float realDelta)
    {
        if (_fault == null)
        {
            return null;
        }
        _time += realDelta;
        if (_time < _fault.Duration)
        {
            return _fault.StateAt(_time, _pins);
        }
        if (_fault.Latches)
        {
            return _fault.StateAt(_fault.Duration, _pins);
        }
        _fault = null;
        return null;
    }

    /// <summary>The state of the sustained fault, which is clean while its strength is 0.</summary>
    private SignalState SustainedState() =>
        _sustainedShown > 0 ? SignalFault.Sustained(_sustainedTime, _sustainedShown) : SignalState.Clean;
}
