using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Simulation;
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
/// <remarks>
/// Its look is the scene <c>assets/dialogue/dialogue_box.tscn</c>, whose root is a <see cref="Control"/> that contains
/// controls with these unique names: a container <c>AvatarFrame</c>, a <see cref="TextureRect"/> <c>Avatar</c>, a
/// <see cref="Label"/> <c>Speaker</c>, a <see cref="GarbledDialogueLabel"/> <c>Line</c>, three nested containers for
/// the responses, and an <see cref="ActionPrompt"/> <c>NextPrompt</c>. The outermost container, <c>ResponsesOuter</c>,
/// must have a width of its own, since it reserves the responses' space while the line types out.
/// <c>ResponsesInner</c> is hidden until the responses show. To the innermost, <c>Responses</c>, the box adds a
/// <see cref="ResponseLabel"/> for each response. <c>NextPrompt</c> is hidden until the player can go on or choose, so
/// hiding it must not move the rest. The box replaces the sample text, avatar, responses and prompt that the scene gives
/// them. The rest of the scene's layout is free to change.
/// </remarks>
public partial class DialogueBox : CanvasLayer, IDialoguePresenter
{
    private const string DialogueDirectory = "res://assets/dialogue";
    private const string DialogueExtension = ".dialogue";
    /// <summary>The path to the box's scene.</summary>
    private const string ScenePath = "res://assets/dialogue/dialogue_box.tscn";
    /// <summary>The path to the scene of one response, whose root is a <see cref="ResponseLabel"/>.</summary>
    private const string ResponseScenePath = "res://assets/dialogue/response.tscn";
    /// <summary>
    /// The folder of avatar images. Each avatar is a 48 by 48 pixel PNG named for the speaker's untranslated kind name,
    /// such as <c>Voice.png</c>. The avatar shows beside the line only if the speaker has one.
    /// </summary>
    private const string AvatarDirectory = "res://assets/avatars";
    /// <summary>
    /// How long, in seconds, after a line is typed out its responses show, and the player can choose one.
    /// </summary>
    private const double ResponseAllowedWait = 0.25;
    /// <summary>
    /// The tag of a response that the game doesn't remember the player choosing, written as <c>[#untracked]</c>.
    /// </summary>
    private const string UntrackedTag = "untracked";
    /// <summary>The translation context of the words of the prompt that shows which input advances.</summary>
    private const string PromptContext = "dialogue prompt";

    /// <summary>
    /// Runs one dialogue at a time. With <see cref="Reentry.Queue"/>, a later request waits for the running one.
    /// </summary>
    private readonly ReentrantTask _presenting = new(Reentry.Queue);
    /// <summary>
    /// The actions that dialogue requested entities to run. Dialogue Manager requests them off the tick, and they start
    /// on the tick at the next check made by <see cref="WaitWhile"/>.
    /// </summary>
    private readonly List<RequestedAction> _asked = [];
    /// <summary>
    /// The player's last press that no wait has taken, or null. The press arrives off the world's tick, and
    /// <see cref="WaitWhile"/> takes it on the tick.
    /// </summary>
    private Press? _press;

    /// <summary>
    /// The whole dialogue UI, which is the root of the box's scene. It is visible only while a dialogue runs. A queued
    /// dialogue starts in the tick that the last one ends, so the UI stays up between them.
    /// </summary>
    private readonly Control _shown = GD.Load<PackedScene>(ScenePath).Instantiate<Control>();
    private readonly PackedScene _responseScene = GD.Load<PackedScene>(ResponseScenePath);
    /// <summary>What surrounds the avatar. It is hidden when the speaker has no avatar.</summary>
    private readonly Control _avatarFrame;
    private readonly TextureRect _avatar;
    /// <summary>The speaker's name.</summary>
    private readonly Label _speaker;
    /// <summary>The line's text, garbled as the line's <see cref="Garble.Tag"/> asks.</summary>
    private readonly GarbledDialogueLabel _text;
    /// <summary>
    /// Reserves the space for a line's responses, so that the line doesn't wrap again when they show. It is hidden for
    /// a line without responses.
    /// </summary>
    private readonly Container _responsesOuter;
    /// <summary>What <see cref="_responsesOuter"/> contains. It is hidden until the responses show.</summary>
    private readonly Container _responsesInner;
    /// <summary>Contains a <see cref="ResponseLabel"/> for each response to the current line.</summary>
    private readonly Container _responses;

