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
/// Its look is the scene <c>assets/prompts/interact_prompt.tscn</c>, whose root is a <see cref="Control"/> that
/// contains a <see cref="TextureRect"/> with the unique name <c>Icon</c> and a label with the unique name <c>Text</c>.
/// The prompt replaces the texture and the text that the scene gives them. The rest of the scene's layout is free to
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

    private readonly Control _prompt = GD.Load<PackedScene>(ScenePath).Instantiate<Control>();
    private readonly GameInput _input;
    private readonly TextureRect _icon;
    private readonly Label _text;

    /// <param name="input">
    /// The game's input, whose <c>interact</c> action the prompt shows. It must last as long as the prompt.
    /// </param>
    public InteractPrompt(GameInput input)
    {
        _input = input;
        Layer = (int)CanvasRole.Interface;
        // Nearest-neighbour filtering keeps the pixel art sharp when the view is scaled.
        _prompt.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        AddChild(_prompt);
        _icon = _prompt.GetNode<TextureRect>("%Icon");
        _text = _prompt.GetNode<Label>("%Text");
        // The prompt is translated in its own context, which a label's own translation doesn't use.
        _text.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        ShowIcon();
        _input.Icons.Changed += ShowIcon;
    }

    /// <summary>
    /// The world whose interact trigger the prompt points at. The prompt shows nothing while this is null or the world
    /// has no live interact trigger.
    /// </summary>
    public WorldNode? World { get; set; }

    /// <summary>Shows the icon of the input that interacts, on the device that the player used last.</summary>
    private void ShowIcon()
    {
        _icon.Texture = _input.Icons.Of(_input.Play.Action("interact"));
        // A control grows to fit its contents but doesn't shrink, so a narrower icon needs the size reset.
        _prompt.ResetSize();
    }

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
        if (_text.Text != text)
        {
            _text.Text = text;
            // As for the icon, a shorter prompt needs the size reset.
            _prompt.ResetSize();
        }

        Vector2 bottomCentre = camera.UnprojectPosition(top) - new Vector2(0, Gap);
        Vector2 size = _prompt.Size;
        // Round to whole pixels, so the pixel art doesn't shimmer as the camera moves.
        _prompt.Position = (bottomCentre - new Vector2(size.X / 2, size.Y)).Round();
        _prompt.Visible = true;
    }
}
