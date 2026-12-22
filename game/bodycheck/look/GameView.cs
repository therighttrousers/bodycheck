using BodyCheck.Core;

namespace BodyCheck.Look;

/// <summary>
/// The view that a top-level scene shows itself in: a <see cref="LowResViewportContainer"/> at the game's resolution,
/// with the colour pass and the monitor's signal. Add one to each top-level scene, and what the scene shows to its
/// <see cref="LowResViewportContainer.Viewport"/>, so that every scene has the same pixels, colours and faults. The
/// colour pass recolours what is on the canvas layers below it, such as the world, and not the interface.
/// </summary>
public partial class GameView : LowResViewportContainer
{
    public GameView()
    {
        Resolution = Constants.Resolution;
        Viewport.AddChild(ColorPass);
        MonitorSignal = new MonitorSignal(this);
        AddChild(MonitorSignal);
    }

    /// <summary>The colour pass over what is in the viewport.</summary>
    public ColorPass ColorPass { get; } = new();

    /// <summary>The signal that the viewport is drawn through, on which to play faults.</summary>
    public MonitorSignal MonitorSignal { get; }
}
