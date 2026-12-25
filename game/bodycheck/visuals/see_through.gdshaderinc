// How the front tiles are cut away around a player behind them. SeeThrough.cs sets the global uniforms, which
// project.godot declares.

// The centre of the player, in the world's coordinates.
global uniform vec3 see_through_center;
// The radius of the cutaway, in tiles at the player's depth. Zero means no cutaway.
global uniform float see_through_radius;

// How much of a tile is left in the middle of the cutaway, so that the player can tell that a tile is there.
const float SEE_THROUGH_LEAST = 0.12;

// Returns how much of the tile to show at a fragment, from 0 to 1. vertex is the fragment's position in view space. The
// distance is measured from the line of sight to the player, so that the cutaway is a circle around the player on
// screen, however far in front of the player the tile is.
float see_through_amount(vec3 vertex, mat4 view_matrix) {
    if (see_through_radius <= 0.0) {
        return 1.0;
    }
    vec3 center = (view_matrix * vec4(see_through_center, 1.0)).xyz;
    float dist = length(cross(normalize(vertex), center));
    return mix(SEE_THROUGH_LEAST, 1.0, smoothstep(0.6 * see_through_radius, see_through_radius, dist));
}