    /// <summary>
    /// Shows which input advances to the next line or chooses the selected response. It is visible only while the
    /// player can do that.
    /// </summary>
    private readonly ActionPrompt _nextPrompt;

    /// <summary>Creates the dialogue UI from its scene. The box starts hidden.</summary>
    public DialogueBox()
    {
        Layer = (int)CanvasRole.Interface;
        Visible = false;
        // Before the world's tick, so that the dialogue takes a press in the tick of the frame it was made in.
        ProcessPhysicsPriority = WorldNode.PhysicsPriority - 1;

        _avatarFrame = _shown.GetNode<Control>("%AvatarFrame");
        _avatar = _shown.GetNode<TextureRect>("%Avatar");
        _speaker = _shown.GetNode<Label>("%Speaker");
        _text = _shown.GetNode<GarbledDialogueLabel>("%Line");
        _responsesOuter = _shown.GetNode<Container>("%ResponsesOuter");
        _responsesInner = _shown.GetNode<Container>("%ResponsesInner");
        _responses = _shown.GetNode<Container>("%Responses");
        _nextPrompt = _shown.GetNode<ActionPrompt>("%NextPrompt");

        // The scene is visible and has sample content, so that an artist can see it in the editor. The box shows before
        // its first line arrives, so the samples are cleared here.
        _shown.Visible = false;
        _avatar.Texture = null;
        _speaker.Text = "";
        _text.Text = "";
        HideResponses(reserveSpace: false);
        _nextPrompt.Visible = false;

        // The name arrives already translated, since a dialogue file names each speaker through its state. Translating
        // it again would look it up as a message.
        _speaker.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        AddChild(_shown);
    }

    /// <summary>Whether a dialogue is running.</summary>
    public bool IsPresenting => _shown.Visible;

