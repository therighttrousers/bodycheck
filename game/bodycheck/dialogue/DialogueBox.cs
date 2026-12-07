using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Input;
using BodyCheck.State;

using DialogueManagerRuntime;

using Godot;

namespace BodyCheck.Dialogue;

/// <summary>
/// Shows dialogue on screen as the game's <see cref="IDialoguePresenter"/>. Should be visible only during a cutscene.
/// Takes input only while a dialogue is presented. It runs one dialogue at a time. A request queues behind every
/// dialogue that is presented or waiting, and they start in the order of the calls. Each dialogue runs as an async
/// method on the tick of the world it is presented in. When that tick stops, the dialogue ends and the next one can
/// start at once.
/// </summary>
public partial class DialogueBox : CanvasLayer, IDialoguePresenter
{
    private const string DialogueDirectory = "res://assets/dialogue";
    private const string DialogueExtension = ".dialogue";
    /// <summary>
    /// The theme for the box's text, which gives its default font and size. The font falls back to the tofu font for
    /// <see cref="Garble.Tofu"/>. A locale with a font of its own remaps the theme.
    /// </summary>
    private const string ThemePath = "res://assets/fonts/dialogue_theme.tres";
    /// <summary>
    /// The folder of avatar images. Each avatar is a 48 by 48 pixel PNG named for the speaker's untranslated kind name,
    /// such as <c>Voice.png</c>. The avatar shows beside the line only if the speaker has one.
    /// </summary>
    private const string AvatarDirectory = "res://assets/avatars";
    /// <summary>
    /// How long, in seconds, a response waits after its line is typed out before the player can choose it.
    /// </summary>
    private const double ResponseAllowedWait = 0.5;

    /// <summary>
    /// Runs one dialogue at a time. With <see cref="Reentry.Queue"/>, a later request waits for the running one.
    /// </summary>
    private readonly ReentrantTask _presenting = new(Reentry.Queue);
    /// <summary>The line on screen, or null when no line is shown.</summary>
    private DialogueLine? _line;
    /// <summary>
    /// Whether the player may choose a response. It becomes true only after <see cref="ResponseAllowedWait"/>.
    /// </summary>
    private bool _responseAllowed;
    /// <summary>The index of the chosen response.</summary>
    private int _response;
    /// <summary>The id of the line to show next. It is set by <see cref="Advance"/>, and null until then.</summary>
    private string? _next;
    /// <summary>
    /// Whether the current line has finished typing out. It is used instead of the label's <c>IsTyping</c>, which is
    /// false during an inline mutation such as a wait, so it would end the line too early.
    /// </summary>
    private bool _typedOut;
    /// <summary>
    /// The actions that dialogue requested entities to run. Dialogue Manager requests them off the tick, and they start
    /// on the tick at the next check made during one of <see cref="Run"/>'s waits.
    /// </summary>
    private readonly List<RequestedAction> _asked = [];

    private readonly TextureRect _avatar = new();
    private readonly PanelContainer _avatarBackground = new()
    {
        CustomMinimumSize = new Vector2I(50, 50),
        CustomMaximumSize = new Vector2I(50, 50),
        SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
    };
    /// <summary>The speaker's name.</summary>
    private readonly Label _character = new();
    /// <summary>The line's text, garbled as the line's <see cref="Garble.Tag"/> asks.</summary>
    private readonly GarbledDialogueLabel _text = new();
    /// <summary>The response labels for the current line.</summary>
    private readonly VBoxContainer _responses = new();
    /// <summary>Contains the whole dialogue UI. It is visible only while a dialogue runs.</summary>
    private readonly MarginContainer _shown = new() { Visible = false };

