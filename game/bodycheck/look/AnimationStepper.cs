using System.Collections.Generic;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Advances <see cref="AnimationMixer"/>s in steps, so that their poses change choppily, as in mid-1990s games, which
/// stored few poses and didn't blend between them. It advances only the mixers added to the tree after it entered the
/// tree, so add it before them. Mixers already in the tree keep advancing every frame by themselves, and so do mixers in
/// the group <see cref="UnsteppedGroup"/>, such as the face display's tree, whose flicker is finer than the steps. Steps are spaced
/// in real time, so that slow motion doesn't make them choppier. Only poses step, so bodies still move smoothly. All
/// mixers step together, and none advance while the tree is paused. Set <see cref="Enabled"/> to false to advance them
/// every frame instead.
/// </summary>
public partial class AnimationStepper : Node
{
    /// <summary>
    /// The group that exempts a mixer from stepping, so that it advances every frame. Add the mixer to it in its scene,
    /// before the mixer enters the tree.
    /// </summary>
    public const string UnsteppedGroup = "unstepped_animation";

    /// <summary>The number of steps per second of real time, when stepping is enabled.</summary>
    private const float StepsPerSecond = 10;

    /// <summary>
    /// The mixers added since this node entered the tree, except the freed ones. Mixers that have left the tree stay
    /// here, and are skipped.
    /// </summary>
    private readonly List<AnimationMixer> _mixers = [];

    /// <summary>The real time since the last step was due. It decides when the next step is due.</summary>
    private float _realTime;
    /// <summary>The game time since the mixers last advanced. The mixers advance by this much.</summary>
    private float _gameTime;

    /// <summary>Whether animations advance in steps. When false, they advance every frame.</summary>
    public bool Enabled { get; set; }

    public override void _EnterTree() => GetTree().NodeAdded += OnNodeAdded;

    public override void _ExitTree() => GetTree().NodeAdded -= OnNodeAdded;

    public override void _Process(double delta)
    {
        // Engine.TimeScale scales delta, so dividing by it gives real time.
        _gameTime += (float)delta;
        _realTime += (float)(delta / Engine.TimeScale);
        if (Enabled && _realTime < 1 / StepsPerSecond)
        {
            return;
        }

        _mixers.RemoveAll(mixer => !IsInstanceValid(mixer));
        foreach (AnimationMixer mixer in _mixers)
        {
            if (mixer.IsInsideTree())
            {
                mixer.Advance(_gameTime);
            }
        }
        // Each step advances by all the game time since the last one, so no game time is lost.
        _gameTime = 0;
        // Keeps the leftover real time, so the steps stay evenly spaced.
        _realTime %= 1 / StepsPerSecond;
    }

    private void OnNodeAdded(Node node)
    {
        if (node is AnimationMixer mixer && !mixer.IsInGroup(UnsteppedGroup))
        {
            // Manual mode stops the mixer advancing by itself, so this node advances it instead.
            mixer.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _mixers.Add(mixer);
        }
    }
}
