using System.Collections.Generic;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The materials of a layer of tiles and of what grows on them, which can be darkened while they are drawn. Draw the
/// layer with meshes from <see cref="Copy"/>.
/// </summary>
/// <remarks>
/// The shader of a <see cref="ShaderMaterial"/> must darken itself by its uniform <c>darkening</c>, which gets the
/// value of <see cref="Darkening"/>.
/// </remarks>
public class TileMaterials
{
    private static readonly StringName DarkeningUniform = "darkening";

    private readonly List<(BaseMaterial3D Material, Color Albedo)> _materials = [];

    /// <summary>The materials with shaders of their own, of every mesh from <see cref="Copy"/>.</summary>
    protected List<ShaderMaterial> ShaderMaterials { get; } = [];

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
            foreach (ShaderMaterial material in ShaderMaterials)
            {
                material.SetShaderParameter(DarkeningUniform, value);
            }
            OnDarkened();
        }
    }

    /// <summary>
    /// Returns a copy of <paramref name="mesh"/> whose surfaces have materials of their own, which follow
    /// <see cref="Darkening"/>.
    /// </summary>
    public virtual Mesh Copy(Mesh mesh) => AssetLibrary.WithMaterials<Material>(mesh, material =>
    {
        switch (material)
        {
            case BaseMaterial3D standard:
                _materials.Add((standard, standard.AlbedoColor));
                standard.AlbedoColor = standard.AlbedoColor.Darkened(Darkening);
                break;
            case ShaderMaterial shader:
                ShaderMaterials.Add(shader);
                shader.SetShaderParameter(DarkeningUniform, Darkening);
                break;
        }
    });

    /// <summary>Called after <see cref="Darkening"/> has changed the albedo colours of the materials.</summary>
    protected virtual void OnDarkened() { }
}
