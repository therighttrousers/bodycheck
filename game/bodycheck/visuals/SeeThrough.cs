using System;

using BodyCheck.Core;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// Shows the player while front tiles cover it, by cutting them away around the player. Add this node to the world that
/// it receives. Only one can be in the tree at a time, except while one world replaces another, because it sets global
/// shader uniforms.
/// </summary>
/// <param name="world">The world whose player is shown.</param>
/// <param name="materials">The materials of the world's front tiles.</param>
/// <param name="mapAmount">
/// Returns how far the view is into the map, from 0 to 1. The tiles aren't cut away in the map.
/// </param>
public partial class SeeThrough(WorldNode world, SeeThroughMaterials materials, Func<float> mapAmount) : Node
{
    /// <summary>The radius, in tiles, of the area that is cut away. It shows a little of what is around the player.</summary>
    private const float Radius = 5f;

    /// <summary>How long, in seconds, the area takes to open or close.</summary>
    private const float OpenTime = 0.12f;

    /// <summary>
    /// How much of each edge of the player's box, in tiles, can show past the front tiles while they still count as
    /// covering it. It keeps the area from closing when the feet are a hair below the floor, or the camera moves a
    /// little.
    /// </summary>
    private const float Margin = 0.1f;

    /// <summary>
    /// The layers that cast shadows from the player's light while the player is in the background strip.
    /// </summary>
    private const uint BackgroundShadowMask = ~(uint)RenderLayer.FrontTiles;

    private static readonly StringName CenterUniform = "see_through_center", RadiusUniform = "see_through_radius";

    /// <summary>How far open the area is, from 0 to 1.</summary>
    private float _open;

    /// <summary>Keeps the node processing while the game is paused, so that the map shows whole tiles.</summary>
    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    /// <summary>Closes the area, since the uniforms and the materials outlive this node.</summary>
    public override void _ExitTree()
    {
        RenderingServer.GlobalShaderParameterSet(RadiusUniform, 0f);
        materials.CanCutAway = false;
    }

    public override void _Process(double delta)
    {
        Vector3 center = world.Player.GetGlobalTransformInterpolated().Origin;
        bool inBackground = world.Player.Strip == Strip.Background;

        // The front tiles are between the light and the player then, so their shadows would hide the player.
        world.PlayerLight.ShadowCasterMask = inBackground ? BackgroundShadowMask : uint.MaxValue;

        bool opens = inBackground && mapAmount() == 0 && IsCovered(center);
        _open = Mathf.MoveToward(_open, opens ? 1 : 0, (float)delta / OpenTime);
        materials.CanCutAway = _open > 0;
        RenderingServer.GlobalShaderParameterSet(CenterUniform, center);
        RenderingServer.GlobalShaderParameterSet(RadiusUniform, _open * Radius);
    }

    /// <summary>
    /// Returns whether foreground tiles cover the whole box of a player centred on <paramref name="center"/>, as the
    /// camera sees it.
    /// </summary>
    private bool IsCovered(Vector3 center)
    {
        if (GetViewport().GetCamera3D() is not Camera3D camera)
        {
            return false;
        }
        // Where the lines of sight to the box cross the middle of the foreground's tiles.
        Vector3 eye = camera.GlobalPosition;
        float toward = (Constants.ForegroundZ - center.Z) / (eye.Z - center.Z);
        Vector2 middle = center.Lerp(eye, toward).ToVector2();
        Vector2 reach = world.Player.HalfSize * (1 - toward) - new Vector2(Margin, Margin);

        Vector2I first = (Vector2I)(middle - reach).Floor();
        Vector2I last = (Vector2I)(middle + reach).Floor();
        for (int y = first.Y; y <= last.Y; y++)
        {
            for (int x = first.X; x <= last.X; x++)
            {
                if (world.World.GetTileIndex(Strip.Foreground, x, y) == TileIndex.Empty)
                {
                    return false;
                }
            }
        }
        return true;
    }
}
