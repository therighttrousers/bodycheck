shader_type spatial;

// Draws a repeating texture that scrolls, added to what is behind it. It is for the text on a console's screen.

uniform sampler2D albedo_texture : source_color, repeat_enable, filter_nearest;
render_mode blend_add;
// The speed of the scrolling, in textures per second.
uniform vec2 scroll_speed = vec2(0, 0.1);

void fragment() {
    vec2 uv = fract(UV + (scroll_speed * TIME));
    ALBEDO = texture(albedo_texture, uv).rgb;
}
