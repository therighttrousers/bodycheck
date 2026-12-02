using BodyCheck.Core;
using BodyCheck.Core.Simulation;

using Godot;

namespace BodyCheck.Overlays;

/// <summary>
/// The interact prompt, a speech bubble that shows the player can interact. It sits above the top of the
/// <see cref="WorldNode.InteractTrigger"/> and follows that trigger as it moves. It is drawn in the game's viewport,
/// over the world and under the colour pass and the menu. The scene that adds it sets its visibility, so it shows only
/// while playing.
/// </summary>
public partial class InteractPrompt : Node2D
{
    /// <summary>The path to the prompt's image.</summary>
    private const string TexturePath = "res://assets/prompts/interact.png";

    /// <summary>
    /// The space, in pixels of the game's 320x240 viewport, between the bottom of the prompt and the top of the
    /// trigger.
    /// </summary>
    private const float Gap = 2;

    /// <summary>The prompt's image. It loads when the prompt is created, so the file must exist then.</summary>
    private readonly Texture2D _texture = GD.Load<Texture2D>(TexturePath);

    /// <summary>
    /// The world whose interact trigger the prompt points at. The prompt draws nothing while this is null or the world
    /// has no live interact trigger.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>Uses nearest-neighbour filtering, so the pixel art stays sharp when the view is scaled.</summary>
    public override void _Ready() => TextureFilter = TextureFilterEnum.Nearest;

    /// <summary>Redraws the prompt every frame, because the camera and the trigger can change on any tick.</summary>
    public override void _Process(double delta) => QueueRedraw();

    /// <summary>
    /// Draws the prompt's image centred on the trigger's top, with its bottom edge just above the trigger. Draws
    /// nothing if there is no camera or no live interact trigger.
    /// </summary>
    public override void _Draw()
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera is null || World?.InteractTriggerTop is not Vector2 top)
        {
            return;
        }

        Vector2 bottomCentre = camera.UnprojectPosition(top.ToVector3()) - new Vector2(0, Gap);
        Vector2 size = _texture.GetSize();
        // Round to whole pixels, so the nearest-neighbour texture does not shimmer as the camera moves.
        DrawTexture(_texture, (bottomCentre - new Vector2(size.X / 2, size.Y)).Round());
    }
}
