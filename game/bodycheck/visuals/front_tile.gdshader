shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// Draws a front tile as its StandardMaterial3D would, except where the tile is cut away around a player behind it. There,
// front_tile_blended.gdshader draws it. SeeThroughMaterials.cs uses this shader only while there is a cutaway, because a
// shader that can discard costs more GPU time even where it doesn't.

#include "front_tile.gdshaderinc"
