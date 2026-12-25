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
public readonly record struct PlayerInput(
    float XAxis = 0,
    float YAxis = 0,
    bool JumpHeld = false,
    bool PhaseHeld = false,
    bool SpawnHeld = false,
    bool CrossHeld = false)
{
    /// <summary>
    /// Whether the player is pressing up, which interacts with things. Up also looks, but only once it has been held a
    /// while.
    /// </summary>
    public bool InteractHeld => YAxis > 0;

    /// <summary>
    /// Whether the player's input asks the camera to look up or down. Looking needs vertical input alone, so any other
    /// input, such as moving, jumping, phasing, spawning or crossing, stops it.
    /// </summary>
    public bool CanLook => YAxis != 0 && XAxis == 0 && !JumpHeld && !PhaseHeld && !SpawnHeld && !CrossHeld;
}
