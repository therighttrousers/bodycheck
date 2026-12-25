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
/// Returns how far the view is into the map, from 0 to 1. The front tiles aren't darkened in the map.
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

    /// <summary>
    /// How long, in seconds, the darkening takes to change over when the player crosses. At 0, it changes at once.
    /// </summary>
    private const float ChangeTime = 0;

    /// <summary>How far the darkening has changed over, from 0 for a player in the foreground to 1.</summary>
    private float _inBackground;

    public override void _Ready()
    {
        // The map can open while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        _inBackground = Target;
        Apply();
    }

    public override void _Process(double delta)
    {
        // Dividing by 0 would give NaN in a frame that takes no time.
        _inBackground = ChangeTime > 0 ? Mathf.MoveToward(_inBackground, Target, (float)delta / ChangeTime) : Target;
        Apply();
    }

    private float Target => world.Player.Strip == Strip.Background ? 1 : 0;

    private void Apply()
    {
        assets.FrontTileMaterials.Darkening = FrontDarkening * _inBackground * (1 - mapAmount());
        assets.BackTileMaterials.Darkening = BackDarkening * (1 - _inBackground);
        assets.BackWallMaterials.Darkening = Mathf.Lerp(WallDarkening, WallDarkeningInBackground, _inBackground);
    }
}
