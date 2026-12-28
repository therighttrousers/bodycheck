using Godot;

namespace BodyCheck.Dialogue;

/// <summary>
/// One response to a line of dialogue, which is the root of <c>assets/dialogue/response.tscn</c>. Its exported
/// properties set how a response looks when it is selected, when the player has chosen it before, and when it isn't
/// allowed. The scene must enable BBCode and Fit Content.
/// </summary>
public partial class ResponseLabel : RichTextLabel
{
    /// <summary>What <see cref="SelectedFormat"/> and <see cref="UnselectedFormat"/> contain in place of the text.</summary>
    private const string TextPlaceholder = "{text}";

    /// <summary>
    /// The BBCode of the response that the player would choose now. <c>{text}</c> stands for the response's text.
    /// </summary>
    [Export]
    public string SelectedFormat { get; set; } = TextPlaceholder;

    /// <summary>
    /// The BBCode of every other response. <c>{text}</c> stands for the response's text. Make its text take the same
    /// space as in <see cref="SelectedFormat"/>, so that nothing moves when the player moves the selection.
    /// </summary>
    [Export]
    public string UnselectedFormat { get; set; } = TextPlaceholder;

    /// <summary>The colour that multiplies a response that the player has chosen before.</summary>
    [Export]
    public Color ChosenModulate { get; set; } = Colors.White;

    /// <summary>
    /// The colour that multiplies a response that isn't allowed, whether or not the player has chosen it before.
    /// </summary>
    [Export]
    public Color DisallowedModulate { get; set; } = Colors.White;

    /// <summary>
    /// Shows a response, given its text, whether it is selected, which means that the player would choose it now,
    /// whether the player has chosen it before, and whether the player is allowed to choose it.
    /// </summary>
    public void SetResponse(string text, bool selected, bool chosen, bool allowed)
    {
        Text = (selected ? SelectedFormat : UnselectedFormat).Replace(TextPlaceholder, text);
        Modulate = !allowed ? DisallowedModulate : chosen ? ChosenModulate : Colors.White;
    }
}
