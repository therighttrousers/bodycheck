using System;

using Godot;

namespace BodyCheck.State;

/// <summary>
/// The saved game in <paramref name="slot"/> of <paramref name="store"/>, as the game is played: load it to continue
/// the game, and save to it as the game goes on. A failure to read or write the save is logged as an error, not
/// thrown, so that the game goes on.
/// </summary>
public sealed class SavedGame(SaveStore store, int slot)
{
    /// <summary>
    /// Returns the state of the saved game, or a new game's state if there is no save or it can't be read. A save that
    /// can't be read is moved aside, as <see cref="SaveStore.Load"/> describes.
    /// </summary>
    public GameState Load()
    {
        try
        {
            return store.Load(slot) is SaveData save ? new GameState(save) : new GameState();
        }
        catch (StateFileException e)
        {
            GD.PushError(e.Message);
            return new GameState();
        }
    }

    /// <summary>Saves <paramref name="state"/>, in place of the slot's save.</summary>
    /// <param name="state">The state to save.</param>
    /// <param name="areaName">The name of the area where the game continues, as in <see cref="SaveData.AreaName"/>.</param>
    /// <returns>Whether the save was written. If not, the earlier save is still in the slot.</returns>
    public bool Save(GameState state, string? areaName)
    {
        try
        {
            store.Save(slot, state.ToSave(DateTimeOffset.Now, areaName));
            return true;
        }
        catch (StateFileException e)
        {
            GD.PushError($"The game can't be saved: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Writes <paramref name="playTime"/> and the current time into the slot's save, and leaves the rest of it
    /// unchanged. Call it when the player leaves the game, so that the time played since the last save isn't lost, but
    /// the game still continues where it was saved. Does nothing if the slot has no save, as before the first save
    /// point of a new game.
    /// </summary>
    public void SavePlayTime(TimeSpan playTime)
    {
        try
        {
            if (store.Load(slot) is SaveData save)
            {
                store.Save(slot, save with { Saved = DateTimeOffset.Now, PlayTime = playTime });
            }
        }
        catch (StateFileException e)
        {
            GD.PushError($"The play time can't be saved: {e.Message}");
        }
    }
}
