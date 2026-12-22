using BodyCheck.Core;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Shows its <see cref="Viewport"/> at a chosen resolution, scaled up by the largest whole number that fits the window,
/// and centred in it with black bars around the image. The play scene shows the world in one, and the title screen its
/// menu, so that both have the same pixels. The pixels stay sharp, because they are drawn with nearest filtering.
/// It passes the window's input events to the viewport, with the mouse position scaled to match, including while the
/// game is paused, so that the pause menu can receive them. The container processes always, but the viewport in it
/// pauses with the game, so everything in it that doesn't set its own process mode pauses too. The container never takes
/// the focus, so a click that misses the viewport's controls leaves the focused one focused.
/// </summary>
public partial class LowResViewportContainer : SubViewportContainer
{
    private Vector2I? _resolution;

    public LowResViewportContainer()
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

    /// <summary>The resolution to draw the viewport at, in pixels. Null draws it at the window's size.</summary>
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
