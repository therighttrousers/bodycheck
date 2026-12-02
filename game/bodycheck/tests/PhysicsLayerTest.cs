using System;
using System.Linq;
using System.Numerics;

using BodyCheck.Core;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>
/// The suite checks that <see cref="PhysicsLayer"/> names the same layers as the project's settings: each one-bit layer
/// has a name in the settings, the same as its own, and each name in the settings has a layer.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PhysicsLayerTest
{
    /// <summary>The number of layers that Godot has for 3D physics.</summary>
    private const int LayerCount = 32;

    /// <summary>
    /// The name that the project settings give a 3D physics layer. The layer is numbered from 1, as the editor numbers
    /// them.
    /// </summary>
    private static string SettingsName(int layer) =>
        ProjectSettings.GetSetting($"layer_names/3d_physics/layer_{layer}").AsString();

    /// <summary>
    /// Each single-bit flag of <see cref="PhysicsLayer"/> is named in the settings, in the slot for its bit. The name
    /// must be the flag's own name. So the editor names the layers that the code uses.
    /// </summary>
    [TestCase]
    public void EachLayerIsNamedInTheSettings()
    {
        foreach (PhysicsLayer layer in Enum.GetValues<PhysicsLayer>().Where(layer => BitOperations.IsPow2((uint)layer)))
        {
            int number = BitOperations.TrailingZeroCount((uint)layer) + 1;
            AssertString(SettingsName(number)).IsEqual(layer.ToString());
        }
    }

    /// <summary>
    /// Each name in the settings is a <see cref="PhysicsLayer"/> flag with the bit for its slot. So the settings name
    /// no layer that the code lacks.
    /// </summary>
    [TestCase]
    public void EachNameInTheSettingsIsALayer()
    {
        for (int number = 1; number <= LayerCount; number++)
        {
            string name = SettingsName(number);
            // An empty name is a layer that is not used.
            if (name.Length == 0)
            {
                continue;
            }
            AssertBool(Enum.TryParse(name, out PhysicsLayer layer)).IsTrue();
            AssertThat((uint)layer).IsEqual(1u << (number - 1));
        }
    }
}
