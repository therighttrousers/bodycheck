using BodyCheck.Hud;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The suite checks that the HUD's scene, which an artist edits, provides what <see cref="HeadsUpDisplay"/> requires.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HeadsUpDisplayTest
{
    /// <summary>
    /// The scene sets <see cref="HeadsUpDisplay.Animations"/>, and the animations include the one that
    /// <see cref="HeadsUpDisplay.ShowSaved"/> plays. Every path in <see cref="HeadsUpDisplay.HideOnStart"/> names an
    /// element of the scene.
    /// </summary>
    [TestCase]
    public void TheSceneHasWhatTheScriptRequires()
    {
        var hud = GD.Load<PackedScene>("res://assets/hud/hud.tscn").Instantiate<HeadsUpDisplay>();
        try
        {
            AssertObject(hud.Animations).IsNotNull();
            AssertBool(hud.Animations.HasAnimation(HeadsUpDisplay.SavedAnimation)).IsTrue();
            foreach (CanvasItem item in hud.HideOnStart)
            {
                AssertObject(item).IsNotNull();
            }
        }
        finally
        {
            hud.Free();
        }
    }
}
