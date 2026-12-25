using BodyCheck.Core;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Entities;

/// <summary>
/// A flash that covers the player's jump from one strip to the other. Put it in the player's visual, and give it a mesh
/// that is centred on its origin and as large as the player's box in both strips. On the cue
/// <see cref="EntityCue.Crossed"/>, the mesh appears where the player is, across both strips, and narrows to nothing.
/// It stays there while the player moves on.
/// </summary>
[GlobalClass]
public partial class CrossFlash : MeshInstance3D, ICuePresenter
{
    /// <summary>How long the flash lasts, in seconds of game time.</summary>
    [Export] public float Duration { get; set; } = 0.15f;

    private float _timeLeft;

    public override void _Ready()
    {
        TopLevel = true;
        // The transform is set when the flash starts and on each frame, not in physics steps.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        Visible = false;
    }

    /// <summary>Starts the flash if <paramref name="cue"/> is <see cref="EntityCue.Crossed"/>.</summary>
    public void Present(EntityCue cue)
    {
        if (cue != EntityCue.Crossed)
        {
            return;
        }
        // The visual's origin is at the player's feet.
        Vector3 feet = GetParent<Node3D>().GlobalPosition;
        GlobalPosition = new Vector3(feet.X, feet.Y + BodyTuning.Player.HalfSize.Y, Constants.StripBoundaryZ);
        _timeLeft = Duration;
        Scale = Vector3.One;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        _timeLeft -= (float)delta;
        Visible = _timeLeft > 0;
        if (Visible)
        {
            Scale = new Vector3(_timeLeft / Duration, 1, 1);
        }
    }
}
