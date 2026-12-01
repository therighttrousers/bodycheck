using DialogueManagerRuntime;

using Godot;

namespace BodyCheck.Dialogue;

/// <summary>
/// A dialogue label that garbles each line it shows, before and after typing. Set <see cref="GarbleFraction"/> for each
/// line, and the label reshuffles the garbled letters at each step, every <c>ShiftSeconds</c>. It extends Dialogue
/// Manager's <c>DialogueLabel</c>, which types a line out, pausing at punctuation, and runs inline tags and mutations
/// as it reaches them.
/// </summary>
public partial class GarbledDialogueLabel : DialogueLabel
{
    /// <summary>
    /// Sets up the label for dialogue. The base label takes these settings from its scene, not its class, so without
    /// them it is a plain <c>RichTextLabel</c>. Without <c>FitContent</c>, it asks for no height in a container and
    /// shows nothing. This turns on BBCode, fits the height to the text, and wraps at words. It neither scrolls nor
    /// takes shortcut keys. It shows text by visible characters, counted after shaping, which is how inline mutations
    /// are placed.
    /// </summary>
    public GarbledDialogueLabel()
    {
        BbcodeEnabled = true;
        FitContent = true;
        ScrollActive = false;
        ShortcutKeysEnabled = false;
        VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    /// <summary>
    /// How long, in seconds, the garbled letters stay the same before they shift. Should be positive.
    /// </summary>
    private const double ShiftSeconds = 0.5;

    /// <summary>The seconds since the current line was set. The garble step comes from it.</summary>
    private double _shownSeconds;
    /// <summary>The current garble step. <see cref="Garble.Apply"/> uses it to choose the garbled letters.</summary>
    private int _step;

    /// <summary>
    /// The fraction of the current line's letters to garble, from 0 to 1. Set this before setting
    /// <see cref="DialogueLabel.DialogueLine"/>, since the text is garbled when the line is set.
    /// </summary>
    public float GarbleFraction { get; set; }

    /// <summary>
    /// Calls the base <c>_Process</c>, which types the line out. Then it advances the garble step as time passes, and
    /// reshuffles the garbled letters when the step changes.
    /// </summary>
    public override void _Process(double delta)
    {
        base._Process(delta);
        // A line with no garble is never reshuffled, so its text stays as it is.
        if (GarbleFraction == 0 || DialogueLine is null)
        {
            return;
        }
        _shownSeconds += delta;
        int step = (int)(_shownSeconds / ShiftSeconds);
        if (step != _step)
        {
            _step = step;
            // Setting the text resets the visible count. Restoring it is enough, because the garble replaces letters
            // one for one, so the indices for pauses and inline mutations still hold.
            int visible = VisibleCharacters;
            SetGarbledText();
            VisibleCharacters = visible;
        }
    }

    /// <summary>Restarts the garble steps for a new line, and garbles its text from the first step.</summary>
    protected override void UpdateText()
    {
        _shownSeconds = 0;
        _step = 0;
        SetGarbledText();
    }

    /// <summary>
    /// Sets the text to the current line, garbled at the current step. Shows nothing when the line is gone.
    /// </summary>
    private void SetGarbledText()
    {
        DialogueLine? line = DialogueLine;
        // Dialogue Manager can free a line while this label still refers to it, so the line is checked before use.
        if (line is null || !IsInstanceValid(line))
        {
            Text = "";
            return;
        }
        // The seed is the line's static id, its translation key, or Dialogue Manager's id when it has none. A
        // translation keeps the seed, though its text differs.
        string seed = line.StaticId != "" ? line.StaticId : line.Id;
        Text = Garble.Apply(line.Text, GarbleFraction, seed, _step);
    }
}
