// Draws blades of grass that sway in the wind. Give it to a flat blade, one unit wide and one tall, with its root at
// the origin and its UVs' V at 1 at the root, such as a QuadMesh. Each instance's transform sets its blade's place,
// facing and size.
//
// The wind is a slow sway, different for each blade, and gusts that travel over the ground. The idea is from
// "Procedural Wind Grass" by longnightpress, under the MIT License:
// https://godotshaders.com/shader/procedural-wind-grass-vertex-sway-gust-waves/
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, specular_disabled;

#include "res://bodycheck/look/game_time.gdshaderinc"
#include "res://bodycheck/visuals/cutaway.gdshaderinc"

group_uniforms color;
uniform vec3 root_color : source_color = vec3(0.03, 0.17, 0.09);
uniform vec3 tip_color : source_color = vec3(0.36, 0.76, 0.36);
// The tip color of the driest blades.
uniform vec3 dry_color : source_color = vec3(0.84, 0.78, 0.36);
// The part of the blades that are at least half dry.
uniform float dryness : hint_range(0.0, 1.0) = 0.25;
// How much of the light from behind a blade shines through it.
uniform float translucency : hint_range(0.0, 1.0) = 0.5;

group_uniforms shape;
// The width of the tip, as a fraction of the root's.
uniform float tip_width : hint_range(0.0, 1.0) = 0.3;
// The most that a blade's tip leans to either side in still air, as a fraction of its height.
uniform float droop : hint_range(0.0, 1.0) = 0.25;

group_uniforms wind;
// The direction that the gusts travel in, along the world's X and Z.
uniform vec2 wind_direction = vec2(1.0, 0.3);
// How far the sway and the gusts move a blade's tip, as fractions of its height.
uniform float sway_strength : hint_range(0.0, 1.0) = 0.1;
uniform float gust_strength : hint_range(0.0, 1.0) = 0.25;
// Sways per second.
uniform float sway_rate = 0.25;
// The distance between gusts, in tiles, and their speed, in tiles per second.
uniform float gust_spacing = 14.0;
uniform float gust_speed = 3.0;
group_uniforms;

// How much the blades are darkened, from 0 for none to 1 for black. TileMaterials.cs sets it.
uniform float darkening = 0.0;

varying float height;
varying flat vec3 blade_tip_color;

// Returns a number from 0 to 1 that looks random, and is the same for the same point.
float hash(vec2 point) {
    vec3 p = fract(vec3(point.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}

void vertex() {
    height = 1.0 - UV.y;
    vec3 root = MODEL_MATRIX[3].xyz;
    vec3 across = MODEL_MATRIX[0].xyz;
    float blade_height = length(MODEL_MATRIX[1].xyz);
    float random = hash(root.xz * 57.0);
    float random_2 = hash(root.zx * 91.0 + 7.0);

    vec2 direction = normalize(wind_direction);
    float along = dot(root.xz, direction);
    float time = game_time_or_real();
    float phase = TAU * (time * sway_rate + random);
    // The second wave's rate is no simple multiple of the first's, so that the sway doesn't visibly repeat.
    float sway = 0.7 * sin(phase) + 0.3 * sin(phase * 2.37);
    // The slower wave makes some gusts weaker than others.
    float gust_phase = TAU * (along - time * gust_speed) / gust_spacing;
    float gust = 0.5 + 0.5 * sin(gust_phase + 0.6 * random);
    gust *= gust * (0.65 + 0.35 * sin(gust_phase * 0.29));

    // Squared, so that the root stays still and the blade curves.
    float curve = height * height * blade_height;
    vec2 bend = direction * (sway * sway_strength + gust * gust_strength) * curve;
    bend.x += (random_2 * 2.0 - 1.0) * droop * curve;

    VERTEX -= across * (UV.x - 0.5) * height * (1.0 - tip_width);
    VERTEX.xz += bend;
    // A bent blade is lower, by about this much, so that it doesn't seem to stretch.
    VERTEX.y -= 0.5 * dot(bend, bend) / blade_height;

    // The blades shrink into the tiles where the tiles are cut away.
    float shown = outside_cutaway((VIEW_MATRIX * vec4(root, 1.0)).xyz, VIEW_MATRIX);
    VERTEX = mix(root, VERTEX, shown);

    float dry = smoothstep(0.7, 1.3, random_2 + dryness);
    blade_tip_color = mix(tip_color, dry_color, dry);
}

void fragment() {
    // Both sides of every blade are lit as the ground is, so that the blades don't glitter as they turn.
    NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.5, 0.0)).xyz);
    vec3 color = mix(root_color, blade_tip_color, pow(height, 1.4));
    // The tiles are darkened in sRGB, and this color is linear.
    color *= pow(1.0 - darkening, 2.2);
    ALBEDO = color;
    BACKLIGHT = color * translucency * height;
    ROUGHNESS = 1.0;
}
