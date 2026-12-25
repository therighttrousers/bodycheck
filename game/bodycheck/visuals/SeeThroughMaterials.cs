using System.Collections.Generic;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The materials of the front tiles. Each surface has two: its own, and one that looks the same and that
/// <see cref="SeeThrough"/> can cut away around the player. The second costs more GPU time, so set
/// <see cref="CanCutAway"/> only while something is cut away.
/// </summary>
/// <remarks>
/// The settings of the materials must be ones that the shader has: albedo, metallic, specular, roughness and a normal
/// map, with textures whose filter is nearest with mipmaps. Others, such as emission, are lost while
/// <see cref="CanCutAway"/> is true.
/// </remarks>
public sealed class SeeThroughMaterials : TileMaterials
{
    private static readonly StringName Albedo = "albedo", AlbedoTexture = "albedo_texture", Metallic = "metallic",
        Specular = "specular", Roughness = "roughness", NormalTexture = "normal_texture", NormalScale = "normal_scale";

    private readonly List<(Mesh Mesh, int Surface, BaseMaterial3D Whole, ShaderMaterial CutAway)> _surfaces = [];

    /// <summary>
    /// Whether the meshes from <see cref="TileMaterials.Copy"/> have the materials that can be cut away. It applies to every one of
    /// them, wherever it is drawn. It starts false.
    /// </summary>
    public bool CanCutAway
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            foreach (var surface in _surfaces)
            {
                Apply(surface);
            }
        }
    }

    protected override void OnCopied(Mesh mesh, int surface, BaseMaterial3D material)
    {
        _surfaces.Add((mesh, surface, material, CreateCutAway(material)));
        Apply(_surfaces[^1]);
    }

    protected override void OnDarkened()
    {
        foreach (var (_, _, whole, cutAway) in _surfaces)
        {
            cutAway.SetShaderParameter(Albedo, whole.AlbedoColor);
            ((ShaderMaterial)cutAway.NextPass).SetShaderParameter(Albedo, whole.AlbedoColor);
        }
    }

    private void Apply((Mesh Mesh, int Surface, BaseMaterial3D Whole, ShaderMaterial CutAway) surface) =>
        surface.Mesh.SurfaceSetMaterial(surface.Surface, CanCutAway ? surface.CutAway : surface.Whole);

    /// <summary>Returns a material that looks like <paramref name="source"/> and can be cut away.</summary>
    private static ShaderMaterial CreateCutAway(BaseMaterial3D source)
    {
        ShaderMaterial material = Create(source, "res://bodycheck/visuals/front_tile.gdshader");
        material.NextPass = Create(source, "res://bodycheck/visuals/front_tile_blended.gdshader");
        return material;
    }

    private static ShaderMaterial Create(BaseMaterial3D source, string shaderPath)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) };
        material.SetShaderParameter(Albedo, source.AlbedoColor);
        material.SetShaderParameter(Metallic, source.Metallic);
        material.SetShaderParameter(Specular, source.MetallicSpecular);
        material.SetShaderParameter(Roughness, source.Roughness);
        // A missing texture leaves the shader's default, which is white, or a flat normal.
        if (source.AlbedoTexture is Texture2D albedo)
        {
            material.SetShaderParameter(AlbedoTexture, albedo);
        }
        if (source.NormalEnabled && source.NormalTexture is Texture2D normal)
        {
            material.SetShaderParameter(NormalTexture, normal);
            material.SetShaderParameter(NormalScale, source.NormalScale);
        }
        return material;
    }
}
