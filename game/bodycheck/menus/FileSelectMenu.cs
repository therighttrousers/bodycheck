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
/// The scene must contain a container with the unique name <c>FilesVBox</c> and a button with the unique name
/// <c>BackButton</c>. The buttons in <c>FilesVBox</c> are examples, so that the layout shows in the editor, and the menu
/// replaces them with a button for each slot. The rest of its layout is free to change.
/// </remarks>
public partial class FileSelectMenu : Control
{
    private readonly SaveStore _saveStore = new(SaveStore.GameDirectory);

    private VBoxContainer _filesVBox = null!;
    private readonly List<Button> _fileButtons = [];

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
        GetNode<Button>("%BackButton").Pressed += () => ClosePressed?.Invoke();

        // Remove the example buttons, which are there for the editor.
        foreach (Node child in _filesVBox.FindChildren("*"))
        {
            if (child is Button fileButton)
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
            Button button;
            if (slotExists[slot] && LoadOrNull(slot) is SaveData save)
            {
                FileButton fileButton = GD.Load<PackedScene>("res://assets/menus/file_button.tscn").Instantiate<FileButton>();
                button = fileButton;
                _filesVBox.AddChild(button);
                // A save in no area, or from before areas, shows its room's name instead.
                fileButton.Location = AreaNames.Translate(save.AreaName) ?? save.RoomName ?? "";
                fileButton.LastPlayed = save.Saved.ToString("yyyy-MM-dd HH:mm");
                fileButton.Duration = FormatPlayTime(save.PlayTime);
            }
            else
            {
                button = GD.Load<PackedScene>("res://assets/menus/file_new_button.tscn").Instantiate<Button>();
                _filesVBox.AddChild(button);
            }
            _fileButtons.Add(button);
            int i = slot;
            button.Pressed += () => GameStarted?.Invoke(i);
        }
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
        catch (System.IO.InvalidDataException e)
        {
            GD.PushError(e.Message);
            return null;
        }
    }

    /// <summary>Shows the menu, with the button of the current save slot focused, or the first if there is none.</summary>
    public void Open()
    {
        Visible = true;
        if (_fileButtons.Count > 0)
        {
            int slot = UserState.Current.SaveSlot;
            if (slot < 0 || slot >= _fileButtons.Count)
            {
                slot = 0;
            }
            _fileButtons[slot].GrabFocus();
        }
    }
}
