// The surface of a front tile, with the settings of a StandardMaterial3D that the tiles use. SeeThroughMaterials.cs
// copies them.

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, hint_default_white, filter_nearest_mipmap, repeat_enable;
uniform float metallic = 0.0;
uniform float specular = 0.5;
uniform float roughness = 1.0;
uniform sampler2D normal_texture : hint_roughness_normal, filter_nearest_mipmap, repeat_enable;
uniform float normal_scale = 1.0;
