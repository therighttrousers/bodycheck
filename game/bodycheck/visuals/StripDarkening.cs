using System;

using BodyCheck.Core;
using BodyCheck.Core.Simulation;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// Shows which strip the player is in, by darkening the tiles of the other one. The back wall is darkened with the
/// background strip. Entities aren't darkened. Add this node to the world that it receives.
/// </summary>
/// <param name="world">The world whose player is shown.</param>
/// <param name="assets">The library that made the visuals of the world's rooms.</param>
/// <param name="mapAmount">
/// Returns how far the view has changed from play to the map, from 0 to 1. The front tiles aren't darkened in the map.
/// </param>
public partial class StripDarkening(WorldNode world, AssetLibrary assets, Func<float> mapAmount) : Node
{
    /// <summary>How much the front tiles are darkened while the player is in the background.</summary>
    private const float FrontDarkening = 0.6f;

    /// <summary>How much the back tiles are darkened while the player is in the foreground.</summary>
    private const float BackDarkening = 0.6f;

    /// <summary>How much the back wall is darkened while the player is in the foreground.</summary>
    private const float WallDarkening = 0.8f;

    /// <summary>How much the back wall is darkened while the player is in the background.</summary>
    private const float WallDarkeningInBackground = 0.4f;

    /// <summary>Makes the node process while the game is paused, since the map can open then.</summary>
    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _Process(double delta)
    {
        bool inBackground = world.Player.Strip == Strip.Background;
        assets.FrontTileMaterials.Darkening = inBackground ? FrontDarkening * (1 - mapAmount()) : 0;
        assets.BackTileMaterials.Darkening = inBackground ? 0 : BackDarkening;
        assets.BackWallMaterials.Darkening = inBackground ? WallDarkeningInBackground : WallDarkening;
    }
}