    /// <summary>Builds the dialogue UI. The box starts hidden.</summary>
    public DialogueBox()
    {
        Layer = (int)CanvasRole.Interface;
        Visible = false;

        _shown.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _shown.GrowVertical = Control.GrowDirection.Begin;
        // Every line's height comes from the theme's font, so a locale's font sets the box's height.
        _shown.Theme = GD.Load<Theme>(ThemePath);
        foreach (string side in new[] { "left", "right", "bottom" })
        {
            _shown.AddThemeConstantOverride($"margin_{side}", 4);
        }
        AddChild(_shown);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.1f, 0.1f, 0.15f, 0.9f),
            ContentMarginLeft = 6,
            ContentMarginRight = 6,
            ContentMarginTop = 2,
            ContentMarginBottom = 4,
            AntiAliasing = false,
        });
        _shown.AddChild(panel);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        panel.AddChild(row);

        _avatarBackground.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.5f),
            BorderColor = new Color(1, 1, 1, 0.5f),
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            BorderWidthLeft = 1,
        });
        _avatarBackground.AddChild(_avatar);
        row.AddChild(_avatarBackground);

        var lines = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        lines.AddThemeConstantOverride("separation", 0);
        row.AddChild(lines);

        _character.Modulate = new Color(1, 0.85f, 0.4f);
        // The name arrives already translated, since a dialogue file names each speaker through its state. Translating
        // it again would look it up as a message.
        _character.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        lines.AddChild(_character);
        lines.AddChild(_text);
        lines.AddChild(_responses);
        _text.FinishedTyping += () => _typedOut = true;
    }

    /// <summary>Whether a dialogue is running.</summary>
    public bool IsPresenting { get; private set; }

    /// <summary>
    /// The world whose entities run the actions that dialogue asks for. Set it before any dialogue is presented, since
    /// every wait starts requested actions in it and throws while it is null. Play sets it and <see cref="GameState"/>
    /// for each world, and both must belong to the same world.
    /// </summary>
    public IScriptWorld? World { get; set; }

    /// <summary>
    /// The game state that supplies entities and speakers. Set it before a dialogue runs. Dialogue files see it as an
    /// extra game state, as in <c>{{Voice.Name}}</c>, and it supplies the states of the entities a dialogue is about.
    /// </summary>
    public GameState? GameState { get; set; }

    /// <inheritdoc/>
    public TickTask Show(ITick tick, string file, string title, IReadOnlyList<Entity> entities) =>
        _presenting.Run(() => Run(tick, file, title, entities));

    /// <summary>Runs the dialogue from its title, one line at a time, until a line leads nowhere.</summary>
    private async TickTask Run(ITick tick, string file, string title, IReadOnlyList<Entity> entities)
    {
        // The dialogue's actions run on this tick, as do its waits. The dialogue fails when the file is missing, when
        // GameState or World is unset, when a line's garble tag is invalid, or when Dialogue Manager's task faults.
        // However it ends, even when the tick stops, the box drops the dialogue.
        Resource resource = Load(file)
            ?? throw new System.IO.FileNotFoundException($"There is no dialogue file {PathOf(file)}.");
        GameState gameState = GameState
            ?? throw new InvalidOperationException("GameState must be set before running a dialogue.");
        DialogueState dialogueState = new()
        {
            Box = this,
            Entities = [.. entities.Select(entity => gameState.GetEntity(entity.Id))],
        };
        // Dialogue Manager gives these to the dialogue's scripts as extra game states.
        Godot.Collections.Array<Variant> states = [dialogueState, gameState];
        IsPresenting = true;
        UpdateShown();
        try
        {
            string key = title;
            while (true)
            {
                _line = null;
                // Dialogue Manager fetches the line on Godot's frames, through a .NET Task. It runs mutations off the
                // tick, and the player's input arrives off it too, so each wait below checks for these on every tick.
                Task<DialogueLine?> fetching = DialogueManager.GetNextDialogueLine(resource, key, states);
                // Every wait starts the requested actions. A mutation on a line of its own runs while the next line is
                // fetched, and it may wait for an action that it requested, so the fetch needs them started too.
                await tick.While(() => !fetching.IsCompleted, () => StartRequestedActions(tick));
                await tick.UntilCompleted(fetching);
                if (fetching.Result is not DialogueLine line)
                {
                    return;
                }
                // The rethrow names the file and the dialogue's starting title, not the line with the bad tag.
                try
                {
                    _text.GarbleFraction = Garble.FractionOf(line.Tags);
                }
                catch (FormatException e)
                {
                    throw new FormatException($"In the dialogue {file}, title {title}: {e.Message}", e);
                }
                _line = line;
                _response = 0;
                _next = null;
                ShowLine(gameState);
                // Inline mutations run while the line types out, so this wait starts the requested actions too.
                await tick.While(() => !_typedOut, () => StartRequestedActions(tick));
                if (_line.Responses.Count > 0)
                {
                    ShowResponses();
                    // Advance does one thing per press, so the press that finishes typing can't also choose. This wait
                    // stops a later press, such as one made to skip typing, from choosing a response as soon as they
                    // show.
                    var waitEndTime = tick.Time + ResponseAllowedWait;
                    await tick.While(() => tick.Time < waitEndTime, () => StartRequestedActions(tick));
                    _responseAllowed = true;
                    ShowResponses();
                }
                await tick.While(() => _next is null, () => StartRequestedActions(tick));
                key = _next!;
            }
        }
        // Ends the dialogue however it stops. Completing the requested actions' tasks releases the mutations that
        // called Act, since no wait will start those actions now.
        finally
        {
            IsPresenting = false;
            _line = null;
            _next = null;
            // A dialogue can end while its line is still typing. Stopping the label keeps its next _Process from using
            // a line that is gone. This may raise FinishedTyping, which is harmless at present.
            _text.IsTyping = false;
            _text.DialogueLine = null;
            foreach (RequestedAction asked in _asked)
            {
                asked.Done.TrySetResult();
            }
            _asked.Clear();
            ClearResponses();
            UpdateShown();
        }
    }

    /// <summary>
    /// An action that dialogue asked an entity to run, and the source of the task that reports it finished.
    /// </summary>
    private sealed record RequestedAction(EntityState Entity, string Action, TaskCompletionSource Done);

    /// <summary>
    /// Requests that an entity run an action while the dialogue runs, and returns a task that finishes when the action
    /// does. Call this through <see cref="DialogueState.Act"/>. Dialogue Manager calls that off the tick, so the action
    /// starts on the tick at the box's next check. If no dialogue is running, the task finishes at once and the action
    /// doesn't run. The task also finishes if the dialogue ends before the action starts.
    /// </summary>
    internal Task RequestAction(EntityState entity, string action)
    {
        // The continuation belongs to Dialogue Manager. It should resume on Godot's frames, not inside the world's tick
        // where the action finishes.
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (IsPresenting)
        {
            _asked.Add(new RequestedAction(entity, action, done));
        }
        else
        {
            done.SetResult();
        }
        return done.Task;
    }

    /// <summary>Starts every requested action that is waiting, without waiting for any of them to finish.</summary>
    private void StartRequestedActions(ITick tick)
    {
        if (World is null)
        {
            throw new InvalidOperationException("World must be set before running actions in a dialogue.");
        }
        // The list is copied and cleared first, so an action requested during this loop starts on a later call.
        List<RequestedAction> asked = [.. _asked];
        _asked.Clear();
        foreach (RequestedAction action in asked)
        {
            _ = RunRequestedAction(tick, action, World);
        }
    }

    /// <summary>
    /// Runs a requested action, a <see cref="TriggerAction"/> named by its string, on the controller of the entity in
    /// the world that has the state's id. A name that isn't an action, an entity that isn't in the world or has no
    /// controller, or an action that the controller doesn't respond to fails the dialogue. A later failure of the
    /// action itself goes to the world's unhandled sink, since nothing awaits it, and the dialogue goes on.
    /// </summary>
    private static async TickTask RunRequestedAction(ITick tick, RequestedAction asked, IScriptWorld world)
    {
        try
        {
            if (!Enum.TryParse(asked.Action, out TriggerAction action) || !Enum.IsDefined(action))
            {
                throw new ArgumentException($"A dialogue asked {asked.Entity.Name} for {asked.Action}, which isn't an action.");
            }
            if (!world.Entities.TryGetValue(asked.Entity.Id, out Entity? entity))
            {
                throw new ArgumentException($"A dialogue asked {asked.Entity.Name} for {asked.Action}, but an entity couldn't be found.");
            }
            if (entity.Controller is null)
            {
                throw new ArgumentException($"A dialogue asked {asked.Entity.Name} for {asked.Action}, but the entity has no controller.");
            }
            await new Call(entity.Controller, action).Run(tick);
        }
        // Runs even when the action throws, so the dialogue never waits on an action that has already failed.
        finally
        {
            asked.Done.TrySetResult();
        }
    }

    /// <inheritdoc/>
    public bool Contains(string file, string title) =>
        Load(file) is Resource resource && resource.Call("get_cues").AsStringArray().Contains(title);

    /// <summary>
    /// Returns the resource path of a dialogue file, given its name without a directory or extension.
    /// </summary>
    private static string PathOf(string file) => $"{DialogueDirectory}/{file}{DialogueExtension}";

    /// <summary>Loads a dialogue file, or returns null if there is none.</summary>
    private static Resource? Load(string file)
    {
        string path = PathOf(file);
        return ResourceLoader.Exists(path) ? GD.Load<Resource>(path) : null;
    }

    /// <summary>Shows the current line, and starts typing its text out.</summary>
    private void ShowLine(GameState gameState)
    {
        _character.Text = _line!.Character;
        _character.Visible = _line.Character != "";
        _avatar.Texture = gameState.GetSpeaker(_line.Character) is CharacterState speaker
            ? LoadAvatar(speaker.KindName)
            : null;
        _avatarBackground.Visible = _avatar.Texture is not null;
        _text.DialogueLine = _line;
        ClearResponses();
        // The new line's responses can't be chosen until the wait after typing ends.
        _typedOut = false;
        _responseAllowed = false;
        _text.TypeOut();
    }

    /// <summary>Loads the avatar image for a character kind, or returns null when the kind has none.</summary>
    private static Texture2D? LoadAvatar(string name)
    {
        string path = $"{AvatarDirectory}/{name}.png";
        return name != "" && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>
    /// Removes the response labels. They leave the children at once and are freed at the end of the frame.
    /// </summary>
    private void ClearResponses()
    {
        foreach (Node child in _responses.GetChildren())
        {
            _responses.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>
    /// Shows the responses to the current line, marking the chosen response once choosing is allowed.
    /// </summary>
    private void ShowResponses()
    {
        ClearResponses();
        if (_line is null)
        {
            return;
        }
        for (int i = 0; i < _line.Responses.Count; i++)
        {
            // The highlight appears only once the response may be chosen. Before then, the marker is transparent to
            // keep the layout.
            bool chosen = _responseAllowed && i == _response;
            _responses.AddChild(new RichTextLabel
            {
                FitContent = true,
                BbcodeEnabled = true,
                Text =
                    (chosen ? "> [u]" : "[color=transparent]>[/color] ") +
                    _line.Responses[i].Text +
                    (chosen ? "[/u]" : ""),
                Modulate = _line.Responses[i].IsAllowed ? Colors.White : Colors.Gray,
            });
        }
    }

    /// <summary>
    /// Shows the dialogue UI only while a dialogue runs. A queued dialogue starts on the tick that the last one ends,
    /// so the box stays up between them.
    /// </summary>
    private void UpdateShown() => _shown.Visible = IsPresenting;

    /// <summary>
    /// The input context whose <c>advance</c>, <c>choose_up</c> and <c>choose_down</c> actions advance the dialogue and
    /// move through its responses, read on every physics tick. While it is null, only <see cref="Advance"/> advances.
    /// </summary>
    public InputContext? Input { get; set; }

    /// <summary>Advances the dialogue, or moves through its responses, on the input context's presses.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (Input is null || !Visible || !_shown.Visible)
        {
            return;
        }
        if (Input.Action("advance").JustPressed)
        {
            Advance();
        }
        else if (Input.Action("choose_up").JustPressed)
        {
            ChooseResponse(-1);
        }
        else if (Input.Action("choose_down").JustPressed)
        {
            ChooseResponse(1);
        }
    }

    /// <summary>
    /// Advances the dialogue on the player's request. While the line is typing, a request skips the typing, which also
    /// runs the line's remaining inline mutations. Once the line has typed out, a request sets the next line, or the
    /// chosen response's line when choosing is allowed and that response is allowed. Otherwise it does nothing. The
    /// next line is fetched on the world's next tick. Does nothing when no line is shown.
    /// </summary>
    public void Advance()
    {
        if (_line is null)
        {
            return;
        }
        if (!_typedOut)
        {
            _text.SkipTyping();
        }
        else if (_line.Responses.Count == 0)
        {
            _next = _line.NextId;
        }
        else if (_responseAllowed && _line.Responses[_response].IsAllowed)
        {
            _next = _line.Responses[_response].NextId;
        }
    }

    /// <summary>
    /// Moves the chosen response by <paramref name="step"/> responses, wrapping at either end. Does nothing before a
    /// response may be chosen.
    /// </summary>
    private void ChooseResponse(int step)
    {
        if (_line is null || _line.Responses.Count == 0 || !_responseAllowed)
        {
            return;
        }
        _response = Mathf.PosMod(_response + step, _line.Responses.Count);
        ShowResponses();
    }
}
