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
    /// The scene sets <see cref="HeadsUpDisplay.Animations"/>, and <see cref="HeadsUpDisplay.HealthBar"/> with its parts.
    /// The animations include the one that <see cref="HeadsUpDisplay.ShowSaved"/> plays. Every path in
    /// <see cref="HeadsUpDisplay.HideOnStart"/> names an element of the scene, and every track of every animation names
    /// a node of the scene, so renaming or moving a node can't silently stop an animation.
    /// </summary>
    [TestCase]
    public void TheSceneHasWhatTheScriptRequires()
    {
        var hud = GD.Load<PackedScene>("res://assets/hud/hud.tscn").Instantiate<HeadsUpDisplay>();
        try
        {
            AssertObject(hud.Animations).IsNotNull();
            AssertBool(hud.Animations.HasAnimation(HeadsUpDisplay.SavedAnimation)).IsTrue();
            AssertObject(hud.HealthBar).IsNotNull();
            AssertObject(hud.HealthBar.Frame).IsNotNull();
            AssertObject(hud.HealthBar.UnlitSegments).IsNotNull();
            AssertObject(hud.HealthBar.LitSegments).IsNotNull();
            foreach (CanvasItem item in hud.HideOnStart)
            {
                AssertObject(item).IsNotNull();
            }
            Node root = hud.Animations.GetNode(hud.Animations.RootNode);
            foreach (StringName name in hud.Animations.GetAnimationList())
            {
                Animation animation = hud.Animations.GetAnimation(name);
                for (int track = 0; track < animation.GetTrackCount(); track++)
                {
                    var path = new NodePath(animation.TrackGetPath(track).GetConcatenatedNames());
                    AssertObject(root.GetNodeOrNull(path)).OverrideFailureMessage($"{name}: {path}").IsNotNull();
                }
            }
        }
        finally
        {
            hud.Free();
        }
    }
}
