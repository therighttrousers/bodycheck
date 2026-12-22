using System.Threading.Tasks;

using BodyCheck.Look;
using BodyCheck.Menus;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class LanguageOptionButtonTest
{
    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [TestCase]
    public async Task The_list_opens_in_the_view_and_a_click_outside_it_or_on_its_button_closes_it()
    {
        var resolution = new Vector2I(320, 240);
        // The headless window is smaller than the view, and clicks outside the window don't reach the view.
        Vector2I windowSize = Tree.Root.Size;
        Tree.Root.Size = resolution;
        var view = new LowResViewportContainer { Resolution = resolution };
        Tree.Root.AddChild(view);
        try
        {
            var button = new LanguageOptionButton();
            view.Viewport.AddChild(button);
            PopupMenu list = button.GetPopup();
            await NextFrame();

            Vector2 onButton = button.GetGlobalRect().GetCenter();
            Vector2 outside = new(310, 230);
            foreach (Vector2 position in new[] { outside, onButton })
            {
                await Click(view, onButton);
                AssertThat(list.Visible).IsTrue();
                AssertThat(view.Viewport.GetEmbeddedSubwindows().Contains(list)).IsTrue();

                await Click(view, position);
                AssertThat(list.Visible).IsFalse();
            }
        }
        finally
        {
            view.Free();
            Tree.Root.Size = windowSize;
        }
    }

    /// <summary>Clicks at a position in the view's pixels, and waits for what the click defers.</summary>
    private static async Task Click(LowResViewportContainer view, Vector2 position)
    {
        Vector2 inWindow = view.GetGlobalTransform() * position;
        foreach (bool pressed in new[] { true, false })
        {
            Tree.Root.PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
                Position = inWindow,
                GlobalPosition = inWindow,
            });
            await NextFrame();
        }
    }

    private static async Task NextFrame() => await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
}
