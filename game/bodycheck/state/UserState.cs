namespace BodyCheck.State;

public class UserState
{
    public int SaveSlot { get; set; }

    public static readonly UserState Current = new();

    private UserState() { }
}
