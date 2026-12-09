using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using BodyCheck.Core;
using BodyCheck.Input;

using Godot;

namespace BodyCheck.Debugging;

/// <summary>
/// Shows the frame rate and times, the velocity, the last air, and the values of the <see cref="Metric"/>s that
/// <see cref="Telemetry"/> reports, in the top-right corner of the screen. Press F3 to show or hide it.
/// </summary>
/// <remarks>
/// Numbers have a sign and a fixed number of digits, so they don't shift as they change. Put it in the window's own
/// viewport, outside the <c>LowResViewportContainer</c>, so it is drawn at the window's full resolution and the colour
/// pass doesn't touch it.
/// </remarks>
public partial class DebugOverlay : CanvasLayer
{
    /// <summary>A line of the overlay, made of a label and its content.</summary>
    private readonly record struct Item(string Label, string Content)
    {
        /// <summary>
        /// Renders the line, padding the label to <paramref name="labelWidth"/> so that the separators line up.
        /// </summary>
        public string Render(int labelWidth) => Label.PadRight(labelWidth) + " | " + Content;
    }

    /// <summary>
    /// The metrics left out of the generic list. Some are shown on the hand-built lines, and the rest aren't shown at
    /// all. Each remaining metric is shown as one plain line.
    /// </summary>
    /// <remarks>
    /// <c>PredictedVelocity</c> is for testing. The corner correction metrics are left out unless someone is examining
    /// corner correction closely, since <see cref="CollisionDebug"/> draws the correction. The camera metrics are
    /// easier to understand as <see cref="CameraDebug"/> draws them.
    /// </remarks>
    private static readonly HashSet<Metric> CustomRender = [
        Metric.WorldRenderTime,
        Metric.Velocity,
        Metric.GroundSpeed,
        Metric.AirRise,
        Metric.AirRun,
        Metric.AirLand,
        Metric.AirTime,
        Metric.Feet,
        Metric.OnGround,
        Metric.PredictedVelocity,
        Metric.CornerCorrectionTime,
        Metric.CornerCorrectionCenter,
        Metric.CornerCorrectionNudge,
        Metric.CameraTarget,
        Metric.CameraWanted,
        Metric.CameraGoal,
    ];
    /// <summary>The metrics shown as plain lines, in the order of the enum.</summary>
    private static readonly Metric[] Metrics = [.. Enum.GetValues<Metric>().Where(metric => !CustomRender.Contains(metric))];
    /// <summary>
    /// The display label of each metric in <see cref="Metrics"/>, made from the metric's name in words.
    /// </summary>
    private static readonly string[] Labels = [.. Metrics.Select(metric => Words(metric.ToString()))];

    /// <summary>The text that shows the overlay's lines.</summary>
    private readonly Label _label = new();
    /// <summary>
    /// The lines shown this frame. Reused between frames, so that the list isn't reallocated each time.
    /// </summary>
    private readonly List<Item> _items = [];
    /// <summary>The action that shows and hides the overlay.</summary>
    private readonly InputAction _toggle;

