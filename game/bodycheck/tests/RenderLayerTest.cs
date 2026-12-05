using System;
using System.Linq;
using System.Numerics;

using BodyCheck.Core;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite checks that <see cref="RenderLayer"/> names the same layers as the project's settings.</summary>
[TestSuite]
[RequireGodotRuntime]
public class RenderLayerTest
{
    /// <summary>The number of layers that Godot has for 3D rendering.</summary>
    private const int LayerCount = 20;

    /// <summary>
    /// The settings give each layer's slot, numbered from 1, the name of the <see cref="RenderLayer"/> flag for its bit,
    /// and leave every other slot empty.
    /// </summary>
    [TestCase]
    public void TheSettingsNameTheSameLayers()
    {
        RenderLayer[] layers = [.. Enum.GetValues<RenderLayer>().Where(layer => BitOperations.IsPow2((uint)layer))];
        for (int number = 1; number <= LayerCount; number++)
        {
            string name = ProjectSettings.GetSetting($"layer_names/3d_render/layer_{number}").AsString();
            RenderLayer layer = layers.FirstOrDefault(layer => (uint)layer == 1u << (number - 1));
            AssertString(name).IsEqual(layer == RenderLayer.None ? "" : layer.ToString());
        }
    }
}
