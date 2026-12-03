# 040: No vertex snap

Reworded on 2026-12-02, keeping its meaning and numbering, to steer agents away from a prose style that had drifted into these records (067 §4.3).

## Context

On 2026-11-03, Neil considered removing the vertex snap of `038 §1.1`. He had played without paying attention to whether it was on or off, and he doesn't notice when it is on.

Against retaining it:

- It adds complexity to the art pipeline. Materials are authored as `StandardMaterial3D` and replaced at runtime by a `ShaderMaterial` from a template, which has to keep up with every feature the game's materials use (`038 §1.2`).
- A change to a material after it's replaced doesn't show, because the node draws a copy whose uniforms were set once. Code that changes the original later, such as a hit flash or a pulsing glow, does nothing, and so does tuning a material in the remote inspector while the game runs. Code that reads the node's material as a `StandardMaterial3D` gets nothing. The copy also duplicates what the engine already stores.
- It is harder for artists to get right. A platform's face bobs when the platform moves a little vertically (`038 §2.4`), and there is no obvious way to stop that: whether a vertex rounds up or down depends on where it falls between pixels, which changes with the camera.
- Materials with features the template lacks stay unsnapped, as do directional shadows, and the editor shows nothing snapped. So what is previewed isn't what is played.

For retaining it: it might add a little to the crunchiness of the look.

## 1. The snap

- [x] 1.1 Should the snap be retained or removed?

  Claude said that at 320x240 without anti-aliasing, the rasterizer already puts every edge on a whole pixel. The snap therefore adds only that each vertex rounds on its own, which deforms shapes by at most a pixel. Claude said that low resolution, the palette and its dither, nearest textures and stepped animation carry the look.

  A blind comparison, with someone else toggling the snap, was offered.

  Decision (Neil): no comparison; remove the snap. `VertexSnap` is removed, along with the runtime replacement of materials and the key that switched the snap. This supersedes `038 §1.1` and `§1.2`. The nearest filtering of `038 §3.1` and the stepped animation of `038 §4` don't depend on the snap, and so stay.
