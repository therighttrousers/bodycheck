using Godot;

namespace BodyCheck.Input;

/// <summary>
/// The table of icons that show the player which key, gamepad button or stick to use. Use it wherever the interface
/// names an input. Load the game's table from <see cref="Path"/>. An artist can edit it in Godot's inspector.
/// </summary>
/// <remarks>
/// A key, button or axis that has no icon is missing from its dictionary, so look it up with <c>TryGetValue</c> unless
/// it is known to be there. An icon is 16 pixels high, and from 16 to 32 pixels wide: the icon of Shift is 32 pixels
/// wide.
/// </remarks>
[GlobalClass]
public partial class InputIcons : Resource
{
    /// <summary>The path to the game's table.</summary>
    public const string Path = "res://assets/prompts/input_icons.tres";

    /// <summary>
    /// The icon of each key. A key of the numeric keypad has the same icon as the key elsewhere with the same label.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<Key, Texture2D> Keys { get; set; } = new();

    /// <summary>The icons of an Xbox controller.</summary>
    [Export]
    public GamepadIcons Microsoft { get; set; } = null!;

    /// <summary>The icons of a Nintendo Switch controller.</summary>
    [Export]
    public GamepadIcons Nintendo { get; set; } = null!;

    /// <summary>The icons of a PlayStation controller.</summary>
    [Export]
    public GamepadIcons Sony { get; set; } = null!;

    /// <summary>The icons of a Steam Deck.</summary>
    [Export]
    public GamepadIcons SteamDeck { get; set; } = null!;
}
