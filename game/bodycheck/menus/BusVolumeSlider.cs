using System;

using Godot;

namespace BodyCheck.Menus;

/// <summary>
/// A slider that sets the volume of one audio bus, named by <see cref="Bus"/>. The slider runs from silent to the bus's
/// full volume, on a linear scale of loudness, and it shows the bus's volume each time it is shown. The volume is the
/// bus's own, so it lasts until the game quits, and it isn't saved.
/// </summary>
[GlobalClass]
public partial class BusVolumeSlider : HSlider
{
    /// <summary>The name of the bus whose volume the slider sets, in the project's bus layout.</summary>
    [Export]
    public string Bus { get; set; } = "Master";

    private int _bus;

    /// <exception cref="InvalidOperationException">The bus layout has no bus named <see cref="Bus"/>.</exception>
    public override void _Ready()
    {
        _bus = AudioServer.GetBusIndex(Bus);
        if (_bus < 0)
        {
            throw new InvalidOperationException($"The volume slider {GetPath()} names the bus {Bus}, which doesn't exist.");
        }
        MinValue = 0;
        MaxValue = 1;
        ValueChanged += SetBusVolume;
        VisibilityChanged += ShowBusVolume;
        ShowBusVolume();
    }

    /// <summary>Moves the slider to the bus's volume, without setting the volume again.</summary>
    private void ShowBusVolume()
    {
        SetValueNoSignal(AudioServer.IsBusMute(_bus) ? 0 : AudioServer.GetBusVolumeLinear(_bus));
    }

    private void SetBusVolume(double value)
    {
        // At zero the bus is muted, since no volume in decibels is silent.
        AudioServer.SetBusMute(_bus, value <= 0);
        if (value > 0)
        {
            AudioServer.SetBusVolumeLinear(_bus, (float)value);
        }
    }
}
