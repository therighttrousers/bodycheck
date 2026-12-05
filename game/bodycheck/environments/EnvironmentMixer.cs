using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.WorldData;
using BodyCheck.Library;

using Godot;

namespace BodyCheck.Environments;

/// <summary>
/// Blends the environments of the rooms near the centre of the play view, so that crossing into a room of another environment changes
/// the look smoothly. It blends in the map's environment as the view goes into the map. Going back undoes a change
/// exactly, because nothing is kept from frame to frame.
/// Each frame, it sets the environment, lights and backdrops to the mix for the play view's centre and the map amount,
/// if the weights have changed.
/// </summary>
/// <remarks>
/// Each environment kind, and the map, has a scene, which contains a <c>WorldEnvironment</c>, a <c>Lighting</c> node and, optionally,
/// a <c>Backdrop</c>. The mixer takes the environment and sky from each scene, and replaces them with one mixed
/// environment. Each scene's background must be a colour, or a sky whose material is a <c>ProceduralSkyMaterial</c>.
/// A colour is mixed as a sky of that colour. The mixed background is always a sky.
/// The mixer scales each light's authored energy by its kind's weight. It sets the transparency of each piece of
/// geometry under <c>Backdrop</c>, such as each <c>BackdropLayer</c>, to one minus the weight. It hides a scene whose
/// weight is zero, so its lights cost nothing.
/// Only floats, colours and vectors blend by weight. Everything else, such as integers and resources, comes from the
/// heaviest environment, so it changes where the weights cross.
/// It puts every light and piece of geometry of every scene on <see cref="RenderLayer.InMap"/>, so that the map draws
/// them while it fades from one environment to another.
/// It keeps mixing while the tree is paused, so that the environment still follows the view.
/// </remarks>
public partial class EnvironmentMixer : Node3D
{
    // The world whose rooms set the mix.
    private readonly World _world;
    // The centre of the play view, which sets the mix.
    private readonly Func<Vector2> _viewCentre;
    // How far the view is into the map, from 0 to 1, which is the map environment's weight.
    private readonly Func<float> _mapAmount;
    // The distinct environment kinds of the world's rooms. Index i of every per-environment array is for _kinds[i], and
    // the one index past them, the last, is for the map's environment.
    private readonly RoomEnvironment[] _kinds;
    // The scene of each environment, added as a child of this node.
    private readonly Node3D[] _scenes;
    // Each kind's lights with the energy they were authored with. Mix scales from this, so the scaling doesn't
    // compound.
    private readonly (Light3D Light, float Energy)[][] _lights;
    // Every GeometryInstance3D under each kind's Backdrop, the root included. Mix sets their transparency.
    private readonly GeometryInstance3D[][] _backdrops;
    // Blends the mixed environment's properties, except its background mode and sky.
    private readonly PropertyMix _environmentMix;
    // Blends the sky of the mixed environment.
    private readonly PropertyMix _skyMix;
    // The weights last applied, so that Mix does nothing when they haven't changed.
    private readonly float[] _weights;
    // Rooms farther than this from a point, measured from their edges, have zero weight there. A room's weight is zero
    // once a point is half its blend beyond the room's edge, so this is half the largest blend.
    private readonly float _reach;

