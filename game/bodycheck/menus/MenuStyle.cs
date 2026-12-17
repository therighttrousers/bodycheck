using BodyCheck.Look;

namespace BodyCheck.Menus;

class MenuStyle
{
    /// <summary>The <see cref="SignalFault"/> to play when opening a submenu.</summary>
    public static readonly SignalFault SubmenuOpeningFault = SignalFault.Damage;
    /// <summary>The <see cref="SignalFault"/> to play when closing a submenu.</summary>
    public static readonly SignalFault SubmenuClosingFault = SignalFault.HazardRespawn;
}