    /// <summary>
    /// The world whose entities run the actions that dialogue requests, or null in a scene without a world, where a
    /// dialogue that requests an action fails. If you set it, <see cref="GameState"/> must be the state that the world
    /// was built with.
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
        // GameState is unset, when it requests an action and World is null, when a line's garble tag is invalid, or
        // when Dialogue Manager's task faults. However it ends, even when the tick stops, the box drops the dialogue.
        Resource resource = Load(file)
            ?? throw new System.IO.FileNotFoundException($"There is no dialogue file {PathOf(file)}.");
        GameState gameState = GameState
            ?? throw new InvalidOperationException("GameState must be set before running a dialogue.");
        DialogueState dialogueState = new()
        {
            Box = this,
            Entities = [.. entities.Select(entity => gameState.GetEntity(entity.Id))],
        };
        Running running = new(file, title, gameState);
        // Dialogue Manager gives these to the dialogue's scripts as extra game states.
        Godot.Collections.Array<Variant> states = [dialogueState, gameState];
        _shown.Visible = true;
        try
        {
            string key = title;
            while (true)
            {
                DialogueLine? line = null;
                await Fetch(tick, resource, key, states, fetched => line = fetched);
                if (line is null)
                {
                    return;
                }
                ShowLine(running, line);
                await TypeOut(tick);
                await WaitForNextId(tick, running, line, id => key = id);
            }
        }
        // Ends the dialogue however it stops. Completing the requested actions' tasks releases the mutations that
        // called Act, since no wait will start those actions now.
        finally
        {
            _shown.Visible = false;
            _press = null;
            // A dialogue can end while its line is still typing. Stopping the label keeps its next _Process from using
            // a line that is gone.
            _text.IsTyping = false;
            _text.DialogueLine = null;
            foreach (RequestedAction asked in _asked)
            {
                asked.Done.TrySetResult();
            }
            _asked.Clear();
            HideResponses(reserveSpace: false);
            _nextPrompt.Visible = false;
        }
    }

    /// <summary>The dialogue that is running: its file, the title it started from, and the game's state.</summary>
    private sealed record Running(string File, string Title, GameState GameState)
    {
        /// <summary>
        /// Returns what <paramref name="read"/> reads from a tag. If the tag is invalid, the exception that it throws
        /// names this dialogue.
        /// </summary>
        public T ReadTag<T>(Func<T> read)
        {
            // The message names the title that the dialogue started from, not the line with the bad tag.
            try
            {
                return read();
            }
            catch (FormatException e)
            {
                throw new FormatException($"In the dialogue {File}, title {Title}: {e.Message}", e);
            }
        }

        /// <summary>Whether the game remembers that the player chose <paramref name="response"/>.</summary>
        private bool IsTracked(DialogueResponse response) =>
            !ReadTag(() => DialogueTags.Has(response.Tags, UntrackedTag));

        /// <summary>
        /// Whether the player has chosen <paramref name="response"/> before. Always false for an untracked one.
        /// </summary>
        public bool IsChosen(DialogueResponse response) =>
            IsTracked(response) && GameState.IsResponseChosen(File, Title, response.StaticId);

        /// <summary>Records that the player has chosen <paramref name="response"/>, unless it is untracked.</summary>
        public void Choose(DialogueResponse response)
        {
            if (IsTracked(response))
            {
                GameState.ChooseResponse(File, Title, response.StaticId);
            }
        }
    }

    /// <summary>A press of one of the dialogue's input actions.</summary>
    private enum Press
    {
        Advance,
        ChooseUp,
        ChooseDown,
    }

    /// <summary>
    /// Waits while <paramref name="condition"/> holds, checking it on every tick. Every wait in a dialogue is made with
    /// this method, so that the requested actions start on every tick, since a mutation may wait for one at any point
    /// in a dialogue. On each tick, the player's press, if one was made, is passed to <paramref name="respond"/>, or
    /// ignored without it. Each press is taken by one wait only. When a press ends the wait, the dialogue continues in
    /// the same tick.
    /// </summary>
    private async TickTask WaitWhile(ITick tick, Func<bool> condition, Action<Press>? respond = null)
    {
        while (condition())
        {
            StartRequestedActions(tick);
            if (_press is Press press)
            {
                _press = null;
                respond?.Invoke(press);
            }
            if (condition())
            {
                await tick.NextTick();
            }
        }
    }

    /// <summary>
    /// Types out the line that <see cref="ShowLine"/> set, and finishes when the line has typed out. A press of advance
    /// skips the typing, which also runs the line's remaining inline mutations.
    /// </summary>
    private async TickTask TypeOut(ITick tick)
    {
        // The label's FinishedTyping is used instead of its IsTyping, which is false during an inline mutation such as
        // a wait, so it would end the line too early.
        bool typedOut = false;
        DialogueLabel.FinishedTypingEventHandler finished = () => typedOut = true;
        _text.FinishedTyping += finished;
        try
        {
            _text.TypeOut();
            await WaitWhile(tick, () => !typedOut, press =>
            {
                if (press is Press.Advance)
                {
                    _text.SkipTyping();
                }
            });
        }
        finally
        {
            _text.FinishedTyping -= finished;
        }
    }

    /// <summary>
    /// Fetches the line with id <paramref name="key"/> from Dialogue Manager, and passes it to
    /// <paramref name="fetched"/>, or passes null when the dialogue has ended. Fails if Dialogue Manager's task faults.
    /// </summary>
    private async TickTask Fetch(
        ITick tick, Resource resource, string key, Godot.Collections.Array<Variant> states,
        Action<DialogueLine?> fetched)
    {
        // Dialogue Manager fetches the line on Godot's frames, through a .NET Task.
        Task<DialogueLine?> fetching = DialogueManager.GetNextDialogueLine(resource, key, states);
        await WaitWhile(tick, () => !fetching.IsCompleted);
        await tick.UntilCompleted(fetching);
        fetched(fetching.Result);
    }

    /// <summary>
    /// Waits for the player to go on from a line that has typed out, and passes the id of the line to show next to
    /// <paramref name="next"/>. For a line without responses, that happens on a press of advance. For a line with
    /// responses, it shows them, and the player chooses one that is allowed, which is recorded in the game's state. Fails
    /// if none is allowed, since the player could then never go on.
    /// </summary>
    private async TickTask WaitForNextId(ITick tick, Running running, DialogueLine line, Action<string> next)
    {
        _nextPrompt.TextLabel.Text = line.Responses.Count == 0
            // TRANSLATORS: Shown beside a button in the corner of the screen during a dialogue. Pressing the button goes on
            // to the next line. Keep it short.
            ? Translatable.Translate("Next", PromptContext)
            // TRANSLATORS: Shown beside a button in the corner of the screen during a dialogue. Pressing the button chooses
            // the selected response. Keep it short.
            : Translatable.Translate("Choose", PromptContext);

        if (line.Responses.Count == 0)
        {
            bool advanced = false;
            _nextPrompt.Visible = true;
            await WaitWhile(tick, () => !advanced, press => advanced = press is Press.Advance);
            _nextPrompt.Visible = false;
            next(line.NextId);
            return;
        }

        if (!line.Responses.Any(response => response.IsAllowed))
        {
            throw new InvalidOperationException($"No response to the line \"{line.Text}\" is allowed.");
        }
        // Returns the index of the first allowed response after `from`, or before it if `step` is -1, wrapping around.
        int NextAllowed(int from, int step)
        {
            do
            {
                from = Mathf.PosMod(from + step, line.Responses.Count);
            }
            while (!line.Responses[from].IsAllowed);
            return from;
        }

        // Each press does one thing, so the press that finishes typing can't also choose. This wait stops a later
        // press, such as one made to skip typing, from choosing a response as soon as they show.
        double allowedAt = tick.Time + ResponseAllowedWait;
        await WaitWhile(tick, () => tick.Time < allowedAt);
        // MinBy returns the first of equals, and false is less than true, so this is the first allowed response that the
        // player hasn't chosen before, or the first allowed one if there is none.
        int selected = Enumerable.Range(0, line.Responses.Count)
            .Where(i => line.Responses[i].IsAllowed)
            .MinBy(i => running.IsChosen(line.Responses[i]));
        bool chose = false;
        ShowResponses(running, line, selected);
        _nextPrompt.Visible = true;
        await WaitWhile(tick, () => !chose, press =>
        {
            if (press is Press.Advance)
            {
                chose = true;
            }
            else
            {
                selected = NextAllowed(selected, press is Press.ChooseUp ? -1 : 1);
                ShowResponses(running, line, selected);
            }
        });
        running.Choose(line.Responses[selected]);
        _nextPrompt.Visible = false;
        next(line.Responses[selected].NextId);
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
        if (_asked.Count == 0)
        {
            return;
        }
        if (World is null)
        {
            throw new InvalidOperationException(
                $"A dialogue asked {_asked[0].Entity.Name} for {_asked[0].Action}, but there is no world to run it in.");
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
    /// Runs a requested action, a <see cref="TriggerAction"/> named by its string, on the action target of the entity
    /// in the world that has the state's id. A name that isn't an action, an entity that isn't in the world or responds
    /// to no actions, or an action that the target doesn't respond to fails the dialogue. A later failure of the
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
            IActionTarget target = world.GetActionTarget(asked.Entity.Id)
                ?? throw new ArgumentException(
                    $"A dialogue asked {asked.Entity.Name} for {asked.Action}, but it isn't in the world or responds to no actions.");
            await new Call(target, action).Run(tick);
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

    /// <summary>
    /// Shows a line's speaker and avatar, and sets it as the label's line, garbled as its tags specify, with no
    /// responses. <see cref="TypeOut"/> then types its text out. An invalid garble tag throws a
    /// <see cref="FormatException"/> that names the dialogue.
    /// </summary>
    private void ShowLine(Running running, DialogueLine line)
    {
        // The label garbles the text when its line is set, so the fraction is set first.
        _text.GarbleFraction = running.ReadTag(() => Garble.FractionOf(line.Tags));
        _speaker.Text = line.Character;
        _speaker.Visible = line.Character != "";
        _avatar.Texture = running.GameState.GetSpeaker(line.Character) is CharacterState speaker
            ? LoadAvatar(speaker.KindName)
            : null;
        _avatarFrame.Visible = _avatar.Texture is not null;
        _text.DialogueLine = line;
        HideResponses(reserveSpace: line.Responses.Count > 0);
        _nextPrompt.Visible = false;
    }

    /// <summary>Loads the avatar image for a character kind, or returns null when the kind has none.</summary>
    private static Texture2D? LoadAvatar(string name)
    {
        string path = $"{AvatarDirectory}/{name}.png";
        return name != "" && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>
    /// Removes the responses. Reserve their space for a line that has responses to show later, so that the line doesn't
    /// wrap again when they do.
    /// </summary>
    private void HideResponses(bool reserveSpace)
    {
        _responsesOuter.Visible = reserveSpace;
        _responsesInner.Visible = false;
        foreach (Node child in _responses.GetChildren())
        {
            child.Free();
        }
    }

    /// <summary>
    /// Shows the responses to a line, marking the one at index <paramref name="selected"/>, and those that the player
    /// has chosen before.
    /// </summary>
    private void ShowResponses(Running running, DialogueLine line, int selected)
    {
        HideResponses(reserveSpace: true);
        _responsesInner.Visible = true;
        for (int i = 0; i < line.Responses.Count; i++)
        {
            DialogueResponse response = line.Responses[i];
            var label = _responseScene.Instantiate<ResponseLabel>();
            label.SetResponse(
                response.Text, selected: i == selected, chosen: running.IsChosen(response), allowed: response.IsAllowed);
            _responses.AddChild(label);
        }
    }

    /// <summary>
    /// The game's input, whose <see cref="GameInput.Dialogue"/> actions advance the dialogue and move through its
    /// responses, read on every physics tick. The box also shows which input advances. Set it once, to an input that
    /// lasts as long as the box. While it is null, only <see cref="Advance"/> advances.
    /// </summary>
    public GameInput? Input
    {
        get;
        set
        {
            field = value;
            if (value is not null)
            {
                _nextPrompt.ShowInputOf(value.Dialogue.Action("advance"), value.Icons);
            }
        }
    }

    /// <summary>
    /// Passes the presses of the dialogue's actions to the dialogue. This runs before the world's tick, in which the
    /// dialogue takes them.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        if (Input is null || !Visible || !IsPresenting)
        {
            return;
        }
        if (Input.Dialogue.Action("advance").JustPressed)
        {
            _press = Press.Advance;
        }
        else if (Input.Dialogue.Action("choose_up").JustPressed)
        {
            _press = Press.ChooseUp;
        }
        else if (Input.Dialogue.Action("choose_down").JustPressed)
        {
            _press = Press.ChooseDown;
        }
    }

    /// <summary>
    /// Advances the dialogue on the player's request, as a press of <c>advance</c> does. The dialogue takes the request
    /// on the world's next tick. While the line is typing, the request skips the typing, which also runs the line's
    /// remaining inline mutations. Once the line has typed out, the request moves on to the next line, or, once the
    /// line's responses show, to the selected response's line. Otherwise it does nothing. Does nothing when no dialogue is
    /// presented.
    /// </summary>
    public void Advance()
    {
        if (IsPresenting)
        {
            _press = Press.Advance;
        }
    }
}
