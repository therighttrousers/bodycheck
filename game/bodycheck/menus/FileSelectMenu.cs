using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// The file select menu, which is the root of <c>assets/menus/file_select_menu.tscn</c>. It shows a button for each save
/// slot: a <see cref="FileButton"/> for a slot that contains a save, and a button for a new game for a slot that
/// doesn't. It shows at least <see cref="SaveStore.MinSlotCount"/> slots, and at least one empty slot, unless there are
/// <see cref="SaveStore.MaxSlotCount"/>. Call <see cref="Open"/> to show it.
/// </summary>
/// <remarks>
/// The scene must contain a container with the unique name <c>FilesVBox</c>, a confirmation overlay with the unique
/// name <c>DeleteOverlay</c>, and a <see cref="CancelButton"/> with the unique name <c>BackButton</c>, which comes
/// before the overlay in the tree. The buttons in <c>FilesVBox</c> are examples, so that the layout shows in the editor,
/// and the menu replaces them with a button for each slot. The rest of its layout is free to change.
/// </remarks>
public partial class FileSelectMenu : Control
{
    /// <summary>The translation context for the menu's text that code sets.</summary>
    public const string Context = "file select menu";

    private readonly SaveStore _saveStore = new(SaveStore.GameDirectory);

    private VBoxContainer _filesVBox = null!;
    private readonly List<FileButtonBase> _fileButtons = [];
    private ConfirmationOverlay _deleteOverlay = null!;
    // This is used to pass the slot number to delete through the confirmation overlay. (Ugh.)
    private int _slotToDelete;

    /// <summary>
    /// Raised with the slot when the player presses a slot's button, to continue its save or start a new game in it. The
    /// menu doesn't start the game itself.
    /// </summary>
    public event Action<int>? GameStarted;

    /// <summary>Raised when the player presses Back. The menu doesn't close itself.</summary>
    public event Action? ClosePressed;

    public override void _Ready()
    {
        _filesVBox = GetNode<VBoxContainer>("%FilesVBox");
        _deleteOverlay = GetNode<ConfirmationOverlay>("%DeleteOverlay");

        _deleteOverlay.OkPressed += DeleteOkPressed;
        _deleteOverlay.CancelPressed += DeleteCancelPressed;

        GetNode<CancelButton>("%BackButton").Pressed += () => ClosePressed?.Invoke();

        // Remove the example buttons, which are there for the editor.
        foreach (Node child in _filesVBox.FindChildren("*"))
        {
            if (child is FileButtonBase fileButton)
            {
                _filesVBox.RemoveChild(fileButton);
                fileButton.QueueFree();
            }
        }

        List<bool> slotExists = [.. _saveStore.GetGameSaveSlots()];
        // Fill in empty slots up to the minimum.
        slotExists.AddRange(Enumerable.Repeat(false, Math.Max(0, SaveStore.MinSlotCount - slotExists.Count)));
        // During development, there is always an empty slot, up to the maximum. How the game tells development from a
        // release is still to be decided, so for now this applies to every build.
        if (!slotExists.Contains(false) && slotExists.Count < SaveStore.MaxSlotCount)
        {
            slotExists.Add(false);
        }

        for (int slot = 0; slot < slotExists.Count; slot++)
        {
            FileButtonBase button = slotExists[slot] && LoadOrNull(slot) is SaveData save
                ? AddFileButton(slot, save)
                : AddFileNewButton(slot);
            _fileButtons.Add(button);
        }
    }

    /// <summary>
    /// Creates a <see cref="FileButton"/>, adds it to the files list, populates its labels, and wires up its buttons.
    /// </summary>
    private FileButton AddFileButton(int slot, SaveData save)
    {
        FileButton container = GD.Load<PackedScene>("res://assets/menus/file_button.tscn")
            .Instantiate<FileButton>();
        // Add it now to make sure its _Ready method gets called, so it can find its child components.
        _filesVBox.AddChild(container);
        container.Location = AreaNames.Translate(save.AreaName) ?? "";
        container.LastPlayed = save.Saved.ToString("yyyy-MM-dd HH:mm");
        container.Duration = FormatPlayTime(save.PlayTime);
        container.StartButton.Pressed += () => GameStarted?.Invoke(slot);
        container.DeleteButton.Pressed += () => DeletePressed(slot);
        return container;
    }

