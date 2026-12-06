shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

// Draws the shroud's black over the map. MapShroud.cs makes the texture and sets the other uniforms.

// The shroud's alpha, one texel for each tile, as MapShroud.cs makes it.
uniform sampler2D shroud : source_color, filter_linear, repeat_disable;
// The world's size, in tiles. The shroud texture covers exactly the world. The sheet is larger, and is opaque past the
// world's edge.
uniform vec2 world_size;
// The area of the world that the play view shows, in tiles: the corner with the least x and y, then the one with the
// greatest. The player has already seen what is inside it, so the shroud only dims it.
uniform vec4 play_view;
// How far the view is into the map, from 0 to 1.
uniform float map_amount : hint_range(0.0, 1.0) = 1.0;
// The width, in tiles, of the band inside the play view's edge across which the fade begins.
uniform float edge_width = 2.0;

// The greatest opacity, from 0 to 1, that the shroud reaches inside the play view. It is below 1 so that the play view
// never disappears altogether, and so that it reads as only provisionally unshrouded.
const float MAX_PLAY_VIEW_DIMMING = 0.5;

varying vec2 world_xy;

void vertex() {
	world_xy = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xy;
}

void fragment() {
	vec2 centre = 0.5 * (play_view.xy + play_view.zw);
	vec2 half_size = 0.5 * (play_view.zw - play_view.xy);
	vec2 outside = abs(world_xy - centre) - half_size;
	// Negative inside the play view, where the shroud only dims. Outside it, the shroud is always fully opaque, so that
	// opening the map shows nothing that the player has not seen.
	float depth = max(outside.x, outside.y);
	float fade = 1.0 - smoothstep(-edge_width, 0.0, depth);
	// The texture's first row is the top of the world.
	vec2 uv = vec2(world_xy.x / world_size.x, 1.0 - world_xy.y / world_size.y);
	bool in_world = all(greaterThanEqual(uv, vec2(0.0))) && all(lessThanEqual(uv, vec2(1.0)));
	ALBEDO = vec3(0.0);
	ALPHA = in_world ? texture(shroud, uv).a * mix(1.0, clamp(map_amount, 0.0, MAX_PLAY_VIEW_DIMMING), fade) : 1.0;
}
