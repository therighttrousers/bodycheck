using System;

using BodyCheck.Core.Entities;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The developer menu, which is the root of <c>assets/menus/developer_menu.tscn</c>. It is a scrollable list of controls
/// that change the game being played, and a Back button. Set <see cref="GameStateSource"/>, call <see cref="Open"/> to
/// show the menu, and hide it again on <see cref="Closed"/>.
/// </summary>
/// <remarks>
/// The scene must contain a <see cref="DropDown"/> with the unique name <c>RobotDisposition</c> and a
/// <see cref="CancelButton"/> with the unique name <c>Back</c>. The rest of its layout is free to change.
/// </remarks>
public partial class DeveloperMenu : Control
{
    /// <summary>The names of the dispositions, in the order of the drop-down's entries.</summary>
    private static readonly string[] RobotDispositions = Enum.GetNames<RobotDisposition>();

    private DropDown _robotDisposition = null!;

    /// <summary>
    /// Supplies the state of the game being played, which the menu shows and changes. Set it before calling
    /// <see cref="Open"/>. It is a function because the game replaces its state, such as after a death.
    /// </summary>
    public Func<GameState> GameStateSource { get; set; } = null!;

    /// <summary>Raised when the player presses Back. The menu doesn't hide itself.</summary>
    public event Action? Closed;

    public override void _Ready()
    {
        _robotDisposition = GetNode<DropDown>("%RobotDisposition");
        _robotDisposition.Clear();
        foreach (string disposition in RobotDispositions)
        {
            _robotDisposition.AddItem(disposition);
        }
        _robotDisposition.ItemSelected += index =>
            GameStateSource().Facility.RobotDisposition = RobotDispositions[index];
        GetNode<CancelButton>("%Back").Pressed += () => Closed?.Invoke();
    }

    /// <summary>Shows the menu with the game's current state, and with the first control focused.</summary>
    public void Open()
    {
        _robotDisposition.Select(Array.IndexOf(RobotDispositions, GameStateSource().Facility.RobotDisposition));
        Visible = true;
        _robotDisposition.GrabFocus();
    }
}
