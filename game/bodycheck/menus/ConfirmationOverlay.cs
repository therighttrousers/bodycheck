using System;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// An overlay that covers the screen and asks the player to confirm or cancel something, which is the root of
/// <c>assets/menus/confirmation_overlay.tscn</c>. Set its text after it enters the tree, and set <c>Visible</c> to show
/// it, with the cancel button focused. It doesn't hide itself, so hide it when either event is raised.
/// </summary>
/// <remarks>
/// The scene must contain a label with the unique name <c>MessageLabel</c>, a button with the unique name
/// <c>OkButton</c>, and a <see cref="Menus.CancelButton"/> with the unique name <c>CancelButton</c>. The rest of its
/// layout is free to change.
/// </remarks>
public partial class ConfirmationOverlay : CanvasLayer
{
    private Label _messageLabel = null!;
    private Button _okButton = null!;
    private CancelButton _cancelButton = null!;

    /// <summary>Raised when the player confirms.</summary>
    public event Action? OkPressed;

    /// <summary>Raised when the player presses the cancel button, or <c>ui_cancel</c> while the overlay is visible.</summary>
    public event Action? CancelPressed;

    public override void _Ready()
    {
        Layer = (int)CanvasRole.Modal;

        _messageLabel = GetNode<Label>("%MessageLabel");
        _okButton = GetNode<Button>("%OkButton");
        _cancelButton = GetNode<CancelButton>("%CancelButton");

        _okButton.Pressed += () => OkPressed?.Invoke();
        _cancelButton.Pressed += () => CancelPressed?.Invoke();

        VisibilityChanged += OnVisibilityChanged;
    }

    /// <summary>What the player is asked to confirm, already translated.</summary>
    public string MessageText { get => _messageLabel.Text; set => _messageLabel.Text = value; }

    /// <summary>The text of the button that confirms, already translated.</summary>
    public string OkText { get => _okButton.Text; set => _okButton.Text = value; }

    /// <summary>The text of the button that cancels, already translated.</summary>
    public string CancelText { get => _cancelButton.Text; set => _cancelButton.Text = value; }

    private void OnVisibilityChanged()
    {
        if (Visible)
        {
            // The safe choice, so that pressing accept twice confirms nothing.
            _cancelButton.GrabFocus();
        }
    }
}