    /// <summary>Creates the overlay, hidden, in the top-right corner.</summary>
    /// <param name="debug">The input context whose <c>debug_overlay</c> action shows and hides the overlay.</param>
    public DebugOverlay(InputContext debug)
    {
        _toggle = debug.Action("debug_overlay");
        Visible = false;
        Layer = (int)CanvasRole.Debug;

        // A monospaced font keeps the columns aligned. The first font that the system has is used.
        _label.AddThemeFontOverride("font", new SystemFont { FontNames = ["Consolas", "Courier New", "monospace"] });
        _label.AddThemeFontSizeOverride("font_size", 14);

        var panel = new PanelContainer
        {
            // Pass mouse clicks through the panel to the game.
            MouseFilter = Control.MouseFilterEnum.Ignore,
            // Grow leftwards from the top-right corner, so the overlay stays in the corner as its width changes.
            GrowHorizontal = Control.GrowDirection.Begin,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.6f),
            ContentMarginLeft = 6,
            ContentMarginRight = 6,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
        });
        panel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        panel.AddChild(_label);
        AddChild(panel);
    }

    /// <summary>
    /// Runs while the tree is paused, such as in menus, phases and cutscenes, so the overlay keeps updating.
    /// </summary>
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>Shows or hides the overlay when its key is pressed.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_toggle.JustPressed)
        {
            Visible = !Visible;
        }
    }

    /// <summary>Rebuilds the lines from the current telemetry, if the overlay is visible.</summary>
    public override void _Process(double delta)
    {
        // Skip the work when hidden.
        if (!Visible)
        {
            return;
        }

        var fps = (float)Engine.GetFramesPerSecond();
        var frameMs = (float)Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000;
        var physicsMs = (float)Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000;
        // The render times are reported in seconds, and are shown in milliseconds. If more views are added, such as one
        // for the UI, add their render times to this one.
        var renderMs = Telemetry.Get(Metric.WorldRenderTime, Vector2.Zero) * 1000;
        var velocity = Telemetry.Get(Metric.Velocity, Vector2.Zero);
        var speed = velocity.Length();
        var angle = Mathf.RadToDeg(velocity.Angle());
        var ground = Telemetry.Get(Metric.GroundSpeed, 0f);
        var airRise = Telemetry.Get(Metric.AirRise, 0f);
        var airRun = Telemetry.Get(Metric.AirRun, 0f);
        var airLand = Telemetry.Get(Metric.AirLand, 0f);
        var airTime = Telemetry.Get(Metric.AirTime, 0f);
        var feet = Telemetry.Get(Metric.Feet, Vector2.Zero);
        // "true " is padded to the width of "false", so that the line doesn't shift.
        var onGround = Telemetry.Get(Metric.OnGround, false) ? "true " : "false";

        _items.Clear();

        // These four lines are built by hand, because each one shows several values.
        _items.Add(new Item("Frame times", $"{Signed(fps, "000")}  All {Signed(frameMs, "00.00")}  Phys {Signed(physicsMs, "00.00")}  CPU {Signed(renderMs.X, "00.00")}  GPU {Signed(renderMs.Y, "00.00")}"));
        _items.Add(new Item("Velocity", $"Vec {Signed(velocity.X, "00.00")} {Signed(velocity.Y, "00.00")}  Mag {Signed(speed, "00.00")}  Angle {Signed(angle, "000")}  Gnd {Signed(ground, "00.00")}"));
        _items.Add(new Item("Last air", $"Rise {Signed(airRise, "00.00")}  Run {Signed(airRun, "00.00")}  Land {Signed(airLand, "00.00")}  Time {Signed(airTime, "00.000")}"));
        _items.Add(new Item("Feet", $"Vec {Signed(feet.X, "0000.00")} {Signed(feet.Y, "0000.00")}  OnGround {onGround}"));

        foreach (var (label, metric) in Labels.Zip(Metrics))
        {
            _items.Add(new Item(label, Format(Telemetry.Get(metric))));
        }

        // Pad every label to the longest, so that the separators line up.
        var labelWidth = _items.Max(item => item.Label.Length);

        _label.Text = string.Join('\n', _items.Select(item => item.Render(labelWidth)));
    }

    /// <summary>Splits a PascalCase name into lower-case words, such as "CameraWanted" into "Camera wanted".</summary>
    private static string Words(string name)
    {
        var words = new StringBuilder();
        foreach (char c in name)
        {
            if (char.IsUpper(c) && words.Length > 0)
            {
                words.Append(' ');
            }
            // The first letter keeps its case, so that the label starts with a capital.
            words.Append(words.Length > 0 ? char.ToLowerInvariant(c) : c);
        }
        return words.ToString();
    }

    /// <summary>
    /// Formats a telemetry value for display. Receives the value, which may be null. A type the overlay doesn't know is
    /// shown with its type name.
    /// </summary>
    private static string Format(object? value) => value switch
    {
        float number => Signed(number),
        int number => Signed(number, "0000"),
        Vector2 vector => $"{Signed(vector.X)} {Signed(vector.Y)}",
        Vector2I vector => $"{Signed(vector.X, "0000")} {Signed(vector.Y, "0000")}",
        // " true" is padded to the width of "false".
        bool flag => flag ? " true" : "false",
        string text => text,
        null => "null",
        _ => $"<{value.GetType().Name}>",
    };

    /// <summary>
    /// Formats a number with a sign in front, padded to the <paramref name="digits"/> format, so that the columns line
    /// up. Zero is shown with a space in place of the sign.
    /// </summary>
    private static string Signed(float value, string digits = "0000.00") =>
        value.ToString($"+{digits};-{digits}; {digits}", CultureInfo.InvariantCulture);
}