    /// <summary>
    /// Creates a mixer for the environments of the rooms in <paramref name="world"/>. Add the mixer to the scene tree
    /// to start blending.
    /// </summary>
    /// <remarks>
    /// Frees each scene's <c>WorldEnvironment</c>, and moves each scene's <c>Backdrop</c> to the centre of its kind's
    /// rooms, or of all the rooms for the map's. Throws <c>InvalidOperationException</c> if a scene's background is neither a colour nor a sky with a
    /// <c>ProceduralSkyMaterial</c>.
    /// </remarks>
    /// <param name="world">The world whose rooms are mixed. It should have at least one room.</param>
    /// <param name="viewCentre">
    /// The centre of the play view, in the world's 2D coordinates, which sets the rooms' shares of the mix. Supply the
    /// play view's centre even while the camera shows the map, so that zooming out and in doesn't change the shares.
    /// </param>
    /// <param name="mapAmount">
    /// How far the view is into the map, from 0 to 1. The map's environment has this share of the mix, and the rooms'
    /// environments share the rest.
    /// </param>
    public EnvironmentMixer(World world, Func<Vector2> viewCentre, Func<float> mapAmount)
    {
        _world = world;
        _viewCentre = viewCentre;
        _mapAmount = mapAmount;
        // Each kind is loaded once, however many rooms have it.
        _kinds = [.. world.Rooms.Select(room => room.Environment).Distinct()];
        _scenes = [.. _kinds.Select(AssetLibrary.GetEnvironment), AssetLibrary.GetMapEnvironment()];
        _weights = new float[_scenes.Length];
        _reach = world.Rooms.Max(room => room.EnvironmentBlend) / 2;

        var environments = new Godot.Environment[_scenes.Length];
        var skies = new ProceduralSkyMaterial[_scenes.Length];
        _lights = new (Light3D, float)[_scenes.Length][];
        _backdrops = new GeometryInstance3D[_scenes.Length][];
        for (int i = 0; i < _scenes.Length; i++)
        {
            RoomEnvironment? kind = i < _kinds.Length ? _kinds[i] : null;
            Node3D scene = _scenes[i];
            var worldEnvironment = scene.GetNode<WorldEnvironment>("WorldEnvironment");
            environments[i] = worldEnvironment.Environment;
            skies[i] = SkyOf(kind?.ToString() ?? "Map", environments[i]);
            // The mixed environment replaces each scene's own, so the scene's environment is removed and freed here,
            // after its values were read above.
            scene.RemoveChild(worldEnvironment);
            worldEnvironment.Free();
            _lights[i] = [.. Descendants<Light3D>(scene.GetNode("Lighting")).Select(light => (light, light.LightEnergy))];
            // A scene may have a backdrop. It is shifted to the centre of its kind's rooms, so that its layers keep
            // their places when rooms of other environments are added or moved.
            if (scene.GetNodeOrNull("Backdrop") is Node3D backdrop)
            {
                Vector2 anchor = Anchor(world, kind);
                backdrop.Position += new Vector3(anchor.X, anchor.Y, 0);
                _backdrops[i] = [.. Descendants<GeometryInstance3D>(backdrop)];
            }
            else
            {
                _backdrops[i] = [];
            }
            foreach (VisualInstance3D visual in Descendants<VisualInstance3D>(scene))
            {
                visual.Layers = (uint)RenderLayer.InMap;
            }
            // Added after the backdrop moves, because each BackdropLayer reads its global position in _Ready.
            AddChild(scene);
        }

        // The mixed environment and sky are copies of the first kind's, so the kinds' own resources are not changed.
        var sky = (ProceduralSkyMaterial)skies[0].Duplicate();
        var mixed = (Godot.Environment)environments[0].Duplicate();
        // Every environment has a sky after SkyOf, so the background stays Sky. The sky is excluded from the environment's
        // properties, because _skyMix blends it.
        mixed.BackgroundMode = Godot.Environment.BGMode.Sky;
        // The sky changes during a blend. By default, the engine updates the light that a sky casts on surfaces over
        // several frames, which shows as a flash or a late step in brightness. Realtime updates it every frame.
        mixed.Sky = new Sky { SkyMaterial = sky, ProcessMode = Sky.ProcessModeEnum.Realtime };
        _environmentMix = new PropertyMix(mixed, environments, ["background_mode", "sky"]);
        _skyMix = new PropertyMix(sky, skies, []);
        // The kinds' own world environments were removed above, so this is the only one.
        AddChild(new WorldEnvironment { Environment = mixed });
    }