    /// <summary>
    /// Creates a <see cref="FileNewButton"/>, adds it to the files list, and wires up its button.
    /// </summary>
    private FileNewButton AddFileNewButton(int slot)
    {
        FileNewButton container = GD.Load<PackedScene>("res://assets/menus/file_new_button.tscn")
            .Instantiate<FileNewButton>();
        // Add it now to make sure its _Ready method gets called, so it can find its child components.
        _filesVBox.AddChild(container);
        container.StartButton.Pressed += () => GameStarted?.Invoke(slot);
        return container;
    }

    private void DeletePressed(int slot)
    {
        // TRANSLATORS: {slot} is the save slot's number, counted from 1.
        _deleteOverlay.MessageText = Translatable.Translate("Delete the file in slot {slot}?", Context)
            .Replace("{slot}", (slot + 1).ToString());
        // Translate the buttons each time, because the player can change the language after the menu is ready.
        _deleteOverlay.OkText = Translatable.Translate("Delete it", Context);
        _deleteOverlay.CancelText = Translatable.Translate("Don't delete it", Context);
        _slotToDelete = slot;
        _deleteOverlay.Visible = true;
    }

    private void DeleteOkPressed()
    {
        _deleteOverlay.Visible = false;
        FocusSlot(_slotToDelete);
        DeleteSlot(_slotToDelete);
    }

    private void DeleteCancelPressed()
    {
        _deleteOverlay.Visible = false;
        FocusSlot(_slotToDelete);
    }

    /// <summary>
    /// Formats <paramref name="playTime"/> as hours, minutes and seconds, such as <c>1:02:03</c>. The hours have no
    /// upper limit, and the seconds are rounded down.
    /// </summary>
    internal static string FormatPlayTime(TimeSpan playTime) =>
        $"{(long)playTime.TotalHours}:{playTime.Minutes:00}:{playTime.Seconds:00}";

    /// <summary>
    /// Loads the save in <paramref name="slot"/>. An unreadable save is shown as an error and returns null, because
    /// <c>SaveStore.Load</c> moves that file aside and leaves the slot empty.
    /// </summary>
    private SaveData? LoadOrNull(int slot)
    {
        try
        {
            return _saveStore.Load(slot);
        }
        catch (SaveStoreException e)
        {
            GD.PushError(e.Message);
            return null;
        }
    }

    /// <summary>
    /// Deletes the save at the given <paramref name="slot"/>, replaces the corresponding button in the files list
    /// with a new <see cref="FileNewButton"/>, and restores focus if deleting the old button caused focus to be lost.
    /// Only changes the button if the file doesn't exist. Does nothing if deleting fails.
    /// </summary>
    private void DeleteSlot(int slot)
    {
        try
        {
            _saveStore.Delete(slot);
        }
        catch (SaveStoreException e)
        {
            GD.PushError(e.Message);
            return;
        }

        // Two outcomes from above: the file didn't exist, or it did but was deleted. Either way, replace the button.

        FileButtonBase oldButton = _fileButtons[slot];
        bool hadFocus = GetViewport().GuiGetFocusOwner() is Control focusOwner && oldButton.IsAncestorOf(focusOwner);
        _filesVBox.RemoveChild(oldButton);
        oldButton.QueueFree();

        var newButton = AddFileNewButton(slot);
        _filesVBox.MoveChild(newButton, slot);
        _fileButtons[slot] = newButton;
        if (hadFocus)
        {
            newButton.StartButton.GrabFocus();
        }
    }

    /// <summary>Shows the menu, with the button of the current save slot focused, or the first if there is none.</summary>
    public void Open()
    {
        Visible = true;
        if (_fileButtons.Count > 0)
        {
            FocusSlot(UserState.Current.SaveSlot);
        }
    }

    private void FocusSlot(int slot)
    {
        if (slot < 0 || slot >= _fileButtons.Count)
        {
            slot = 0;
        }
        _fileButtons[slot].StartButton.GrabFocus();
    }
}
