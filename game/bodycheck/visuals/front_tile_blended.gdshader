shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;

// The second pass of a front tile, which draws the cut away part. The rest of the tile is drawn by front_tile.gdshader,
// because the environment's ambient occlusion and reflections don't apply to a transparent material.

#define BLENDED
#include "front_tile.gdshaderinc"
