using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.State;

using Godot;

namespace BodyCheck.Menus;

public partial class FileSelectMenu : Control
{
    private readonly SaveStore _saveStore = new(SaveStore.GameDirectory);

    private VBoxContainer _filesVBox = null!;
    private readonly List<Button> _fileButtons = [];

    /// <summary>Raised when the player presses any file button to start a game.</summary>
    public event Action<int>? GameStarted;

    /// <summary>Raised when the player presses Back.</summary>
    public event Action? ClosePressed;

    public override void _Ready()
    {
        _filesVBox = GetNode<VBoxContainer>("%FilesVBox");
        GetNode<Button>("%BackButton").Pressed += () => ClosePressed?.Invoke();

        // Remove example file buttons.
        foreach (Node child in _filesVBox.FindChildren("*"))
        {
            if (child is Button fileButton)
            {
                _filesVBox.RemoveChild(fileButton);
                fileButton.QueueFree();
            }
        }

        List<bool> slotExists = [.. _saveStore.GetGameSaveSlots()];
        // Fill in the minimum number of slots with new saves.
        slotExists.AddRange(Enumerable.Repeat(false, Math.Max(0, SaveStore.MinSlotCount - slotExists.Count)));
        // During development, make sure there's always another save slot available, if not over the max.
        // (We should eventually decide how this detects "during development.")
        if (!slotExists.Contains(false) && slotExists.Count < SaveStore.MaxSlotCount)
        {
            slotExists.Add(false);
        }

        for (int slot = 0; slot < slotExists.Count; slot++)
        {
            Button button;
            if (slotExists[slot] && _saveStore.Load(slot) is SaveData save)
            {
                FileButton fileButton = GD.Load<PackedScene>("res://assets/menus/file_button.tscn").Instantiate<FileButton>();
                button = fileButton;
                _filesVBox.AddChild(button);
                fileButton.Location = "<Location>";
                fileButton.LastPlayed = save.Saved.ToString("yyyy-MM-dd HH:mm");
                fileButton.Duration = "<Play time>";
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
