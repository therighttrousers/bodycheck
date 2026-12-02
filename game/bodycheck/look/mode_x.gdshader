shader_type canvas_item;

// Snaps each pixel to the nearest colour of the palette, in Oklab, with optional ordered dithering. Palette.cs makes
// the palette textures, and ColorPass.cs sets the uniforms. The Oklab conversion here must match Palette.LinearToOklab.

// The image drawn to the screen so far, which this pass recolours.
uniform sampler2D screen : hint_screen_texture, filter_nearest;
uniform bool dither = true;

// The palette in sRGB, as Palette.CreateImage makes it. Nearest filtering keeps each colour exact.
uniform sampler2D palette : filter_nearest;
// The palette in Oklab, as Palette.ToOklab makes it. The nearest colour is found in this texture.
uniform sampler2D palette_lab : filter_nearest;

// The scale of the lightness dithering offsets, in Oklab units. The offsets span 0.75 times it. On a palette that
// formed a lattice, it would be one step of the lattice. This palette doesn't form one, so it is set to about the
// distance between neighbouring colours: too small leaves bands, and too large mixes colours that are far apart.
uniform float lightness_spread;
// The scale of the dithering offsets applied to each of a and b, separately. Set it as lightness_spread is.
uniform float chroma_spread;

// Returns an ordered-dither offset for the pixel. The offsets are -0.375, -0.125, 0.125 and 0.375, placed by a 2x2
// Bayer pattern of indices: 0 2 in the first row and 3 1 in the second.
float bayer_offset(ivec2 pixel) {
    int x = pixel.x % 2;
    int y = pixel.y % 2;
    int index = y == 0 ? x * 2 : (1 - x) * 2 + 1;
    return (float(index) + 0.5) / 4.0 - 0.5;
}

// Converts sRGB to linear light, for each channel.
vec3 srgb_to_linear(vec3 c) {
    return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c));
}

// Converts linear RGB to Oklab, as Palette.LinearToOklab does.
vec3 linear_to_oklab(vec3 c) {
    // Linear RGB to cone responses, then cube roots, then Oklab's matrix.
    float l = pow(dot(c, vec3(0.4122214708, 0.5363325363, 0.0514459929)), 1.0 / 3.0);
    float m = pow(dot(c, vec3(0.2119034982, 0.6806995451, 0.1073969566)), 1.0 / 3.0);
    float s = pow(dot(c, vec3(0.0883024619, 0.2817188376, 0.6299787005)), 1.0 / 3.0);

    float lightness = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
    float a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
    float b = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;

    // Ottosson's toe (the L_r of Okhsl), close to CIELAB's L*. Plain Oklab puts the darkest colours much too far from
    // black, so the toe corrects that.
    const float K1 = 0.206;
    const float K2 = 0.03;
    const float K3 = (1.0 + K1) / (1.0 + K2);
    float x = K3 * lightness - K1;
    return vec3(0.5 * (x + sqrt(x * x + 4.0 * K2 * K3 * lightness)), a, b);
}

void fragment() {
    // The screen colour, clamped to the displayable range. It is already tone-mapped sRGB, so it is converted to linear
    // light before Oklab.
    vec4 source = clamp(texture(screen, SCREEN_UV), 0.0, 1.0);
    // The colour in Oklab, which the nearest search compares with the palette.
    vec3 target = linear_to_oklab(srgb_to_linear(source.rgb));

    if (dither) {
        ivec2 pixel = ivec2(FRAGCOORD.xy);
        // FRAGCOORD is in pixels of the low-resolution image, so the pattern is on that pixel grid. The a offset is
        // shifted by a pixel and the b offset by a row, so the three differ in every pixel of a 2x2 block. Each offset
        // sums to zero over a 2x2 block, so dithering doesn't shift the average colour.
        target += vec3(
            lightness_spread * bayer_offset(pixel),
            chroma_spread * bayer_offset(pixel + ivec2(1, 0)),
            chroma_spread * bayer_offset(pixel + ivec2(0, 1)));
    }

    // Compares every palette colour, by squared distance in Oklab. That is affordable at the low resolution, but not
    // much above it or with a larger palette.
    ivec2 size = textureSize(palette_lab, 0);
    ivec2 nearest = ivec2(0);
    float nearest_distance = 1.0e10;
    for (int y = 0; y < size.y; y++) {
        for (int x = 0; x < size.x; x++) {
            vec3 difference = texelFetch(palette_lab, ivec2(x, y), 0).rgb - target;
            float distance_squared = dot(difference, difference);
            if (distance_squared < nearest_distance) {
                nearest = ivec2(x, y);
                nearest_distance = distance_squared;
            }
        }
    }

    // The palette's sRGB colour, with the screen's alpha.
    COLOR = vec4(texelFetch(palette, nearest, 0).rgb, source.a);
}
