// The cutaway around a player behind the front tiles, for the shaders of whatever is drawn with the front tiles.
// SeeThroughMaterials.cs sets the uniforms.

// The centre of the player, in the world's coordinates.
uniform vec3 cutaway_center;
// The radius of the cutaway, in tiles at the player's depth. At 0, nothing is cut away.
uniform float cutaway_radius = 0.0;

// Returns how much of the front tiles to show at a point, from 0 in the middle of the cutaway to 1 outside it. vertex
// is the point's position in view space. The distance is measured from the line of sight to the player, so that the
// cutaway is a circle around the player on screen, however far in front of the player the point is.
float outside_cutaway(vec3 vertex, mat4 view_matrix) {
    if (cutaway_radius <= 0.0) {
        return 1.0;
    }
    vec3 center = (view_matrix * vec4(cutaway_center, 1.0)).xyz;
    float dist = length(cross(normalize(vertex), center));
    return smoothstep(0.6 * cutaway_radius, cutaway_radius, dist);
}
