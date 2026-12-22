using Godot;

namespace BodyCheck.Dialogue;

/// <summary>
/// One response to a line of dialogue, which is the root of <c>assets/dialogue/response.tscn</c>. Its exported
/// properties set how a response looks when it is chosen, and when it isn't allowed. The scene must enable BBCode and
/// Fit Content.
/// </summary>
public partial class ResponseLabel : RichTextLabel
{
    /// <summary>What <see cref="ChosenFormat"/> and <see cref="UnchosenFormat"/> contain in place of the text.</summary>
    private const string TextPlaceholder = "{text}";

    /// <summary>
    /// The BBCode of the response that the player would choose now. <c>{text}</c> stands for the response's text.
    /// </summary>
    [Export]
    public string ChosenFormat { get; set; } = TextPlaceholder;

    /// <summary>
    /// The BBCode of every other response. <c>{text}</c> stands for the response's text. Make it as wide as
    /// <see cref="ChosenFormat"/>, such as with a transparent marker, so that the text doesn't move when it is chosen.
    /// </summary>
    [Export]
    public string UnchosenFormat { get; set; } = TextPlaceholder;

    /// <summary>The colour that multiplies a response that isn't allowed.</summary>
    [Export]
    public Color DisallowedModulate { get; set; } = Colors.White;

    /// <summary>
    /// Shows a response, given its text, whether it is the one that the player would choose now, and whether the
    /// player is allowed to choose it. Call it once for each instance.
    /// </summary>
    public void SetResponse(string text, bool chosen, bool allowed)
    {
        Text = (chosen ? ChosenFormat : UnchosenFormat).Replace(TextPlaceholder, text);
        if (!allowed)
        {
            Modulate = DisallowedModulate;
        }
    }
}
