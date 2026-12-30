shader_type canvas_item;

// Draws the screen as seen through a transparent sheet that has been plucked, so that waves run through it and bend the
// light, and their crests shine. SpaceWarp.cs sets the uniforms. Lengths are in pixels.

// This must match SpaceWarp.MaxPlucks.
const int MAX_PLUCKS = 8;

// The image drawn to the screen so far, which this pass warps.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_nearest;

uniform int pluck_count;
// The two ends of the line where each pluck pinched the sheet, in xy and zw.
uniform vec4 plucks[MAX_PLUCKS];
// Each pluck's waves: how far they have travelled in x, their width in y, how far they shift the image in z, and how
// much light their crests add in w.
uniform vec4 waves[MAX_PLUCKS];

// Returns the shift at a distance from the middle of a bump in the sheet with a Gaussian profile. The sheet shifts the
// image in proportion to its slope, which is greatest, and returned as 1, at a distance of the bump's width.
float bump_shift(float dist, float width) {
    float x = dist / width;
    return x * exp(0.5 - 0.5 * x * x);
}

// Returns the light at a distance from the crest of a bump, from 0 to 1. The lit part is half as wide as the bump, so
// that it reads as a line along the crest.
float crest_light(float dist, float width) {
    float x = dist / (0.5 * width);
    return exp(-0.5 * x * x);
}

// Returns how far a wave from a pinched line has travelled when it reaches a point. The line is centered on the origin
// and runs along x, and half_length is half its length. The wave starts as the line and is an ellipse from then on. Its
// half-axes, half_length + r and r after a distance r, both grow at the speed of the wave.
float ellipse_distance(vec2 point, float half_length) {
    // The distance r solves (x / (half_length + r))^2 + (y / r)^2 = 1. It has no simple formula, so this takes one
    // step of Newton's method on 1 / sqrt(sum), from the distance that a wave shaped like a box would have travelled.
    // That is close enough: the wave bulges by a pixel or two at 320x240, between its ends and its sides. A second step
    // would remove nearly all of the bulge.
    vec2 p = abs(point);
    float r = max(max(p.y, p.x - half_length), 1e-3);
    vec2 axes = vec2(half_length + r, r);
    vec2 q = p / axes;
    float sum = dot(q, q);
    float slope = dot(q * q, 1.0 / axes);
    return r + (1.0 - inversesqrt(sum)) * sum * sqrt(sum) / max(slope, 1e-6);
}

void fragment() {
    vec2 pixel = FRAGCOORD.xy;
    vec2 shift = vec2(0.0);
    float light = 0.0;
    for (int i = 0; i < pluck_count; i++) {
        vec2 half_line = 0.5 * (plucks[i].zw - plucks[i].xy);
        float half_length = length(half_line);
        // A line whose ends are the same is a point, whose waves are circles, so any axis suits it.
        vec2 axis = half_length > 1e-3 ? half_line / half_length : vec2(1.0, 0.0);
        vec2 normal = vec2(-axis.y, axis.x);
        // The pixel's place relative to the line's center, along the line and across it.
        vec2 from_center = pixel - 0.5 * (plucks[i].xy + plucks[i].zw);
        vec2 point = vec2(dot(from_center, axis), dot(from_center, normal));
        float dist = ellipse_distance(point, half_length);
        // The direction that the wave travels in at the pixel, which is at right angles to the ellipse there.
        vec2 axes = vec2(half_length + dist, dist);
        vec2 outward = normalize(point / (axes * axes) + vec2(0.0, 1e-9));
        // A string that is pinched and let go splits into two waves, each half as high, that run opposite ways.
        float travelled = waves[i].x;
        float width = waves[i].y;
        float bumps = 0.5 * (bump_shift(dist - travelled, width) + bump_shift(dist + travelled, width));
        // Showing what is farther from the line draws the image in toward it.
        shift += waves[i].z * bumps * (outward.x * axis + outward.y * normal);
        light += waves[i].w * 0.5 * (crest_light(dist - travelled, width) + crest_light(dist + travelled, width));
    }
    // The light is added, so that the crests show on a black background too.
    COLOR = vec4(textureLod(screen, SCREEN_UV + shift * SCREEN_PIXEL_SIZE, 0.0).rgb + light, 1.0);
}