    /// <summary>Keeps mixing while the tree is paused, so that the environment still follows the view.</summary>
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Mix();
    }

    public override void _Process(double delta) => Mix();

    /// <summary>
    /// Applies the mix for the play view's centre and the map amount to the environment, the scenes, their lights and their backdrops. Does
    /// nothing when the weights haven't changed.
    /// </summary>
    private void Mix()
    {
        float map = _mapAmount();
        // The rooms' environments share what the map's leaves.
        float[] weights = [.. Weights(_viewCentre()).Select(weight => weight * (1 - map)), map];
        if (weights.SequenceEqual(_weights))
        {
            return;
        }
        weights.CopyTo(_weights, 0);

        _environmentMix.Apply(_weights);
        _skyMix.Apply(_weights);
        for (int i = 0; i < _scenes.Length; i++)
        {
            // A scene with no weight is hidden, so that nothing in it is drawn.
            _scenes[i].Visible = _weights[i] > 0;
            // Light energy and backdrop transparency fade with the kind's weight.
            foreach ((Light3D light, float energy) in _lights[i])
            {
                light.LightEnergy = energy * _weights[i];
            }
            foreach (GeometryInstance3D layer in _backdrops[i])
            {
                layer.Transparency = 1 - _weights[i];
            }
        }
    }

    /// <summary>
    /// Returns each kind's weight at <paramref name="point"/>, in the order of <see cref="_kinds"/>. Each room near the
    /// point contributes its <see cref="Weight(float, float)"/>, the rooms of one kind add up, and the totals are
    /// scaled to sum to one. A point that no room's blend reaches uses the environment of the nearest room.
    /// </summary>
    /// <param name="point">The point, in the world's 2D coordinates.</param>
    private float[] Weights(Vector2 point)
    {
        var weights = new float[_kinds.Length];
        foreach ((Room room, float distance) in _world.RoomsNear(point, _reach))
        {
            weights[Array.IndexOf(_kinds, room.Environment)] += Weight(distance, room.EnvironmentBlend);
        }
        // Several rooms of one kind add up. Normalising makes the shares sum to one.
        float total = weights.Sum();
        if (total <= 0)
        {
            // No room's blend reaches the point, so the nearest room's environment is used in full.
            Room nearest = _world.RoomsNear(point, float.PositiveInfinity).MinBy(near => near.Distance).Room;
            weights[Array.IndexOf(_kinds, nearest.Environment)] = 1;
            return weights;
        }
        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] /= total;
        }
        return weights;
    }

    /// <summary>
    /// Returns a room's weight at a signed distance from the room's edge, which is negative inside the room and
    /// positive outside. The weight is 1 at half of <paramref name="blend"/>, the room's
    /// <see cref="Room.EnvironmentBlend"/>, inside the edge, and 0 at half of it outside, changing linearly between.
    /// Every room weighs 0.5 on its edge, whatever its blend, so two rooms that meet weigh a half each on the edge
    /// between them. With no blend, the weight steps at the edge.
    /// </summary>
    private static float Weight(float distance, float blend) =>
        blend > 0 ? Mathf.Clamp(0.5f - distance / blend, 0, 1) : distance < 0 ? 1 : distance > 0 ? 0 : 0.5f;

    /// <summary>
    /// Returns a sky material that stands for <paramref name="environment"/>, so that every kind has a sky to mix. For
    /// a sky background, returns the environment's own <c>ProceduralSkyMaterial</c>, the same instance, not a copy. For
    /// a colour background, returns a new sky of that colour.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown for any other background, including a sky with no <c>ProceduralSkyMaterial</c>.
    /// </exception>
    /// <param name="name">The name of the environment, used in the error message.</param>
    /// <param name="environment">The environment whose background is read.</param>
    private static ProceduralSkyMaterial SkyOf(string name, Godot.Environment environment)
    {
        switch (environment.BackgroundMode)
        {
            case Godot.Environment.BGMode.Sky when environment.Sky?.SkyMaterial is ProceduralSkyMaterial sky:
                return sky;
            case Godot.Environment.BGMode.Color:
                Color color = environment.BackgroundColor;
                return new ProceduralSkyMaterial
                {
                    SkyTopColor = color,
                    SkyHorizonColor = color,
                    GroundBottomColor = color,
                    GroundHorizonColor = color,
                    SkyEnergyMultiplier = environment.BackgroundEnergyMultiplier,
                    GroundEnergyMultiplier = environment.BackgroundEnergyMultiplier,
                };
            default:
                throw new InvalidOperationException(
                    $"The {name} environment's background is neither a colour nor a {nameof(ProceduralSkyMaterial)}.");
        }
    }

    /// <summary>
    /// Returns the centre of the box that contains all the rooms of <paramref name="kind"/>, which needs at least one
    /// room of that kind, or all the rooms if <paramref name="kind"/> is null. A kind's backdrop moves to this centre,
    /// so that its layers keep their places when rooms of other environments are added or moved.
    /// </summary>
    private static Vector2 Anchor(World world, RoomEnvironment? kind)
    {
        Room[] rooms = [.. world.Rooms.Where(room => kind is null || room.Environment == kind)];
        Vector2 low = new(rooms.Min(room => room.Origin.X), rooms.Min(room => room.Origin.Y));
        Vector2 high = new(rooms.Max(room => room.Origin.X + room.Size.X), rooms.Max(room => room.Origin.Y + room.Size.Y));
        return (low + high) / 2;
    }

    /// <summary>
    /// Yields <paramref name="node"/> if it is a <typeparamref name="T"/>, then each of its descendants of that type,
    /// in depth-first order.
    /// </summary>
    private static IEnumerable<T> Descendants<T>(Node node) where T : Node
    {
        if (node is T found)
        {
            yield return found;
        }
        foreach (T child in node.GetChildren().SelectMany(Descendants<T>))
        {
            yield return child;
        }
    }

    /// <summary>
    /// Sets the properties of a target object to blends of the same properties of several source objects, weighted by
    /// their weights. Floats, colours and vectors are blended. Other values come from the heaviest source.
    /// </summary>
    /// <remarks>
    /// The target and sources are objects of one class. Only the properties that differ between the sources, when the
    /// mix is constructed, are mixed. The target keeps its own value for every other property. Only storage properties
    /// are mixed. Properties whose names start with <c>resource_</c>, the script, and excluded names are skipped.
    /// </remarks>
    private sealed class PropertyMix
    {
        private readonly GodotObject _target;
        private readonly GodotObject[] _sources;
        private readonly StringName[] _properties;

        /// <summary>
        /// Receives the object to set, the sources to blend, and the names of properties to leave out.
        /// </summary>
        /// <param name="target">The object whose properties are set. Its properties should match the sources'.</param>
        /// <param name="sources">
        /// The objects whose values are blended, one per kind, in the same order as the weights.
        /// </param>
        /// <param name="excluded">The names of properties that are not mixed.</param>
        public PropertyMix(GodotObject target, IReadOnlyList<GodotObject> sources, IReadOnlyList<string> excluded)
        {
            _target = target;
            _sources = [.. sources];
            // Keep only the properties that differ between sources. The others are the same in every kind, so they need
            // no blending. A property differs when some source's value isn't the same as the first source's.
            _properties =
            [
                .. target.GetPropertyList()
                    .Where(property => ((PropertyUsageFlags)property["usage"].AsInt64()).HasFlag(PropertyUsageFlags.Storage))
                    .Select(property => property["name"].AsString())
                    .Where(name => !name.StartsWith("resource_") && name != "script" && !excluded.Contains(name))
                    .Where(name => _sources.Skip(1).Any(source => !Same(source.Get(name), _sources[0].Get(name))))
                    .Select(name => new StringName(name))
            ];
        }

        /// <summary>
        /// Sets each mixed property on the target to the blend of the sources' values. Floats, colours and vectors are
        /// blended by weight. Other values, such as integers, come from the heaviest source, so they change where the
        /// weights cross rather than blending. On a tie, the first of the tied sources is the heaviest.
        /// </summary>
        /// <param name="weights">The weight of each source, in the same order as the sources. They should sum to one,
        /// so the blend is an average.</param>
        public void Apply(IReadOnlyList<float> weights)
        {
            // The heaviest source gives the type of the value. For types that cannot be blended, it also gives the
            // value.
            int heaviest = Enumerable.Range(0, weights.Count).MaxBy(i => weights[i]);
            foreach (StringName property in _properties)
            {
                Variant[] values = [.. _sources.Select(source => source.Get(property))];
                _target.Set(property, values[heaviest].VariantType switch
                {
                    Variant.Type.Float => values.Select((value, i) => value.AsDouble() * weights[i]).Sum(),
                    Variant.Type.Color =>
                        values.Select((value, i) => value.AsColor() * weights[i]).Aggregate((a, b) => a + b),
                    Variant.Type.Vector2 =>
                        values.Select((value, i) => value.AsVector2() * weights[i]).Aggregate((a, b) => a + b),
                    Variant.Type.Vector3 =>
                        values.Select((value, i) => value.AsVector3() * weights[i]).Aggregate((a, b) => a + b),
                    Variant.Type.Vector4 =>
                        values.Select((value, i) => value.AsVector4() * weights[i]).Aggregate((a, b) => a + b),
                    _ => values[heaviest],
                });
            }
        }

        /// <summary>
        /// Returns whether two values have the same type and equal values. Objects, such as resources, are the same
        /// only when they are the same object.
        /// </summary>
        private static bool Same(Variant a, Variant b) => a.VariantType == b.VariantType && Equals(a.Obj, b.Obj);
    }
}
