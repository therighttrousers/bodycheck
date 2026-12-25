using System;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;

using Godot;

namespace BodyCheck.Overlays;

/// <summary>
/// Draws the aim of a phase being aimed, as a placeholder: an outline around the target, and arrows for the velocity
/// each body would have if the phase were released now in the direction held. The marker draws nothing unless the
/// player is aiming, and it draws while the game is paused for the aim. It is drawn in the game's viewport, over the
/// world and under the colour pass and the menu.
/// </summary>
public partial class PhaseAimMarker : Node2D
{
    /// <summary>The colour of the arrow for the player's velocity after the throw.</summary>
    private static readonly Color PlayerColor = new(1, 0.85f, 0.2f);
    /// <summary>The width of the player's arrow, in pixels of the game's 320x240 viewport.</summary>
    private const float PlayerLineWidth = 1;
    /// <summary>The length of each side of the player's arrowhead, in pixels of the game's 320x240 viewport.</summary>
    private const float PlayerHeadLength = 8;

    /// <summary>
    /// The colour of the arrow for the target's velocity after the throw, and of the outline around the target.
    /// </summary>
    private static readonly Color TargetColor = new(0.9f, 0.6f, 0.15f);
    /// <summary>The width of the target's arrow and outline, in pixels of the game's 320x240 viewport.</summary>
    private const float TargetLineWidth = 1;
    /// <summary>The length of each side of the target's arrowhead, in pixels of the game's 320x240 viewport.</summary>
    private const float TargetHeadLength = 5;

    /// <summary>
    /// The world whose player is aiming. The marker draws nothing while this is null or the player is not aiming.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>Keeps the marker processing while the game is paused, so it keeps redrawing then.</summary>
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>
    /// Redraws the marker every frame, because the camera, the direction and the velocities can change.
    /// </summary>
    public override void _Process(double delta) => QueueRedraw();

    /// <summary>
    /// Draws the target's outline, and the velocity arrows while a direction is held. Draws nothing unless there is a
    /// camera and the player is aiming.
    /// </summary>
    public override void _Draw()
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera is null || World?.PlayerController.Phase is not PhaseAction.PhaseAim phase)
        {
            return;
        }

        Entity target = phase.Target;
        // The outline is drawn at the player's Z too, because a target that spans both strips, such as a platform, has
        // a different Z.
        float z = phase.Player.Position.Z;
        Vector2 ToScreen(Vector2 point) => camera.UnprojectPosition(point.ToVector3(z));

        Vector2 targetCenter = target.Position.ToVector2();
        // Pad the box by 0.15, so the outline sits just outside the body's edges.
        Vector2 corner = target.HalfSize + new Vector2(0.15f, 0.15f);
        // The last point repeats the first, to close the box.
        Vector2[] box = [
            ToScreen(targetCenter + corner * new Vector2(-1, -1)), ToScreen(targetCenter + corner * new Vector2(1, -1)),
            ToScreen(targetCenter + corner * new Vector2(1, 1)), ToScreen(targetCenter + corner * new Vector2(-1, 1)),
            ToScreen(targetCenter + corner * new Vector2(-1, -1)),
        ];
        DrawPolyline(box, TargetColor, TargetLineWidth);

        // Without a direction there is no throw to preview, so only the outline is drawn.
        if (phase.Direction == Vector3.Zero)
        {
            return;
        }

        // The phase places the two bodies on a line through their centre of mass, which stays put. The arrows
        // start there.
        Vector2 center = phase.CenterOfMass().ToVector2();
        var (playerImpulse, targetImpulse) = phase.Impulses();
        // Each body's velocity right after the throw: its momentum after the throw, divided by its mass.
        Vector3 playerVelocity = (phase.Player.Mass * phase.Player.LinearVelocity + playerImpulse) / phase.Player.Mass;
        Vector3 targetVelocity = (phase.Target.Mass * phase.Target.LinearVelocity + targetImpulse) / phase.Target.Mass;
        // The divisor is for display: an arrow is an eighth of a tile long per tile per second of velocity.
        Vector2 playerDir = playerVelocity.ToVector2() / 8;
        Vector2 targetDir = targetVelocity.ToVector2() / 8;
        DrawArrow(ToScreen(center), ToScreen(center + playerDir), PlayerColor, PlayerLineWidth, PlayerHeadLength);
        DrawArrow(ToScreen(center), ToScreen(center + targetDir), TargetColor, TargetLineWidth, TargetHeadLength);
    }

    /// <summary>
    /// Draws an arrow from <paramref name="p1"/> to <paramref name="p2"/>, with its head at <paramref name="p2"/>.
    /// Receives the colour, the line width and the length of each side of the head, in pixels.
    /// </summary>
    private void DrawArrow(Vector2 p1, Vector2 p2, Color color, float lineWidth, float headLength)
    {
        Vector2 dir = (p2 - p1).Normalized();
        DrawLine(p1, p2, color, lineWidth);
        DrawLine(p2, p2 - headLength * dir.Rotated(0.5f), color, lineWidth);
        DrawLine(p2, p2 - headLength * dir.Rotated(-0.5f), color, lineWidth);
    }
}
