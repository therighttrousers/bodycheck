namespace BodyCheck.Core;

/// <summary>
/// The player's input on one tick. The axes run from -1 to 1, with positive axes to the right and upward. The defaults
/// mean no input.
/// </summary>
/// <param name="XAxis">The horizontal axis: -1 for left, 1 for right.</param>
/// <param name="YAxis">The vertical axis: -1 for down, 1 for up.</param>
/// <param name="JumpHeld">Whether the jump button is held.</param>
/// <param name="PhaseHeld">Whether the phase button is held.</param>
/// <param name="SpawnHeld">Whether the spawn button is held.</param>
/// <param name="CrossHeld">Whether the button that crosses between the strips is held.</param>
/// <param name="InteractHeld">Whether the interact button is held.</param>
/// <param name="LookYAxis">
/// The vertical axis of the stick that only looks: -1 for down, 1 for up. It never moves the player or aims.
/// </param>
public readonly record struct PlayerInput(
    float XAxis = 0,
    float YAxis = 0,
    bool JumpHeld = false,
    bool PhaseHeld = false,
    bool SpawnHeld = false,
    bool CrossHeld = false,
    bool InteractHeld = false,
    float LookYAxis = 0)
{
    /// <summary>
    /// Whether the player's input asks the camera to look up or down, with <see cref="YAxis"/>,
    /// <see cref="LookYAxis"/> or both. Looking needs vertical input alone, so any other input, such as moving
    /// horizontally, jumping, phasing, spawning, crossing or interacting, stops it.
    /// </summary>
    public bool IsLooking =>
        (YAxis != 0 || LookYAxis != 0) &&
        XAxis == 0 && !JumpHeld && !PhaseHeld && !SpawnHeld && !CrossHeld && !InteractHeld;
}
