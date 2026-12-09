using BodyCheck.Core;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Shows the world at a chosen resolution, scaled up by the largest whole number that fits the window, and centred in
/// it with black bars around the image. A scene without a world, such as the title screen, can show its interface in
/// one, so that the interface has the same pixels as in play. Its pixels stay sharp, because they are drawn with nearest filtering.
/// It passes the window's input events to the world, with the mouse position scaled to match, including while the game
/// is paused, so that the pause menu can receive them. The container processes always, but the viewport in it pauses
/// with the game, so everything in the world that doesn't set its own process mode pauses too.
/// </summary>
public partial class WorldViewportContainer : SubViewportContainer
{
    private Vector2I? _resolution;

    public WorldViewportContainer()
    {
        // Without stretch, the container draws the world at its own size, so Scale enlarges it by whole numbers (see
        // Fit).
        Stretch = false;
        TextureFilter = TextureFilterEnum.Nearest;
        // A container passes input to its viewport only while it processes.
        ProcessMode = ProcessModeEnum.Always;
        AddChild(World);

        // Turns on render timing, which _Process reports as telemetry.
        var rid = World.GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(rid, true);
    }

    /// <summary>
    /// The viewport that contains the world's nodes. Add the world's nodes to it, not to this container. It is a
    /// viewport of its own, so that what is drawn outside it is at the window's full resolution and isn't recoloured by
    /// the colour pass.
    /// </summary>
    public SubViewport World { get; } = new()
    {
        HandleInputLocally = false,
        AudioListenerEnable3D = true,
        ProcessMode = ProcessModeEnum.Pausable,
    };

    /// <summary>The resolution to draw the world at, in pixels. Null draws it at the window's size.</summary>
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
        // Refits the world whenever the window is resized.
        GetWindow().SizeChanged += Fit;
        Fit();
    }

    /// <summary>
    /// Sizes the world, and scales and centres it in the window. Does nothing until the container is in the tree.
    /// </summary>
    private void Fit()
    {
        // The window is needed to fit the world, so this waits until the container is in the tree.
        if (!IsInsideTree())
        {
            return;
        }

        Vector2I window = GetWindow().Size;
        Vector2I size = _resolution ?? window;
        // A whole-number scale keeps pixels the same size. It is never below 1, even if the window is smaller.
        int scale = Mathf.Max(1, Mathf.Min(window.X / size.X, window.Y / size.Y));

        World.Size = size;
        Size = size;
        Scale = new Vector2(scale, scale);
        Position = (window - size * scale) / 2;
    }

    public override void _Process(double delta)
    {
        var rid = World.GetViewportRid();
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
