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
    /// How much the meshes from <see cref="Copy"/> are darkened, from 0 for none to 1 for black. It applies to every one
    /// of them, wherever it is drawn. It starts at 0.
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
    public Mesh Copy(Mesh mesh)
    {
        var copy = (Mesh)mesh.Duplicate();
        for (int i = 0; i < copy.GetSurfaceCount(); i++)
        {
            if (copy.SurfaceGetMaterial(i) is BaseMaterial3D source)
            {
                var material = (BaseMaterial3D)source.Duplicate();
                _materials.Add((material, source.AlbedoColor));
                material.AlbedoColor = source.AlbedoColor.Darkened(Darkening);
                copy.SurfaceSetMaterial(i, material);
                OnCopied(copy, i, material);
            }
        }
        return copy;
    }

    /// <summary>Called after a surface of a new copy is given its material.</summary>
    protected virtual void OnCopied(Mesh mesh, int surface, BaseMaterial3D material) { }

    /// <summary>Called after <see cref="Darkening"/> has changed the albedo colours of the materials.</summary>
    protected virtual void OnDarkened() { }
}
