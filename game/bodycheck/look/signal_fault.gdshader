shader_type canvas_item;

// Simulates faults in the analogue signal between a VGA card and a CRT monitor, such as a loose cable. It is the
// material of the container that draws the game's viewport, so it changes everything in the viewport, and it runs at
// the window's resolution, so its shifts needn't be whole pixels of the game's image. MonitorSignal.cs sets the
// uniforms from a SignalState. Every uniform's default is a clean signal.

// The gain of the red, green and blue channels. The channel of a dropped pin is 0.
uniform vec3 channel_gains = vec3(1.0);
// The gain of the whole picture.
uniform float brightness = 1.0;

// How far the picture has rolled, in frames. A frame is the picture and its vertical blanking interval, which shows as
// a black bar while the picture rolls. A whole number of frames looks the same as none.
uniform float roll = 0.0;
// The height of the vertical blanking interval, as a fraction of the picture's height.
uniform float vertical_blank = 0.09;

// How far the bottom scanline shifts sideways, in lines, when horizontal hold is lost. Each scanline shifts in
// proportion to its height, so the picture shears into slanted bands, with the horizontal blanking interval as a black
// stripe between them.
uniform float shear = 0.0;
// The width of the horizontal blanking interval, as a fraction of the picture's width.
uniform float horizontal_blank = 0.2;
// The largest random sideways shift of a scanline, in lines.
uniform float jitter = 0.0;
// Chooses the random shifts and streaks. Change it to change them.
uniform float seed = 0.0;

// The strength of a reflection in the cable, which shows as a faint copy of the picture to the right.
uniform float ghost = 0.0;
// How far to the right the reflection is, as a fraction of the picture's width.
uniform float ghost_offset = 0.015;

// How far the red and blue beams land from the green, as fractions of the picture's size.
uniform vec2 red_offset = vec2(0.0);
uniform vec2 blue_offset = vec2(0.0);

// A wave of sideways shifts down the picture, as a magnetic field near the tube makes, in lines.
uniform float wobble = 0.0;
// The phase of the wobble, in radians. Advance it to move the wave.
uniform float wobble_phase = 0.0;

// The picture's height, as a fraction of the screen's, about its centre. The rest of the screen is black.
uniform float height = 1.0;
// The chance that a scanline carries a streak of interference.
uniform float streaks = 0.0;
// The length of a streak, as a fraction of the picture's width.
uniform float streak_length = 0.3;

// The number of scanlines. Mode X's 240 rows are each drawn twice by a VGA card, so a monitor shows 480.
const float LINES = 480.0;

// Returns a pseudo-random number from 0 to 1 for a scanline and a seed.
float random(float line, float salt) {
    return fract(sin(line * 12.9898 + salt * 78.233) * 43758.5453);
}

// Returns the picture's colour at a point of the signal, with each beam landing where its offset places it.
vec3 picture(sampler2D image, vec2 point) {
    return vec3(
        texture(image, clamp(point + red_offset, 0.0, 1.0)).r,
        texture(image, clamp(point, 0.0, 1.0)).g,
        texture(image, clamp(point + blue_offset, 0.0, 1.0)).b);
}

void fragment() {
    // The height on the picture, after the vertical deflection is scaled about the centre.
    float y = (UV.y - 0.5) / max(height, 0.0001) + 0.5;
    // Where the screen's point is in the signal's frame, which may have rolled.
    float frame = 1.0 + vertical_blank;
    float signal_y = mod(y + roll * frame, frame);
    float line = floor(signal_y * LINES);

    float shift = shear * signal_y
        + jitter * (2.0 * random(line, seed) - 1.0)
        + wobble * sin(signal_y * 9.0 + wobble_phase);
    float row = 1.0 + horizontal_blank;
    float signal_x = mod(UV.x + shift * row, row);

    vec3 colour = vec3(0.0);
    bool blank = y < 0.0 || y >= 1.0 || signal_y >= 1.0 || signal_x >= 1.0;
    if (!blank) {
        vec2 point = vec2(signal_x, signal_y);
        colour = picture(TEXTURE, point) + ghost * picture(TEXTURE, point - vec2(ghost_offset, 0.0));
        if (random(line, seed + 17.0) < streaks) {
            // A streak of interference brightens part of the scanline.
            float start = random(line, seed + 31.0);
            colour += 0.6 * step(start, signal_x) * step(signal_x, start + streak_length);
        }
    }
    COLOR = vec4(clamp(colour * channel_gains * brightness, 0.0, 1.0), 1.0);
}
