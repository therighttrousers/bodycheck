using System;

using BodyCheck.Core;
using BodyCheck.Core.Scripts;

namespace BodyCheck.Modes;

/// <summary>
/// The game's mode, and how the mode affects the simulation: whether the tree is paused, and how fast game time runs.
/// Use the static instances for the modes with fixed properties. Use the nested classes for the modes that change over
/// time or carry data. It is in the game rather than Core because it carries what Core doesn't read, such as how a
/// cutscene is presented. A <see cref="Cutscene"/> is replaced when its request changes in value, and
/// <see cref="GameModeManager.GameModeChanged"/> reports the new state. <see cref="SlowingForPhase"/> is the exception:
/// <see cref="SlowingForPhase.Step"/> changes it in place.
/// </summary>
public abstract class GameModeState
{
    /// <summary>How long, in real seconds, the slowdown before a phase takes to reach the slowest factor.</summary>
    private const float SlowdownTime = 0.5f;

    /// <summary>
    /// The slowest factor, as a fraction of the gameplay speed. The slowdown falls to it, and <see cref="Phasing"/>
    /// stays at it. It is above zero so that physics steps don't become very small: the time scale shortens each step's
    /// game time while the tick rate stays the same. <see cref="SlowdownFactor"/> ranges from 1 down to this value.
    /// </summary>
    public const double SlowestSlowdownFactor = 0.05;

    /// <summary>Normal play: time runs at normal speed, and the tree is not paused.</summary>
    public static readonly GameModeState Playing = new Simple(mode: GameMode.Playing, uiPause: false, pause: false);

    /// <summary>The menu, which is a UI pause that pauses the tree.</summary>
    public static readonly GameModeState Menu = new Simple(mode: GameMode.Menu, uiPause: true, pause: true);

    /// <summary>The map, which is a UI pause that pauses the tree.</summary>
    public static readonly GameModeState Map = new Simple(mode: GameMode.Map, uiPause: true, pause: true);

    /// <summary>
    /// The map while it closes. <see cref="GameModeManager.NotLookingAtMap"/> ends this state, once the camera has
    /// moved back from the map.
    /// </summary>
    public static readonly GameModeState EndingMap = new Simple(mode: GameMode.EndingMap, uiPause: true, pause: true);

    /// <summary>
    /// The pause while the player aims a phase. It follows the slowdown, and lasts while the world requests a pause.
    /// The tree is paused, so each physics tick the manager calls
    /// <see cref="BodyCheck.Core.Simulation.WorldNode.StepPaused"/> in place of the world's own step.
    /// </summary>
    public static readonly GameModeState Phasing = new Simple(
        mode: GameMode.Phasing, uiPause: false, pause: true, slowdownFactor: SlowestSlowdownFactor);

    /// <summary>
    /// Prevents other types from deriving from this class, so that the modes are only those defined here.
    /// </summary>
    private GameModeState() { }

    /// <summary>The mode that this state is.</summary>
    public abstract GameMode Mode { get; }

    /// <summary>
    /// Whether this state is a UI pause, such as the menu or map. Entering a UI pause saves the state under it, so that
    /// ending the pause returns to that state.
    /// </summary>
    public abstract bool UiPause { get; }

    /// <summary>Whether the tree is paused in this state.</summary>
    public abstract bool Pause { get; }

    /// <summary>
    /// The fraction of <see cref="Features.GameplaySpeed"/> at which game time runs: 1 when not slowed, and smaller
    /// when slower.
    /// </summary>
    public abstract double SlowdownFactor { get; }

    /// <summary>A state whose properties are fixed when it is created.</summary>
    private sealed class Simple(GameMode mode, bool uiPause, bool pause, double slowdownFactor = 1) : GameModeState
    {
        public override GameMode Mode => mode;
        public override bool UiPause => uiPause;
        public override bool Pause => pause;
        public override double SlowdownFactor => slowdownFactor;
    }

    /// <summary>
    /// The state while the game slows down before a phase. Each call to <see cref="Step"/> adds its real time, so
    /// <see cref="SlowdownFactor"/> falls linearly from 1 to <see cref="SlowestSlowdownFactor"/> over half a real
    /// second (<see cref="SlowdownTime"/>). This state changes in place, so the manager raises no
    /// <see cref="GameModeManager.GameModeChanged"/> as the slowdown progresses. When the slowdown reaches the slowest
    /// factor, the manager moves to <see cref="Phasing"/>.
    /// </summary>
    public sealed class SlowingForPhase : GameModeState
    {
        /// <summary>The progress of the slowdown, from 0 at normal speed to 1 at the slowest factor.</summary>
        private double _slowdown;

        public override GameMode Mode => GameMode.SlowingForPhase;
        public override bool UiPause => false;
        public override bool Pause => false;
        public override double SlowdownFactor => (1 - _slowdown) * (1 - SlowestSlowdownFactor) + SlowestSlowdownFactor;

        /// <summary>
        /// Advances the slowdown by <paramref name="realDt"/>. Pass the real time since the last step, in seconds.
        /// </summary>
        /// <param name="realDt">The real time since the last step, in seconds.</param>
        /// <returns>Whether the slowdown has reached the slowest factor.</returns>
        public bool Step(double realDt)
        {
            _slowdown = Math.Min(1, _slowdown + realDt / SlowdownTime);
            return _slowdown >= 1;
        }
    }

    /// <summary>
    /// The state while a cutscene plays. Game time runs at normal speed, and the tree is not paused, so the world keeps
    /// running. Presentation follows the options, such as the letterbox, which shows when
    /// <see cref="CutsceneOptions.Letterbox"/> is set. The primary constructor receives the world's current options,
    /// the join of all open cutscene requests.
    /// </summary>
    public sealed class Cutscene(CutsceneOptions options) : GameModeState
    {
        public override GameMode Mode => GameMode.Cutscene;
        public override bool UiPause => false;
        public override bool Pause => false;
        public override double SlowdownFactor => 1;
        /// <summary>The join of the world's open cutscene requests' options when this state was made.</summary>
        public CutsceneOptions Options { get; } = options;
    }
}
