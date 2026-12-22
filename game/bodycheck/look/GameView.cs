using BodyCheck.Core;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// The view that a top-level scene shows itself in. Add one to each top-level scene, and add what the scene shows to
/// its <see cref="Viewport"/>, so that every scene has the same pixels, colours and faults. It draws the viewport at the
/// game's resolution, scaled up by the largest whole number that fits the window, and centred in it with black bars
/// around the image.
/// </summary>
/// <remarks>
/// <para>
/// The colour pass recolours what is on the canvas layers below it, such as the world, and not the interface. The
/// monitor's signal affects everything in the viewport.
/// </para>
/// <para>
/// The view passes the window's input events to the viewport, with the mouse position scaled to match, including while
/// the game is paused, so that the pause menu can receive them. The view processes always, but the viewport in it
/// pauses with the game, so everything in it that doesn't set its own process mode pauses too. The view never takes
/// the focus, so a click that misses the viewport's controls leaves the focused one focused.
/// </para>
/// </remarks>
public partial class GameView : SubViewportContainer
{
    private Vector2I? _resolution = Constants.Resolution;

    public GameView()
    {
        // Without stretch, the container draws the viewport at its own size, so Scale enlarges it by whole numbers (see
        // Fit).
        Stretch = false;
        TextureFilter = TextureFilterEnum.Nearest;
        // A container passes input to its viewport only while it processes.
        ProcessMode = ProcessModeEnum.Always;
        // By default, a container takes the focus when it is clicked. The focused control in the viewport would then lose
        // it, and the keyboard and gamepad couldn't get it back.
        FocusMode = FocusModeEnum.None;
        AddChild(Viewport);
        Viewport.AddChild(ColorPass);
        MonitorSignal = new MonitorSignal(this);
        AddChild(MonitorSignal);

        // Turns on render timing, which _Process reports as telemetry.
        var rid = Viewport.GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(rid, true);
    }

    /// <summary>
    /// The viewport that contains what is shown, such as the world's nodes. Add them to it, not to this container. It is
    /// a viewport of its own, so that what is drawn outside it is at the window's full resolution and isn't recoloured by
    /// the colour pass. It draws the windows that its nodes open, such as the lists of drop-downs, at its own resolution.
    /// </summary>
    public SubViewport Viewport { get; } = new()
    {
        HandleInputLocally = false,
        // Otherwise the game's window draws them, at its own resolution.
        GuiEmbedSubwindows = true,
        AudioListenerEnable3D = true,
        ProcessMode = ProcessModeEnum.Pausable,
    };

    /// <summary>The colour pass over what is in the viewport.</summary>
    public ColorPass ColorPass { get; } = new();

    /// <summary>The signal that the viewport is drawn through, on which to play faults.</summary>
    public MonitorSignal MonitorSignal { get; }

    /// <summary>
    /// The resolution to draw the viewport at, in pixels, which starts as <see cref="Constants.Resolution"/>. Null draws
    /// it at the window's size.
    /// </summary>
    public Vector2I? Resolution
    {
        get => _resolution;
        set
        {
            _resolution = value;
            Fit();
        }
    }

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Colors.Black); // The bars around the view.
        // Refits the viewport whenever the window is resized.
        GetWindow().SizeChanged += Fit;
        Fit();
    }

    /// <summary>
    /// Sizes the viewport, and scales and centres it in the window. Does nothing until the container is in the tree.
    /// </summary>
    private void Fit()
    {
        // The window is needed to fit the viewport, so this waits until the container is in the tree.
        if (!IsInsideTree())
        {
            return;
        }

        Vector2I window = GetWindow().Size;
        Vector2I size = _resolution ?? window;
        // A whole-number scale keeps pixels the same size. It is never below 1, even if the window is smaller.
        int scale = Mathf.Max(1, Mathf.Min(window.X / size.X, window.Y / size.Y));

        Viewport.Size = size;
        Size = size;
        Scale = new Vector2(scale, scale);
        Position = (window - size * scale) / 2;
    }

    public override void _Process(double delta)
    {
        var rid = Viewport.GetViewportRid();
        // Godot measures render times in milliseconds, so they are divided by 1000 to give seconds.
        Telemetry.Report(
            Metric.WorldRenderTime,
            new Vector2(
                (float)RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid),
                (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid)
            ) / 1000
        );
    }
}
