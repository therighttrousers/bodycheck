using System;
using System.Collections.Generic;

using Godot;

namespace BodyCheck.Visuals;

/// <summary>
/// The materials of the front tiles. Each surface has two: its own, and one that looks the same and that
/// <see cref="SeeThrough"/> can cut away around the player. The second costs more GPU time, so the surfaces
/// have it only while something is cut away.
/// </summary>
/// <remarks>
/// The settings of the materials must be ones that the shader has: albedo, metallic, specular, roughness and a normal
/// map, with textures whose filter is nearest with mipmaps. Others, such as emission, are lost while
/// the tiles are cut away.
/// </remarks>
public sealed class SeeThroughMaterials : TileMaterials
{
    private static readonly StringName Albedo = "albedo", AlbedoTexture = "albedo_texture", Metallic = "metallic",
        Specular = "specular", Roughness = "roughness", NormalTexture = "normal_texture", NormalScale = "normal_scale",
        CutawayCenter = "cutaway_center", CutawayRadius = "cutaway_radius";

    private readonly List<(Mesh Mesh, int Surface, BaseMaterial3D Whole, ShaderMaterial CutAway)> _surfaces = [];

    private bool _isCutAway;

    /// <summary>
    /// Cuts away the meshes from <see cref="Copy"/> around the line of sight to <paramref name="center"/>, a global
    /// position. It applies to every one of them, wherever it is drawn, until the next call.
    /// </summary>
    /// <param name="center">The centre of the area that is cut away.</param>
    /// <param name="radius">
    /// The radius of the area, in tiles at the depth of the centre. At 0, nothing is cut
    /// away.
    /// </param>
    public void CutAway(Vector3 center, float radius)
    {
        bool isCutAway = radius > 0;
        if (isCutAway)
        {
            SetOnCutAways(CutawayCenter, _ => center);
            SetOnCutAways(CutawayRadius, _ => radius);
        }
        if (isCutAway != _isCutAway)
        {
            _isCutAway = isCutAway;
            _surfaces.ForEach(Apply);
        }
    }

    public override Mesh Copy(Mesh mesh)
    {
        Mesh copy = base.Copy(mesh);
        for (int i = 0; i < copy.GetSurfaceCount(); i++)
        {
            if (copy.SurfaceGetMaterial(i) is BaseMaterial3D material)
            {
                _surfaces.Add((copy, i, material, CreateCutAway(material)));
                Apply(_surfaces[^1]);
            }
        }
        return copy;
    }

    protected override void OnDarkened() => SetOnCutAways(Albedo, whole => whole.AlbedoColor);

    /// <summary>
    /// Sets a uniform of both passes of every material that can be cut away, to a value that can depend on the
    /// surface's own material.
    /// </summary>
    private void SetOnCutAways(StringName uniform, Func<BaseMaterial3D, Variant> value)
    {
        foreach (var (_, _, whole, cutAway) in _surfaces)
        {
            cutAway.SetShaderParameter(uniform, value(whole));
            ((ShaderMaterial)cutAway.NextPass).SetShaderParameter(uniform, value(whole));
        }
    }

    private void Apply((Mesh Mesh, int Surface, BaseMaterial3D Whole, ShaderMaterial CutAway) surface) =>
        surface.Mesh.SurfaceSetMaterial(surface.Surface, _isCutAway ? surface.CutAway : surface.Whole);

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
