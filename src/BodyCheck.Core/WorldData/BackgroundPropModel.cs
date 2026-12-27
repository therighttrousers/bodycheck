namespace BodyCheck.Core.WorldData;

/// <summary>The model that a background prop is drawn with.</summary>
/// <remarks>
/// Resources save a model as its number, so renumbering the models changes what their entries mean. Give a new model a
/// number that no model has had.
/// </remarks>
public enum BackgroundPropModel
{
    /// <summary>A tall lamp with a shade on each side.</summary>
    WideLamp = 0,
    /// <summary>An 80s-style datacenter system console.</summary>
    SystemConsole = 1,
    /// <summary>A desk with an 80s-style monitor and keyboard on it.</summary>
    ComputerConsole = 2,
    /// <summary>A chest. It looks the same on and off.</summary>
    Chest = 3,
    ScragglyTree1 = 4,
    ScragglyTree2 = 5,
    EvergreenTree1 = 6,
    PowerCellDock = 7,
}
