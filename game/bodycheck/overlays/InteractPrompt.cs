using BodyCheck.Core;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.Input;

using Godot;

namespace BodyCheck.Overlays;

/// <summary>
/// The interact prompt, which shows that the player can interact: the button to press and the trigger's prompt, such
/// as "Talk". It sits above the top of the <see cref="WorldNode.InteractTrigger"/> and follows that trigger as it
/// moves. It is drawn in the game's viewport, above the colour pass, so the dither doesn't change its colours. The scene
/// that adds it sets its visibility, so it shows only while playing.
/// </summary>
/// <remarks>
/// Its look is the scene <c>assets/prompts/interact_prompt.tscn</c>, whose root is an
/// <see cref="ActionPrompt"/>. The overlay replaces the text of its label. The rest of the scene's layout is free to
/// change.
/// </remarks>
public partial class InteractPrompt : CanvasLayer
{
    /// <summary>The path to the prompt's scene.</summary>
    private const string ScenePath = "res://assets/prompts/interact_prompt.tscn";

    /// <summary>The translation context of a trigger's prompt.</summary>
    private const string PromptContext = "interact prompt";

    /// <summary>
    /// The space, in pixels of the game's 320x240 viewport, between the bottom of the prompt and the top of the
    /// trigger.
    /// </summary>
    private const float Gap = 1;

    private readonly ActionPrompt _prompt = GD.Load<PackedScene>(ScenePath).Instantiate<ActionPrompt>();

    /// <param name="input">
    /// The game's input, whose <c>interact</c> action the prompt shows. It must last as long as the prompt.
    /// </param>
    public InteractPrompt(GameInput input)
    {
        Layer = (int)CanvasRole.Interface;
        // Nearest-neighbour filtering keeps the pixel art sharp when the view is scaled.
        _prompt.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        AddChild(_prompt);
        _prompt.ShowInputOf(input.Play.Action("interact"), input.Icons);
    }

    /// <summary>
    /// The world whose interact trigger the prompt points at. The prompt shows nothing while this is null or the world
    /// has no live interact trigger.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>
    /// Places the prompt centred on the trigger's top, with its bottom edge just above the trigger, every frame,
    /// because the camera and the trigger can change on any tick. Hides it if there is no camera or no live interact
    /// trigger.
    /// </summary>
    public override void _Process(double delta)
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera is null || World?.InteractTrigger is not ControlConfig.Trigger trigger
            || World.InteractTriggerTop is not Vector3 top)
        {
            _prompt.Visible = false;
            return;
        }

        // TRANSLATORS: A verb shown beside a button above something that the player can use, such as "Talk" above a
        // door. It names what pressing the button does, so keep it short.
        string text = Translatable.Translate(trigger.Prompt, PromptContext);
        if (_prompt.TextLabel.Text != text)
        {
            _prompt.TextLabel.Text = text;
            // A control grows to fit its contents but doesn't shrink, so a shorter prompt needs its size reset.
            _prompt.ResetSize();
        }

        Vector2 bottomCentre = camera.UnprojectPosition(top) - new Vector2(0, Gap);
        Vector2 size = _prompt.Size;
        // Round to whole pixels, so the pixel art doesn't shimmer as the camera moves.
        _prompt.Position = (bottomCentre - new Vector2(size.X / 2, size.Y)).Round();
        _prompt.Visible = true;
    }
}
