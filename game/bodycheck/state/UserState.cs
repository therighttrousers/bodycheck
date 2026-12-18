namespace BodyCheck.State;

/// <summary>
/// The state of the user, as opposed to the state of one game: for now, which save slot is played. It lasts for the
/// whole process. The title screen sets the slot, and the play scene loads from and saves to it.
/// </summary>
public class UserState
{
    /// <summary>The save slot that the game loads from and saves to, which the file select menu focuses first.</summary>
    public int SaveSlot { get; set; }

    /// <summary>The user state of the running game.</summary>
    public static readonly UserState Current = new();

    private UserState() { }
}
