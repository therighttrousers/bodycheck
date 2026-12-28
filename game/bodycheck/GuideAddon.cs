using Godot;

namespace BodyCheck;

/// <summary>
/// Gives C# code access to the G.U.I.D.E addon, which is written in GDScript. Use it only in code that wraps the addon.
/// Everything else reads input through the game's own classes.
/// </summary>
internal static class GuideAddon
{
    /// <summary>The addon's autoload, which must be in the tree.</summary>
    public static Node Autoload => ((SceneTree)Engine.GetMainLoop()).Root.GetNode("GUIDE");

    /// <summary>Returns the class name of one of the addon's objects, or of a <c>UiJoyButton</c>.</summary>
    public static string ClassOf(GodotObject guideObject) => guideObject.GetScript().As<Script>().GetGlobalName();

    /// <summary>
    /// Returns a new instance of the class whose script is at <paramref name="path"/> in the addon's directory, such as
    /// <c>inputs/guide_input_key.gd</c>.
    /// </summary>
    public static GodotObject New(string path) => GD.Load<GDScript>($"res://addons/guide/{path}").New().AsGodotObject();
}
