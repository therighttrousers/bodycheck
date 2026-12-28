using System;

using BodyCheck.Input;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The options screen, which is the root of <c>assets/menus/options_menu.tscn</c>, with a tab for each group of
/// settings and a Back button. Any menu that offers the options instances the scene, calls <see cref="UseInput"/> once,
/// calls <see cref="Open"/> to show it, and hides it again on <see cref="Closed"/>.
/// </summary>
/// <remarks>
/// The scene must contain a <c>TabContainer</c> with the unique name <c>Tabs</c>, a <see cref="ControlsMenu"/> with the
/// unique name <c>Controls</c>, and a <see cref="CancelButton"/> with the unique name <c>Back</c>. The tabs and their
/// controls are free to change.
/// </remarks>
public partial class OptionsMenu : Control
{
    private TabContainer _tabs = null!;

    /// <summary>Raised when the player presses Back. The screen doesn't hide itself.</summary>
    public event Action? Closed;

    public override void _Ready()
    {
        _tabs = GetNode<TabContainer>("%Tabs");
        GetNode<CancelButton>("%Back").Pressed += () => Closed?.Invoke();
    }

    /// <summary>
    /// Supplies the game's input, whose bindings the screen changes. Call it once the screen is ready.
    /// <paramref name="input"/> must last as long as the screen.
    /// </summary>
    public void UseInput(GameInput input) => GetNode<ControlsMenu>("%Controls").UseInput(input);

    /// <summary>Shows the screen on its first tab, with the tabs focused, so that left and right switch tabs.</summary>
    public void Open()
    {
        Visible = true;
        _tabs.CurrentTab = 0;
        _tabs.GetTabBar().GrabFocus();
    }
}
