// Draws one of the two passes of a front tile that can be cut away around a player behind it. The pass that defines
// BLENDED draws the cut away part, and the other draws the rest. SeeThroughMaterials.cs sets the uniforms.

// The surface, with the settings of a StandardMaterial3D that the tiles use.
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, hint_default_white, filter_nearest_mipmap, repeat_enable;
uniform float metallic = 0.0;
uniform float specular = 0.5;
uniform float roughness = 1.0;
uniform sampler2D normal_texture : hint_roughness_normal, filter_nearest_mipmap, repeat_enable;
uniform float normal_scale = 1.0;

// The centre of the player, in the world's coordinates.
uniform vec3 cutaway_center;
// The radius of the cutaway, in tiles at the player's depth. It must be positive.
uniform float cutaway_radius = 1.0;

// The opacity of a tile in the middle of the cutaway. It is above 0, so that the user can see that a tile is there.
const float CUTAWAY_LEAST = 0.12;

// Returns the tile's opacity at a fragment, from 0 to 1. vertex is the fragment's position in view space. The
// distance is measured from the line of sight to the player, so that the cutaway is a circle around the player on
// screen, however far in front of the player the tile is.
float amount_shown(vec3 vertex, mat4 view_matrix) {
    vec3 center = (view_matrix * vec4(cutaway_center, 1.0)).xyz;
    float dist = length(cross(normalize(vertex), center));
    return mix(CUTAWAY_LEAST, 1.0, smoothstep(0.6 * cutaway_radius, cutaway_radius, dist));
}

void fragment() {
    float amount = amount_shown(VERTEX, VIEW_MATRIX);
#ifdef BLENDED
    if (amount >= 1.0) {
        discard;
    }
    ALPHA = amount;
#else
    // The cut away part still casts shadows, so that the light behind the tiles doesn't change as the cutaway opens.
    if (!IN_SHADOW_PASS && amount < 1.0) {
        discard;
    }
#endif
    ALBEDO = albedo.rgb * texture(albedo_texture, UV).rgb;
    METALLIC = metallic;
    SPECULAR = specular;
    ROUGHNESS = roughness;
    NORMAL_MAP = texture(normal_texture, UV).rgb;
    NORMAL_MAP_DEPTH = normal_scale;
}
