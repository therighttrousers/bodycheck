shader_type spatial;

// Draws a repeating texture that scrolls and glows, blended by its alpha over what is behind it. It is for the text on
// a console's screen.

#include "res://bodycheck/look/game_time.gdshaderinc"

uniform sampler2D albedo_texture : source_color, repeat_enable, filter_nearest;
// The speed of the scrolling, in textures per second.
uniform vec2 scroll_speed = vec2(0, 1);
uniform float emission_energy = 2.0;

void fragment() {
    vec2 tex_size = vec2(textureSize(albedo_texture, 0));
    // March one pixel at a time by rounding the scroll distance.
    vec2 offset = round(scroll_speed * game_time_or_real() * tex_size) / tex_size;
    vec4 color = texture(albedo_texture, fract(UV + offset));
    ALBEDO = color.rgb;
    ALPHA = color.a;
    EMISSION = color.rgb * emission_energy;
}
