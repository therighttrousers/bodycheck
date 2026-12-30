using System.Collections.Generic;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Warps the image of the world as if space were a transparent sheet that is pinched and let go, which sends waves
/// through it. Call <see cref="Pluck"/> to start waves. Waves that overlap add up. Add one to a world, so that its waves
/// end with the world. It warps only the 3D world, and nothing that is drawn over it, such as the interface.
/// </summary>
/// <remarks>
/// The waves move in game time, so they slow down with the game, and stop while the tree is paused. They stay at their
/// places in the world as the camera moves.
/// </remarks>
public partial class SpaceWarp : CanvasLayer
{
    /// <summary>
    /// The most plucks whose waves are shown at once. Another pluck replaces the oldest. The shader has the same limit.
    /// </summary>
    private const int MaxPlucks = 8;

    private readonly ShaderMaterial _material =
        new() { Shader = GD.Load<Shader>("res://bodycheck/look/space_warp.gdshader") };

    /// <summary>The plucks whose waves haven't ended, oldest first.</summary>
    private readonly List<ActivePluck> _plucks = [];

    // The shader's arrays, which are reused every frame.
    private readonly Vector4[] _ends = new Vector4[MaxPlucks];
    private readonly Vector4[] _waves = new Vector4[MaxPlucks];

    public SpaceWarp()
    {
        Layer = (int)CanvasRole.WorldPostProcess;
        // The camera can move while the game is paused, such as to the map, and the waves must stay at their places.
        ProcessMode = ProcessModeEnum.Always;
        // The camera moves at the priority 300, and the waves are placed by where it is on this frame.
        ProcessPriority = 400;
        // The pass copies the screen, so it is drawn only while there are waves.
        Visible = false;

        var rect = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(rect);
    }

    /// <summary>
    /// Pinches space along the line from <paramref name="start"/> to <paramref name="end"/>, which are places in the
    /// world, and lets go. Pass the same place twice to pluck at a point.
    /// </summary>
    public void Pluck(SpacePluck pluck, Vector3 start, Vector3 end)
    {
        if (_plucks.Count == MaxPlucks)
        {
            _plucks.RemoveAt(0);
        }
        _plucks.Add(new ActivePluck(pluck, start, end));
    }

    public override void _Process(double delta)
    {
        if (!GetTree().Paused)
        {
            foreach (ActivePluck active in _plucks)
            {
                active.Time += (float)delta;
            }
            _plucks.RemoveAll(active => active.Time >= active.Pluck.Duration);
        }

        Camera3D? camera = GetViewport().GetCamera3D();
        Visible = _plucks.Count > 0 && camera is not null;
        if (!Visible)
        {
            return;
        }

        for (int i = 0; i < _plucks.Count; i++)
        {
            (SpacePluck pluck, Vector3 start, Vector3 end) = _plucks[i];
            Vector2 from = camera!.UnprojectPosition(start);
            Vector2 to = camera.UnprojectPosition(end);
            float pixelsPerTile = from.DistanceTo(camera.UnprojectPosition(start + Vector3.Right));
            Vector2 center = 0.5f * (from + to);
            from = center + pluck.Stretch * (from - center);
            to = center + pluck.Stretch * (to - center);
            float time = _plucks[i].Time;
            float strength = 1 - time / pluck.Duration;
            _ends[i] = new Vector4(from.X, from.Y, to.X, to.Y);
            _waves[i] = new Vector4(
                pixelsPerTile * pluck.Speed * time,
                pixelsPerTile * pluck.Width,
                pixelsPerTile * pluck.Shift * strength,
                pluck.Highlight * strength);
        }
        _material.SetShaderParameter("pluck_count", _plucks.Count);
        _material.SetShaderParameter("plucks", _ends);
        _material.SetShaderParameter("waves", _waves);
    }

    /// <summary>A pluck whose waves haven't ended.</summary>
    private sealed record ActivePluck(SpacePluck Pluck, Vector3 Start, Vector3 End)
    {
        /// <summary>How long ago the pluck was, in seconds of game time.</summary>
        public float Time { get; set; }
    }
}
