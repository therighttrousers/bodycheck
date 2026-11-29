namespace BodyCheck.Core;

/// <summary>
/// The mode that the game is in. The mode decides whether the world runs, and what input the player's controller gets.
/// </summary>
/// <remarks>
/// <see cref="GameMode.Playing"/> runs the world at gameplay speed.
/// <see cref="GameMode.Menu"/> and <see cref="GameMode.Map"/> pause the world to show a menu or a map.
/// <see cref="GameMode.EndingMap"/> is the map closing, still paused, until the camera has moved back.
/// <see cref="GameMode.SlowingForPhase"/> slows the game down before the pause for a phase, while the world runs and
/// the player aims.
/// <see cref="GameMode.Phasing"/> pauses the world while the player aims a phase. The interface isn't
/// paused.
/// <see cref="GameMode.Cutscene"/>, such as a dialogue, runs the world. The player's controller gets the
/// script's input instead of the player's.
/// </remarks>
public enum GameMode { Playing, Menu, Map, EndingMap, SlowingForPhase, Phasing, Cutscene }
