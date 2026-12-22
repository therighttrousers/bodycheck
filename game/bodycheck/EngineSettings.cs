using Godot;

namespace BodyCheck;

/// <summary>
/// Reads and changes the settings that the engine stores, in the units that the player's settings use. Use it wherever
/// a setting is shown, changed, saved or restored, so that they all agree on what a value means.
/// </summary>
public static class EngineSettings
{
    /// <summary>
    /// Returns the volume of the audio bus with the index <paramref name="bus"/>, on a linear scale, where 0 is silent
    /// and 1 is the bus's full volume.
    /// </summary>
    public static float GetBusVolume(int bus) =>
        AudioServer.IsBusMute(bus) ? 0 : AudioServer.GetBusVolumeLinear(bus);

    /// <summary>
    /// Sets the volume of the audio bus with the index <paramref name="bus"/>, on the scale of
    /// <see cref="GetBusVolume"/>.
    /// </summary>
    public static void SetBusVolume(int bus, float volume)
    {
        // At zero the bus is muted, since no volume in decibels is silent.
        AudioServer.SetBusMute(bus, volume <= 0);
        if (volume > 0)
        {
            AudioServer.SetBusVolumeLinear(bus, volume);
        }
    }

    /// <summary>Returns whether <paramref name="window"/> is fullscreen, in either of the engine's ways.</summary>
    public static bool IsFullscreen(Window window) =>
        window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;

    /// <summary>
    /// Makes <paramref name="window"/> fullscreen or windowed. A window that already is so is unchanged, such as a
    /// maximized one that is to be windowed.
    /// </summary>
    public static void SetFullscreen(Window window, bool fullscreen)
    {
        if (IsFullscreen(window) != fullscreen)
        {
            window.Mode = fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        }
    }
}
