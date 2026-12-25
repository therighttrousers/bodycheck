shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;

// The second pass of a front tile, which draws the cut away part. The rest of the tile is drawn
// by front_tile.gdshader, because a see-through material doesn't get the environment's ambient occlusion and
// reflections.

#include "see_through.gdshaderinc"
#include "front_tile_surface.gdshaderinc"

void fragment() {
    float amount = see_through_amount(VERTEX, VIEW_MATRIX);
    if (amount >= 1.0) {
        discard;
    }
    ALBEDO = albedo.rgb * texture(albedo_texture, UV).rgb;
    METALLIC = metallic;
    SPECULAR = specular;
    ROUGHNESS = roughness;
    NORMAL_MAP = texture(normal_texture, UV).rgb;
    NORMAL_MAP_DEPTH = normal_scale;
    ALPHA = amount;
}
