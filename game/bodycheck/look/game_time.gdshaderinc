// The time for shaders that animate things in the world. Use it instead of TIME, which keeps running while the game is
// paused.

// Game time, in seconds, or less than 0 while there is no ShaderClock. ShaderClock.cs sets it.
global uniform float game_time;

// Returns game time in seconds, or TIME while there is no ShaderClock, such as in the editor.
float game_time_or_real() {
    return game_time < 0.0 ? TIME : game_time;
}
