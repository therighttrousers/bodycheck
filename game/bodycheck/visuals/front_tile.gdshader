shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// Draws a front tile as its StandardMaterial3D would, except where the tile is cut away around a player behind it. There,
// front_tile_blended.gdshader draws it. SeeThroughMaterials.cs uses this shader only while there is a cutaway, because a
// shader that can discard costs more GPU time even where it doesn't.

#include "see_through.gdshaderinc"
#include "front_tile_surface.gdshaderinc"

void fragment() {
    // The tiles still cast whole shadows, so the light behind them doesn't change as they are cut away.
    if (!IN_SHADOW_PASS && see_through_amount(VERTEX, VIEW_MATRIX) < 1.0) {
        discard;
    }
    ALBEDO = albedo.rgb * texture(albedo_texture, UV).rgb;
    METALLIC = metallic;
    SPECULAR = specular;
    ROUGHNESS = roughness;
    NORMAL_MAP = texture(normal_texture, UV).rgb;
    NORMAL_MAP_DEPTH = normal_scale;
}
