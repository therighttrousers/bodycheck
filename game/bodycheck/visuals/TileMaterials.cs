using System.Collections.Generic;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The materials of a layer of tiles, which can be darkened while they are drawn. Draw the tiles with meshes from
/// <see cref="Copy"/>.
/// </summary>
public class TileMaterials
{
    private readonly List<(BaseMaterial3D Material, Color Albedo)> _materials = [];

    /// <summary>
    /// How much the meshes from <see cref="Copy"/> are darkened, from 0 for none to 1 for black. It applies to every
    /// one of them, wherever it is drawn. It starts at 0.
    /// </summary>
    public float Darkening
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            foreach (var (material, albedo) in _materials)
            {
                material.AlbedoColor = albedo.Darkened(value);
            }
            OnDarkened();
        }
    }

    /// <summary>
    /// Returns a copy of <paramref name="mesh"/> whose <see cref="BaseMaterial3D"/> surfaces have materials of their
    /// own, which follow <see cref="Darkening"/>. Other surfaces are copied as they are.
    /// </summary>
    public virtual Mesh Copy(Mesh mesh) => AssetLibrary.WithMaterials(mesh, material =>
    {
        _materials.Add((material, material.AlbedoColor));
        material.AlbedoColor = material.AlbedoColor.Darkened(Darkening);
    });

    /// <summary>Called after <see cref="Darkening"/> has changed the albedo colours of the materials.</summary>
    protected virtual void OnDarkened() { }
}
