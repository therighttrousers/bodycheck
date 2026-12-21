using System.Threading.Tasks;

using BodyCheck.Look;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
[RequireGodotRuntime]
public class LowResViewportContainerTest
{
    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [TestCase]
    public async Task A_click_beside_a_button_leaves_the_button_focused()
    {
        var view = new LowResViewportContainer { Resolution = new Vector2I(320, 240) };
        Tree.Root.AddChild(view);
        try
        {
            var button = new Button { Size = new Vector2(40, 20) };
            view.Viewport.AddChild(button);
            button.GrabFocus();
            await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);

            // The centre of the view, which the button doesn't reach.
            Vector2 position = view.GetGlobalRect().GetCenter();
            foreach (bool pressed in new[] { true, false })
            {
                Tree.Root.PushInput(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left,
                    Pressed = pressed,
                    Position = position,
                    GlobalPosition = position,
                });
            }

            AssertThat(button.HasFocus()).IsTrue();
        }
        finally
        {
            view.Free();
        }
    }
}
