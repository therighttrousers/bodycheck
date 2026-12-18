using BodyCheck.Look;

namespace BodyCheck.Menus;

/// <summary>
/// The choices about the menus' look that code must know about and that the menus' theme can't express, such as the
/// effects of opening and closing a submenu.
/// </summary>
public static class MenuStyle
{
    /// <summary>The <see cref="SignalFault"/> to play when opening a submenu.</summary>
    public static readonly SignalFault SubmenuOpeningFault = SignalFault.Damage;

    /// <summary>The <see cref="SignalFault"/> to play when closing a submenu.</summary>
    public static readonly SignalFault SubmenuClosingFault = SignalFault.HazardRespawn;
}
