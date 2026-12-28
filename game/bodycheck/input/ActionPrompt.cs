using Godot;

namespace BodyCheck.Input;

/// <summary>
/// A prompt that shows the player which input to use for an action: the input's icon beside a short word, such as
/// "Talk". Use it wherever the interface names an input. Attach it to the root of a scene, and call
/// <see cref="ShowInputOf"/>. Set the word with <see cref="TextLabel"/>.
/// </summary>
/// <remarks>
/// The scene must contain a <see cref="TextureRect"/> with the unique name <c>Icon</c>, whose sample texture the prompt
/// replaces, and a <see cref="Label"/> with the unique name <c>Text</c>. The rest of the scene is free to change.
/// </remarks>
public partial class ActionPrompt : HBoxContainer
{
    /// <summary>
    /// The label beside the icon. Set its text to a word that is already translated, since the label doesn't translate it.
    /// It is null until the prompt is ready.
    /// </summary>
    public Label TextLabel { get; private set; } = null!;

    public override void _Ready()
    {
        TextLabel = GetNode<Label>("%Text");
        // Each prompt's words have a translation context of their own, which a label's own translation doesn't use.
        TextLabel.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
    }

    /// <summary>
    /// Shows the icon of the input that is bound to <paramref name="action"/>, on the device that the player used last,
    /// from now on. Call this once. <paramref name="icons"/> must last as long as the prompt.
    /// </summary>
    public void ShowInputOf(InputAction action, ActionIcons icons)
    {
        var icon = GetNode<TextureRect>("%Icon");
        void Update()
        {
            icon.Texture = icons.Of(action);
            // A control grows to fit its contents but doesn't shrink, so a narrower icon needs the size reset. A
            // container sets the size of a prompt that it contains.
            if (GetParent() is not Container)
            {
                ResetSize();
            }
        }
        Update();
        icons.Changed += Update;
    }
}
